using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// An element held on the weapon for a few seconds (Dawnshift). One at a time: a new one replaces the old.
    /// Feed it every weapon hit through OnHit, and Tick it while the game is not paused. All numbers are placeholders.
    /// </summary>
    public sealed class WeaponImbue
    {
        public float ChainFraction = 0.3f;    // Lightning: share of the hit that jumps to one nearby enemy
        public float ChainRange = 3f;
        public float BurnPerSecond = 3f;      // Fire
        public int BurnSeconds = 3;
        public float ChillSeconds = 4f;       // Ice

        private sealed class Burn { public IDamageable Target; public IWielder Source; public float Timer; public float Left; }

        private readonly AbilityServices _services;
        private readonly List<Burn> _burns = new List<Burn>();
        private readonly List<IDamageable> _near = new List<IDamageable>();

        public DamageType Element { get; private set; }
        public float Remaining { get; private set; }
        public bool Active { get { return Remaining > 0f; } }

        public WeaponImbue(AbilityServices services) { _services = services; }

        private float _dualTime;
        public DamageType? Second { get; private set; }

        public void AllowDual(float seconds) { _dualTime = seconds; }

        public void Arm(DamageType element, float duration)
        {
            if (_dualTime > 0f && Active && element != Element) Second = Element;
            else if (element != Element) Second = null;
            Element = element; Remaining = duration;
        }

        public void OnHit(DamageResult hit)
        {
            if (!Active || hit.Target == null) return;
            Apply(Element, hit);
            if (Second.HasValue && _dualTime > 0f) Apply(Second.Value, hit);
            if (hit.Attacker.GetStat(StatId.ResLiveWire) > 0f) AlongTethers(hit);
        }

        // Live Wire: the element runs down the tethers to every other bound enemy.
        private void AlongTethers(DamageResult hit)
        {
            if (_services.Query == null) return;
            var tied = new List<IDamageable>();
            _services.Query.QueryCircle(hit.Target.Position, 14f, tied);
            foreach (var other in tied)
            {
                var link = other as ILinkable;
                if (other == hit.Target || !other.IsAlive || other.Team == hit.Attacker.Team || link == null || !link.IsTethered) continue;
                if (Element == DamageType.Lightning) Deal(hit.Attacker, other, hit.Amount * ChainFraction, DamageType.Lightning);
                else
                {
                    var copy = hit;
                    copy.Target = other;
                    Apply(Element, copy);
                }
            }
        }

        private void Apply(DamageType element, DamageResult hit)
        {
            if (element == DamageType.Ice)
            {
                var r = hit.Target as IStatusReceiver;
                if (r != null) r.ApplyStatus(StatusIds.Chilled, ChillSeconds * (1f + hit.Attacker.GetStat(StatId.ElementDuration) / 100f), hit.Attacker.EntityId);
            }
            else if (element == DamageType.Fire)
            {
                // Hitting a burning target again restarts its burn; burns never stack.
                var burn = _burns.Find(b => b.Target == hit.Target);
                if (burn == null) { burn = new Burn { Target = hit.Target }; _burns.Add(burn); burn.Timer = 1f; }
                burn.Source = hit.Attacker;
                burn.Left = BurnSeconds * (1f + hit.Attacker.GetStat(StatId.ElementDuration) / 100f);
            }
            else if (element == DamageType.Lightning && _services.Query != null)
            {
                _near.Clear();
                _services.Query.QueryCircle(hit.Target.Position, ChainRange, _near);
                foreach (var other in _near)
                {
                    if (other == hit.Target || !other.IsAlive || other.Team == hit.Attacker.Team) continue;
                    Deal(hit.Attacker, other, hit.Amount * ChainFraction, DamageType.Lightning);
                    break;
                }
            }
        }

        public void Tick(float dt)
        {
            if (Remaining > 0f) Remaining -= dt;
            if (_dualTime > 0f) _dualTime -= dt;
            for (int i = _burns.Count - 1; i >= 0; i--)
            {
                var b = _burns[i];
                b.Timer -= dt;
                if (b.Timer > 0f) continue;
                b.Timer += 1f;
                if (b.Target.IsAlive) Deal(b.Source, b.Target, BurnPerSecond * System.Math.Min(1f, b.Left), DamageType.Fire);
                if ((b.Left -= 1f) <= 0.001f || !b.Target.IsAlive) _burns.RemoveAt(i);
            }
        }

        private static void Deal(IWielder source, IDamageable target, float amount, DamageType type)
        {
            target.ApplyDamage(new DamageResult { Attacker = source, Target = target, Amount = amount, Type = type });
        }
    }

    /// <summary>Puts an element on the caster's weapon.</summary>
    public sealed class ImbueEffect : IAbilityEffect
    {
        public readonly DamageType Element;
        public readonly float Duration;

        public ImbueEffect(DamageType element, float duration) { Element = element; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Imbue == null) return;
            float bonus = 1f + ctx.Caster.GetStat(StatId.ImbueDuration) / 100f;
            if (ctx.Caster.GetStat(StatId.Chimera) > 0f) ctx.Services.Imbue.AllowDual(Duration * bonus);
            ctx.Services.Imbue.Arm(Element, Duration * bonus);
            var holder = ctx.Caster as IImbueWielder;
            if (holder != null) holder.OnImbue(Element, Duration * bonus);
        }
    }
}
