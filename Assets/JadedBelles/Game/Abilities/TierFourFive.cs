using System;
using System.Collections.Generic;

using Game.Core;
using Game.Progression;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>Tier IV and V passives, plus UNDAWNING. Numbers are placeholders.</summary>
    public static class TierFourFiveBuffs
    {
        public static Dictionary<string, SkillStatEffect> CreateDefault()
        {
            return new Dictionary<string, SkillStatEffect>
            {
                { "dawnward_32", new SkillStatEffect(StatId.HitDefenseStacks, 15f) },
                { "dawnward_36", new SkillStatEffect(StatId.Regrowth, 0.5f) },
                { "dawnward_40", new SkillStatEffect(StatId.DefensePercent, 20f) },
                { "dawnward_45", new SkillStatEffect(StatId.HitPowerStacks, 2f) },
                { "dawnward_48", new SkillStatEffect(StatId.MaxHealthPercent, 30f) },
                { "dawnward_49", new SkillStatEffect(StatId.LastLight, 1f) },
                { "dawnward_50", new SkillStatEffect(StatId.Undawning, 1f) },
                { "dawnshift_31", new SkillStatEffect(StatId.ElementCycle, 5f) },
                { "dawnshift_38", new SkillStatEffect(StatId.Chimera, 1f) },
                { "dawnshift_40", new SkillStatEffect(StatId.ImbueDiscount, 25f) },
                { "dawnshift_47", new SkillStatEffect(StatId.ImbueDuration, 50f) },
                { "dawnreach_34", new SkillStatEffect(StatId.ShotEcho, 20f) },
                { "dawnreach_40", new SkillStatEffect(StatId.ReachRange, 100f) },
                { "dawnreach_45", new SkillStatEffect(StatId.DistanceDamage, 1f) },
                { "dawnreach_46", new SkillStatEffect(StatId.RangedCrit, 33f) },
                { "dawnforge_32", new SkillStatEffect(StatId.ConstructDuration, 50f) },
                { "dawnbind_40", new SkillStatEffect(StatId.BindDuration, 30f) },
                { "dawnbind_47", new SkillStatEffect(StatId.StillDuration, 50f) }
            };
        }

        public static void AddTo(SkillTreeDef tree)
        {
            foreach (var pair in CreateDefault())
            {
                SkillNodeDef node;
                if (tree.TryGet(new SkillId(pair.Key), out node)) node.Effects.Add(pair.Value);
            }
        }
    }

    /// <summary>Remembers what it has taken lately.</summary>
    public interface IDamageMemory { float RecentDamage { get; } }

    public sealed class ReboundEffect : IAbilityEffect
    {
        public readonly float Radius;
        public ReboundEffect(float radius) { Radius = radius; }

        public void Apply(AbilityContext ctx)
        {
            var memory = ctx.Caster as IDamageMemory;
            if (memory == null || ctx.Services.Query == null || memory.RecentDamage <= 0f) return;
            float amount = memory.RecentDamage * 0.5f;
            var near = new List<IDamageable>();
            ctx.Services.Query.QueryCircle(ctx.Caster.Position, Radius, near);
            foreach (var t in near)
                if (t.IsAlive && t.Team != ctx.Caster.Team)
                    t.ApplyDamage(new DamageResult { Attacker = ctx.Caster, Target = t, Amount = amount, Type = DamageType.Magic });
        }
    }

    /// <summary>One construct-like zone ahead of the caster.</summary>
    public sealed class PlaceEffect : IAbilityEffect
    {
        public readonly ZoneKind Kind;
        public readonly float Distance, Radius, Duration;
        public PlaceEffect(ZoneKind kind, float distance, float radius, float duration)
        { Kind = kind; Distance = distance; Radius = radius; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            ctx.Services.Field.Add(new AbilityZone { Kind = Kind, Center = ctx.Caster.Position + ctx.Aim * Distance, Radius = Radius,
                Owner = ctx.Caster, Remaining = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f) });
        }
    }

    /// <summary>Zones in a circle, around the caster or around the first target.</summary>
    public sealed class RingEffect : IAbilityEffect
    {
        public readonly ZoneKind Kind;
        public readonly float Ring, ZoneRadius, Duration;
        public readonly int Count;
        public readonly bool OnTarget;
        public RingEffect(ZoneKind kind, float ring, int count, float zoneRadius, float duration, bool onTarget)
        { Kind = kind; Ring = ring; Count = count; ZoneRadius = zoneRadius; Duration = duration; OnTarget = onTarget; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null || (OnTarget && ctx.Targets.Count == 0)) return;
            var centre = OnTarget ? ctx.Targets[0].Position : ctx.Caster.Position;
            float time = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f);
            for (int i = 0; i < Count; i++)
            {
                double angle = 2.0 * Math.PI * i / Count;
                var out_ = new Vec2((float)Math.Cos(angle), (float)Math.Sin(angle));
                ctx.Services.Field.Add(new AbilityZone { Kind = Kind, Center = centre + out_ * Ring, Facing = out_,
                    Radius = ZoneRadius, Owner = ctx.Caster, Remaining = time });
            }
        }
    }

    /// <summary>Straight to health: nothing blocks it.</summary>
    public sealed class HorizonfallEffect : IAbilityEffect
    {
        public readonly float Damage;
        public HorizonfallEffect(float damage) { Damage = damage; }

        public void Apply(AbilityContext ctx)
        {
            foreach (var t in ctx.Targets)
            {
                var direct = t as ILinkable;
                if (direct != null) direct.TakeShared(Damage);
            }
        }
    }
}
