using System.Collections.Generic;

using Game.Core;
using Game.Progression;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>The Tier III passives the current systems can support. Numbers are placeholders.</summary>
    public static class TierThreeBuffs
    {
        public static Dictionary<string, SkillStatEffect> CreateDefault()
        {
            return new Dictionary<string, SkillStatEffect>
            {
                { "dawnward_21",  new SkillStatEffect(StatId.MaxHealthPercent, 15f) },  // Unbroken Frame
                { "dawnward_23",  new SkillStatEffect(StatId.MeleeReflect, 10f) },      // Reflective Hide
                { "dawnward_29",  new SkillStatEffect(StatId.LastStand, 25f) },         // Last Stand
                { "dawnshift_30", new SkillStatEffect(StatId.DodgeChance, 10f) },       // Slipstream Body
                { "dawnreach_23", new SkillStatEffect(StatId.BeamRamp, 25f) },          // Lightstream
                { "dawnreach_27", new SkillStatEffect(StatId.ReachRange, 25f) },        // Far Reach
                { "dawnreach_30", new SkillStatEffect(StatId.Splinter, 50f) },          // Splinter
                { "dawnforge_27", new SkillStatEffect(StatId.ShieldLayer, 1f) },        // Layered Construction
                { "dawnforge_30", new SkillStatEffect(StatId.ConstructDiscount, 20f) }, // Efficient Craft
                { "dawnbind_28",  new SkillStatEffect(StatId.ExtraBind, 1f) }           // Ripple Tether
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

    public sealed class DualImbueEffect : IAbilityEffect
    {
        public readonly float Duration;
        public DualImbueEffect(float duration) { Duration = duration; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Imbue != null) ctx.Services.Imbue.AllowDual(Duration); }
    }

    /// <summary>Stops or returns enemy projectiles around the caster.</summary>
    public sealed class WardEffect : IAbilityEffect
    {
        public readonly float Radius, Duration;
        public readonly bool Reflect;
        public WardEffect(float radius, float duration, bool reflect) { Radius = radius; Duration = duration; Reflect = reflect; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Field != null) ctx.Services.Field.Ward(ctx.Caster, Radius, Duration, Reflect); }
    }

    public sealed class GlassingEffect : IAbilityEffect
    {
        public readonly float Damage, Radius;
        public GlassingEffect(float damage, float radius) { Damage = damage; Radius = radius; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Field != null) ctx.Services.Field.Shatter(ctx.Caster, Damage, Radius); }
    }

    public sealed class GolemEffect : IAbilityEffect
    {
        public readonly float Duration, Size, Power;
        public GolemEffect(float duration, float size = 0.7f, float power = 1f) { Duration = duration; Size = size; Power = power; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            ctx.Services.Field.Add(new AbilityZone { Kind = ZoneKind.Golem, Center = ctx.Caster.Position + ctx.Aim * 1.5f,
                Radius = Size, Power = Power, Owner = ctx.Caster, Remaining = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f) });
        }
    }

    /// <summary>A level run of platforms along the aim.</summary>
    public sealed class BridgeEffect : IAbilityEffect
    {
        public readonly float Duration;
        public BridgeEffect(float duration) { Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            float time = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f);
            for (int i = 1; i <= 8; i++)
                ctx.Services.Field.Add(new AbilityZone { Kind = ZoneKind.Platform, Center = ctx.Caster.Position + ctx.Aim * (1.2f * i),
                    Radius = 0.7f, Height = -0.1f, Remaining = time, Owner = ctx.Caster });
        }
    }

    /// <summary>Four walls around each target.</summary>
    public sealed class CageEffect : IAbilityEffect
    {
        public readonly float Duration;
        public CageEffect(float duration) { Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null || ctx.Targets.Count == 0) return;
            var at = ctx.Targets[0].Position;
            float time = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f);
            foreach (var side in new[] { new Vec2(1f, 0f), new Vec2(-1f, 0f), new Vec2(0f, 1f), new Vec2(0f, -1f) })
                ctx.Services.Field.Add(new AbilityZone { Kind = ZoneKind.Wall, Center = at + side * 1.6f, Facing = side,
                    Radius = 1.6f, Remaining = time, Owner = ctx.Caster });
        }
    }

    /// <summary>A puppeted enemy strikes the ones around it.</summary>
    public sealed class TurnEffect : IAbilityEffect
    {
        public readonly float Duration;
        public TurnEffect(float duration) { Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            foreach (var t in ctx.Targets) ctx.Services.Field.Turn(t, ctx.Caster, Duration);
        }
    }
}
