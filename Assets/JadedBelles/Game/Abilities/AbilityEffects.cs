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

        /// <summary>Splinter: a killing Dawnreach hit jumps to two more enemies.</summary>
        private static void Splinter(AbilityContext ctx, IDamageable dead, float amount)
        {
            float share = ctx.Caster.GetStat(StatId.Splinter) / 100f;
            if (share <= 0f || ctx.Services.Query == null || ctx.Def == null || ctx.Def.Branch != Game.Progression.AuraBranch.Dawnreach) return;
            var near = new System.Collections.Generic.List<IDamageable>();
            ctx.Services.Query.QueryCircle(dead.Position, 5f, near);
            int left = 2;
            foreach (var t in near)
            {
                if (left == 0 || t == dead || !t.IsAlive || t.Team == ctx.Caster.Team) continue;
                left--;
                t.ApplyDamage(new DamageResult { Attacker = ctx.Caster, Target = t, Amount = amount * share, Type = DamageType.Magic });
            }
        }

        private static bool IsShot(AbilityContext ctx)
        {
            return ctx.Def != null && ctx.Def.Branch == Game.Progression.AuraBranch.Dawnreach;
        }

        private static float ArmoredAim(AbilityContext ctx)
        {
            return IsShot(ctx) && ctx.Caster.GetStat(StatId.ResArmoredAim) > 0f ? ctx.Caster.GetStat(StatId.Defense) * 0.1f : 0f;
        }

        private static float HeldVolley(AbilityContext ctx, IDamageable target)
        {
            var status = target as IStatusReadout;
            return IsShot(ctx) && status != null && status.IsStilled && ctx.Caster.GetStat(StatId.ResHeldVolley) > 0f ? 1.5f : 1f;
        }

        private static float Overflow(AbilityContext ctx)
        {
            bool full = ctx.Def != null && ctx.Def.Branch == Game.Progression.AuraBranch.Dawnreach && ctx.ManaFraction > 0.8f;
            return full ? 1f + ctx.Caster.GetStat(StatId.FullManaDamage) / 100f : 1f;
        }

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
                    BaseDamage = (Damage + ArmoredAim(ctx)) * (1f + ChargeBonus * ctx.Charge) * Overflow(ctx) * HeldVolley(ctx, target)
                };
                var hit = ctx.Services.Damage.Calculate(dc);
                float dealt = hit.Amount;
                target.ApplyDamage(hit);
                // Charged Rounds: the weapon's element rides on the shot.
                if (IsShot(ctx) && ctx.Services.Imbue != null && ctx.Caster.GetStat(StatId.ResChargedRounds) > 0f)
                    ctx.Services.Imbue.OnHit(hit);
                // Long Echo: some shots land twice.
                if (IsShot(ctx) && target.IsAlive && ctx.Services.Rng.NextDouble() * 100.0 < ctx.Caster.GetStat(StatId.ShotEcho))
                    target.ApplyDamage(hit);
                if (!target.IsAlive) Splinter(ctx, target, dealt);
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
            if (StatusId == StatusIds.Stilled) duration *= 1f + ctx.Caster.GetStat(StatId.StillDuration) / 100f;
            if (StatusId == StatusIds.Chilled || (cast != null && cast.Id == AbilityIds.BrittleFrost && StatusId != StatusIds.Chilled))
                duration *= 1f + ctx.Caster.GetStat(StatId.ElementDuration) / 100f;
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
