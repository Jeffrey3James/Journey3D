using System;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    // Same philosophy as Game.Weapons.OnHitEffect: each class does exactly one thing, and an ability stacks them.
    // New behaviour = a new small class here (or anywhere that references this assembly). Nothing else changes.
    // Names avoid the weapon on-hit classes (KnockbackEffect, ApplyStatusEffect) so both namespaces can be used together.

    /// <summary>Damage to every target, through the shared damage pipeline (Attack stat, crit, the target's Defense and Block).</summary>
    public sealed class DamageEffect : IAbilityEffect
    {
        public float Damage = 10f;
        public DamageType Type = DamageType.Magic;
        public float ChargeBonus;   // extra share of Damage at full charge (2 = triple)

        public DamageEffect() { }
        public DamageEffect(float damage, DamageType type = DamageType.Magic) { Damage = damage; Type = type; }

        public void Apply(AbilityContext ctx)
        {
            for (int i = 0; i < ctx.Targets.Count; i++)
            {
                var target = ctx.Targets[i];
                if (!target.IsAlive) continue;

                var dc = new DamageContext
                {
                    Attacker = ctx.Caster,
                    AttackerStats = ctx.Caster,
                    Target = target,
                    Rng = ctx.Services.Rng,
                    Type = Type,
                    BaseDamage = Damage * (1f + ChargeBonus * ctx.Charge)
                };
                target.ApplyDamage(ctx.Services.Damage.Calculate(dc));
            }
        }
    }

    /// <summary>Shoves every target away from the caster.</summary>
    public sealed class PushEffect : IAbilityEffect
    {
        public float Force = 4f;

        public PushEffect() { }
        public PushEffect(float force) { Force = force; }

        public void Apply(AbilityContext ctx)
        {
            for (int i = 0; i < ctx.Targets.Count; i++)
            {
                var k = ctx.Targets[i] as IKnockbackable;
                if (k == null) continue;
                var away = (ctx.Targets[i].Position - ctx.Caster.Position).Normalized;
                if (away.SqrLength < 0.0001f) away = ctx.Caster.Facing.Normalized;
                k.ApplyKnockback(away * Force);
            }
        }
    }

    /// <summary>Puts a status (see StatusIds) on every target, or on the caster when OnSelf is set. Stilled is how time stops.</summary>
    public sealed class InflictStatus : IAbilityEffect
    {
        public int StatusId;
        public float Duration = 3f;
        public bool OnSelf;

        public InflictStatus() { }
        public InflictStatus(int statusId, float duration, bool onSelf = false)
        {
            StatusId = statusId; Duration = duration; OnSelf = onSelf;
        }

        public void Apply(AbilityContext ctx)
        {
            int source = ctx.Caster.EntityId;
            float duration = Duration;
            var cast = ctx.Def;
            if (cast != null && !cast.Pinnacle && cast.Branch == Game.Progression.AuraBranch.Dawnbind)
                duration *= 1f + ctx.Caster.GetStat(StatId.BindDuration) / 100f;
            if (OnSelf)
            {
                var self = ctx.Caster as IStatusReceiver;
                if (self != null) self.ApplyStatus(StatusId, duration, source);
                return;
            }
            for (int i = 0; i < ctx.Targets.Count; i++)
            {
                var r = ctx.Targets[i] as IStatusReceiver;
                if (r != null) r.ApplyStatus(StatusId, duration, source);
            }
        }
    }
}
