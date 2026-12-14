using System;

using Game.Core;

namespace Game.Weapons
{
    /// <summary>Scratch context handed to on-hit effects (reused, don't store it).</summary>
    public sealed class HitContext
    {
        public IWielder Attacker;
        public IDamageable Target;
        public DamageResult Result;
        public WeaponInstance Weapon;
        public Vec2 Direction;
        public IAbilityTrigger AbilityTrigger;
    }

    /// <summary>Same philosophy as ability Effects: each subclass does exactly one thing; stack them on a weapon.</summary>
    [Serializable]
    public abstract class OnHitEffect
    {
        public float Chance = 1f;   // 0-1
        public abstract void Apply(HitContext ctx);
    }

    [Serializable]
    public sealed class KnockbackEffect : OnHitEffect
    {
        public float Force = 3f;
        public override void Apply(HitContext c)
        {
            var k = c.Target as IKnockbackable;
            if (k != null) k.ApplyKnockback(c.Direction * Force);
        }
    }

    [Serializable]
    public sealed class LifeStealEffect : OnHitEffect
    {
        public float Percent = 0.1f;   // fraction of damage dealt
        public override void Apply(HitContext c)
        {
            var h = c.Attacker as IHealable;
            if (h != null) h.Heal(c.Result.Amount * Percent);
        }
    }

    /// <summary>Extra damage as a fraction of the hit (e.g. a fire proc). Skips the pipeline on purpose.</summary>
    [Serializable]
    public sealed class BonusDamageEffect : OnHitEffect
    {
        public float PercentOfHit = 0.2f;
        public DamageType Type = DamageType.Fire;
        public override void Apply(HitContext c)
        {
            if (!c.Target.IsAlive) return;
            DamageResult r = c.Result;
            r.Amount = c.Result.Amount * PercentOfHit;
            r.Type = Type;
            r.IsCrit = false;
            r.IsBlocked = false;
            c.Target.ApplyDamage(r);
        }
    }

    /// <summary>Hands off to your ability system's ApplyStatus.</summary>
    [Serializable]
    public sealed class ApplyStatusEffect : OnHitEffect
    {
        public int StatusId;
        public float Duration = 3f;
        public override void Apply(HitContext c)
        {
            var s = c.Target as IStatusReceiver;
            if (s != null) s.ApplyStatus(StatusId, Duration, c.Attacker.EntityId);
        }
    }

    /// <summary>Casts an ability on hit through IAbilityTrigger.</summary>
    [Serializable]
    public sealed class AbilityProcEffect : OnHitEffect
    {
        public int AbilityId;
        public override void Apply(HitContext c)
        {
            if (c.AbilityTrigger != null) c.AbilityTrigger.TriggerAbility(AbilityId, c.Attacker, c.Target);
        }
    }
}
