using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    public enum ZoneKind { Slick, Snare, Spikes, Platform, Mud, Web, Turret }

    /// <summary>Something an ability leaves in the world. The host draws it (and makes a Platform solid).</summary>
    public sealed class AbilityZone
    {
        public ZoneKind Kind;
        public Vec2 Center;
        public float Radius;
        public float Remaining;
        public IWielder Owner;
        internal float Pulse;
        internal readonly HashSet<int> Hit = new HashSet<int>();
    }

    /// <summary>Every live zone, plus the Aura Shield. Tick it while the game is not paused. Numbers are placeholders.</summary>
    public sealed class AuraField
    {
        private readonly AbilityServices _services;
        private readonly List<AbilityZone> _zones = new List<AbilityZone>();
        private readonly List<IDamageable> _near = new List<IDamageable>();
        private float _shield, _shieldTime;

        public event Action<AbilityZone> Added;
        public event Action<AbilityZone> Removed;
        /// <summary>A turret fired: the zone and where its target stands. For visuals.</summary>
        public event Action<AbilityZone, Vec2> Shot;

        public AuraField(AbilityServices services) { _services = services; }

        public IList<AbilityZone> Zones { get { return _zones; } }
        public float Shield { get { return _shieldTime > 0f ? _shield : 0f; } }

        public void Add(AbilityZone zone)
        {
            _zones.Add(zone);
            if (Added != null) Added(zone);
        }

        private IWielder _mendTarget;
        private float _mendPerSecond, _mendTime;

        /// <summary>Healing spread over time. A new one replaces the old.</summary>
        public void Mend(IWielder who, float total, float duration)
        {
            _mendTarget = who; _mendPerSecond = total / duration; _mendTime = duration;
        }

        public void RaiseShield(float strength, float duration) { _shield = strength; _shieldTime = duration; }

        /// <summary>True = the shield took the whole hit (it breaks once its strength is used up).</summary>
        public bool TryAbsorb(DamageResult hit)
        {
            if (Shield <= 0f) return false;
            _shield -= hit.Amount;
            return true;
        }

        public void Tick(float dt)
        {
            if (_shieldTime > 0f) _shieldTime -= dt;
            if (_mendTime > 0f)
            {
                var heal = _mendTarget as IHealable;
                if (heal != null) heal.Heal(_mendPerSecond * Math.Min(dt, _mendTime));
                _mendTime -= dt;
            }
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                z.Remaining -= dt;
                z.Pulse -= dt;
                bool spent = z.Kind != ZoneKind.Platform && Touch(z);
                if ((z.Kind == ZoneKind.Spikes || z.Kind == ZoneKind.Turret) && z.Pulse <= 0f) z.Pulse = 1f;
                if (!spent && z.Remaining > 0f) continue;
                _zones.RemoveAt(i);
                if (Removed != null) Removed(z);
            }
        }

        // Returns true when the zone is used up (a sprung snare).
        private bool Touch(AbilityZone z)
        {
            if (_services.Query == null) return false;
            _near.Clear();
            _services.Query.QueryCircle(z.Center, z.Radius, _near);
            foreach (var t in _near)
            {
                if (!t.IsAlive || t.Team == z.Owner.Team) continue;
                var status = t as IStatusReceiver;
                if (z.Kind == ZoneKind.Turret)
                {
                    if (z.Pulse > 0f) break;
                    if (Shot != null) Shot(z, t.Position);
                    t.ApplyDamage(new DamageResult { Attacker = z.Owner, Target = t, Amount = 5f, Type = DamageType.Magic });
                    break;   // one target per shot
                }
                if (z.Kind == ZoneKind.Spikes)
                {
                    if (z.Pulse <= 0f) t.ApplyDamage(new DamageResult { Attacker = z.Owner, Target = t, Amount = 6f, Type = DamageType.Physical });
                }
                else if (status == null) continue;
                else if (z.Kind == ZoneKind.Snare)
                {
                    status.ApplyStatus(StatusIds.Rooted, 3f, z.Owner.EntityId);
                    return true;
                }
                else if (z.Kind == ZoneKind.Mud || z.Kind == ZoneKind.Web)
                    status.ApplyStatus(StatusIds.Mired, 0.5f, z.Owner.EntityId);   // refreshed while they stay in
                else if (z.Hit.Add(t.EntityId))   // Slick: each enemy slips once
                    status.ApplyStatus(StatusIds.Rooted, 1f, z.Owner.EntityId);
            }
            return false;
        }
    }

    /// <summary>Leaves a zone Distance in front of the caster.</summary>
    public sealed class ZoneEffect : IAbilityEffect
    {
        public readonly ZoneKind Kind;
        public readonly float Distance, Radius, Duration;

        public ZoneEffect(ZoneKind kind, float distance, float radius, float duration)
        {
            Kind = kind; Distance = distance; Radius = radius; Duration = duration;
        }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            float duration = Duration;
            if (ctx.Def.Branch == Game.Progression.AuraBranch.Dawnforge) duration *= 1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f;
            ctx.Services.Field.Add(new AbilityZone { Kind = Kind, Center = ctx.Caster.Position + ctx.Aim * Distance,
                Radius = Radius, Remaining = duration, Owner = ctx.Caster });
        }
    }

    public sealed class MendEffect : IAbilityEffect
    {
        public readonly float Fraction, Duration;
        public MendEffect(float fraction, float duration) { Fraction = fraction; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            var self = ctx.Caster as IHealthPool;
            if (self != null && ctx.Services.Field != null) ctx.Services.Field.Mend(ctx.Caster, self.MaxHealth * Fraction, Duration);
        }
    }

    /// <summary>Damages every enemy around each target.</summary>
    public sealed class SplashEffect : IAbilityEffect
    {
        public readonly float Damage, Radius;
        public SplashEffect(float damage, float radius) { Damage = damage; Radius = radius; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Query == null) return;
            var near = new List<IDamageable>();
            var done = new HashSet<int>();
            for (int i = 0; i < ctx.Targets.Count; i++)
            {
                near.Clear();
                ctx.Services.Query.QueryCircle(ctx.Targets[i].Position, Radius, near);
                foreach (var t in near)
                    if (t.IsAlive && t.Team != ctx.Caster.Team && done.Add(t.EntityId))
                        t.ApplyDamage(new DamageResult { Attacker = ctx.Caster, Target = t, Amount = Damage, Type = DamageType.Magic });
            }
        }
    }

    public sealed class ShieldEffect : IAbilityEffect
    {
        public readonly float Strength, Duration;
        public ShieldEffect(float strength, float duration) { Strength = strength; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            ctx.Services.Field.RaiseShield(Strength * (1f + ctx.Caster.GetStat(StatId.ConstructDurability) / 100f),
                                           Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f));
        }
    }
}
