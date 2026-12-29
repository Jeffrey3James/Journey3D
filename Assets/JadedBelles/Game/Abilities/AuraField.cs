using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    public enum ZoneKind { Slick, Snare, Spikes, Platform, Mud, Web, Turret, Wall, Golem, Rain, Binding, Foundry }

    /// <summary>Something an ability leaves in the world. The host draws it (and makes a Platform solid).</summary>
    public sealed class AbilityZone
    {
        public ZoneKind Kind;
        public Vec2 Center;
        public float Radius;
        public float Remaining;
        public IWielder Owner;
        public Vec2 Facing;    // walls only
        public float Height;   // raised platforms; 0 = the default
        public float Power = 1f;   // damage multiplier for golems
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

        private float _shieldMax, _shieldRegen;

        private bool _layer;

        public void RaiseShield(float strength, float duration, float regenPerSecond = 0f, bool layered = false)
        {
            _layer = layered;
            _shield = _shieldMax = strength; _shieldTime = duration; _shieldRegen = regenPerSecond;
        }

        // ---- Projectile wards ----
        private IWielder _wardOwner;
        private float _wardRadius, _wardTime;
        private bool _wardReflect;
        private readonly Returned _returned = new Returned();

        private sealed class Returned : IProjectileListener
        {
            public void OnProjectileHit(Projectile p, IDamageable target)
            {
                target.ApplyDamage(new DamageResult { Attacker = p.Owner, Target = target, Amount = 12f, Type = DamageType.Magic });
            }
        }

        public void Ward(IWielder owner, float radius, float duration, bool reflect)
        {
            _wardOwner = owner; _wardRadius = radius; _wardTime = duration; _wardReflect = reflect;
            if (_services.Projectiles != null) _services.Projectiles.Intercept = Intercept;
        }

        private void Intercept(Projectile p)
        {
            if (_wardTime <= 0f || p.Owner.Team == _wardOwner.Team) return;
            if (Vec2.Distance(p.Position, _wardOwner.Position) > _wardRadius) return;
            if (!_wardReflect) { p.Alive = false; return; }
            p.Owner = _wardOwner;
            p.Listener = _returned;
            p.Direction = p.Direction * -1f;
            p.RemainingRange = 15f;
            p.HitIds.Clear();
        }

        // ---- Glassing ----
        public void Shatter(IWielder owner, float damage, float radius)
        {
            if (Shield > 0f) { _shield = 0f; Burst(owner, owner.Position, damage, radius); }
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var z = _zones[i];
                if (z.Kind != ZoneKind.Wall || z.Owner != owner) continue;
                Burst(owner, z.Center, damage, radius);
                _zones.RemoveAt(i);
                if (Removed != null) Removed(z);
            }
        }

        private void Burst(IWielder owner, Vec2 at, float damage, float radius)
        {
            if (_services.Query == null) return;
            var hits = new List<IDamageable>();
            _services.Query.QueryCircle(at, radius, hits);
            foreach (var t in hits)
                if (t.IsAlive && t.Team != owner.Team)
                    t.ApplyDamage(new DamageResult { Attacker = owner, Target = t, Amount = damage, Type = DamageType.Magic });
        }

        // ---- Puppetmaster ----
        private IDamageable _turned;
        private IWielder _turner;
        private float _turnedTime, _turnedPulse;

        public void Turn(IDamageable target, IWielder caster, float duration)
        {
            _turned = target; _turner = caster; _turnedTime = duration; _turnedPulse = 0f;
        }

        private void TickTurned(float dt)
        {
            if (_turnedTime <= 0f) return;
            _turnedTime -= dt;
            _turnedPulse -= dt;
            if (!_turned.IsAlive) { _turnedTime = 0f; return; }
            if (_turnedPulse > 0f || _services.Query == null) return;
            _turnedPulse = 1.2f;
            _near.Clear();
            _services.Query.QueryCircle(_turned.Position, 4f, _near);
            foreach (var t in _near)
            {
                if (t == _turned || !t.IsAlive || t.Team == _turner.Team) continue;
                t.ApplyDamage(new DamageResult { Attacker = _turner, Target = t, Amount = 10f, Type = DamageType.Physical });
                break;
            }
        }

        private void Foundry(AbilityZone z)
        {
            var side = new Vec2((float)Math.Cos(z.Remaining), (float)Math.Sin(z.Remaining));
            Add(new AbilityZone { Kind = ZoneKind.Turret, Center = z.Center + side * 2f, Radius = 7f, Owner = z.Owner, Remaining = 8f });
        }

        // Material Craft: a construct's hit carries the current imbue.
        private void Strike(IWielder owner, IDamageable target, float amount, DamageType type)
        {
            var imbue = _services.Imbue;
            bool carries = imbue != null && imbue.Active && owner.GetStat(StatId.ResMaterialCraft) > 0f;
            var hit = new DamageResult { Attacker = owner, Target = target, Amount = amount, Type = carries ? imbue.Element : type };
            target.ApplyDamage(hit);
            if (carries) imbue.OnHit(hit);
        }

        // Chained Works: each construct keeps the nearest enemy slowed.
        private void ChainedWorks(AbilityZone z)
        {
            bool construct = z.Kind == ZoneKind.Turret || z.Kind == ZoneKind.Spikes || z.Kind == ZoneKind.Wall || z.Kind == ZoneKind.Golem;
            if (!construct || _services.Query == null || z.Owner.GetStat(StatId.ResChainedWorks) <= 0f) return;
            _near.Clear();
            _services.Query.QueryCircle(z.Center, 4f, _near);
            IDamageable best = null;
            foreach (var t in _near)
                if (t.IsAlive && t.Team != z.Owner.Team && t is IStatusReceiver
                    && (best == null || Vec2.Distance(z.Center, t.Position) < Vec2.Distance(z.Center, best.Position)))
                    best = t;
            if (best != null) ((IStatusReceiver)best).ApplyStatus(StatusIds.Slowed, 0.5f, z.Owner.EntityId);
        }

        // ---- Golem ----
        private void TickGolem(AbilityZone z, float dt)
        {
            if (_services.Query == null) return;
            _near.Clear();
            _services.Query.QueryCircle(z.Center, 10f, _near);
            IDamageable best = null;
            foreach (var t in _near)
                if (t.IsAlive && t.Team != z.Owner.Team && (best == null || Vec2.Distance(z.Center, t.Position) < Vec2.Distance(z.Center, best.Position)))
                    best = t;
            if (best == null) return;
            var to = best.Position - z.Center;
            if (to.Length > best.Radius + z.Radius + 0.3f) z.Center = z.Center + to.Normalized * (3f * dt);
            else if (z.Pulse <= 0f)
            {
                z.Pulse = 1.2f;
                Strike(z.Owner, best, 8f * z.Power, DamageType.Physical);
            }
        }

        private int _beamPulses;
        private IWielder _beamOwner;
        private float _beamDamage, _beamTime, _beamPulse;

        /// <summary>A beam fired. For visuals: from, to.</summary>
        public event Action<Vec2, Vec2> Beam;

        /// <summary>Damage every 0.4s along the way the owner is facing. A stilled or dead owner drops it.</summary>
        public void Channel(IWielder owner, float damage, float duration)
        {
            _beamOwner = owner; _beamDamage = damage; _beamTime = duration; _beamPulse = 0f; _beamPulses = 0;
        }

        private void TickBeam(float dt)
        {
            if (_beamTime <= 0f) return;
            _beamTime -= dt;
            _beamPulse -= dt;
            var status = _beamOwner as IStatusReadout;
            var body = _beamOwner as IDamageable;
            if ((status != null && status.IsStilled) || (body != null && !body.IsAlive)) { _beamTime = 0f; return; }
            if (_beamPulse > 0f || _services.Query == null) return;
            _beamPulse += 0.4f;
            if (_beamOwner.GetStat(StatId.BeamRamp) > 0f) _beamPulses++;

            const float length = 10f;
            var from = _beamOwner.Position;
            var aim = _beamOwner.Facing.Normalized;
            if (Beam != null) Beam(from, from + aim * length);
            _near.Clear();
            _services.Query.QueryCircle(from, length, _near);
            foreach (var t in _near)
            {
                if (!t.IsAlive || t.Team == _beamOwner.Team) continue;
                var to = t.Position - from;
                float along = Vec2.Dot(to, aim);
                if (along < 0f || along > length || (to - aim * along).Length > t.Radius + 0.4f) continue;
                if (_services.LineOfSight != null && !_services.LineOfSight.HasLine(from, t.Position)) continue;
                var owner = _beamOwner;
                if (_services.Imbue != null && owner.GetStat(StatId.ResChargedRounds) > 0f)
                    _services.Imbue.OnHit(new DamageResult { Attacker = owner, Target = t, Amount = _beamDamage, Type = DamageType.Magic });
                t.ApplyDamage(new DamageResult { Attacker = _beamOwner, Target = t, Amount = _beamDamage * (1f + _beamPulses * _beamOwner.GetStat(StatId.BeamRamp) / 100f), Type = DamageType.Magic });
            }
        }

        /// <summary>True = the shield took the whole hit (it breaks once its strength is used up).</summary>
        public bool TryAbsorb(DamageResult hit)
        {
            if (Shield <= 0f) return false;
            if (_layer) { _layer = false; return true; }   // the outer layer takes one hit whole
            _shield -= hit.Amount;
            return true;
        }

        public void Tick(float dt)
        {
            if (_shieldTime > 0f) _shieldTime -= dt;
            if (_shieldTime > 0f && _shield > 0f) _shield = Math.Min(_shieldMax, _shield + _shieldRegen * dt);
            TickBeam(dt);
            TickTurned(dt);
            if (_wardTime > 0f) _wardTime -= dt;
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
                bool spent = z.Kind != ZoneKind.Platform && z.Kind != ZoneKind.Wall && z.Kind != ZoneKind.Golem && z.Kind != ZoneKind.Foundry && Touch(z);
                if (z.Kind == ZoneKind.Golem) TickGolem(z, dt);
                ChainedWorks(z);
                if ((z.Kind == ZoneKind.Spikes || z.Kind == ZoneKind.Turret) && z.Pulse <= 0f) z.Pulse = 1f;
                if (z.Kind == ZoneKind.Rain && z.Pulse <= 0f) z.Pulse = 0.5f;
                if (z.Kind == ZoneKind.Foundry && z.Pulse <= 0f) { z.Pulse = 5f; Foundry(z); }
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
                if (z.Kind == ZoneKind.Rain)
                {
                    if (z.Pulse > 0f) break;
                    Strike(z.Owner, t, 8f, DamageType.Magic);
                    continue;
                }
                if (z.Kind == ZoneKind.Binding)
                {
                    if (status != null) status.ApplyStatus(StatusIds.Bogged, 0.5f, z.Owner.EntityId);
                    continue;
                }
                if (z.Kind == ZoneKind.Turret)
                {
                    if (z.Pulse > 0f) break;
                    if (Shot != null) Shot(z, t.Position);
                    Strike(z.Owner, t, 5f, DamageType.Magic);
                    break;   // one target per shot
                }
                if (z.Kind == ZoneKind.Spikes)
                {
                    if (z.Pulse <= 0f) Strike(z.Owner, t, 6f, DamageType.Physical);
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
            float strength = Strength * (1f + ctx.Caster.GetStat(StatId.ConstructDurability) / 100f);
            // Shared Frame: the shield takes on half the caster's defense.
            if (ctx.Caster.GetStat(StatId.ResSharedFrame) > 0f) strength += ctx.Caster.GetStat(StatId.Defense) * 0.5f;
            ctx.Services.Field.RaiseShield(strength, Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f),
                                           strength * ctx.Caster.GetStat(StatId.ShieldRegen) / 100f,
                                           ctx.Caster.GetStat(StatId.ShieldLayer) > 0f);
        }
    }
}
