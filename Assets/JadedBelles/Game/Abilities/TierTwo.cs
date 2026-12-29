using System.Collections.Generic;

using Game.Core;
using Game.Progression;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>The Tier II passives the current systems can support. Numbers are placeholders.</summary>
    public static class TierTwoBuffs
    {
        public static Dictionary<string, SkillStatEffect> CreateDefault()
        {
            return new Dictionary<string, SkillStatEffect>
            {
                { "dawnward_13",  new SkillStatEffect(StatId.MeleeBonusHealthy, 10f) }, // Bruiser
                { "dawnward_16",  new SkillStatEffect(StatId.StillDefense, 15f) },      // Rooted
                { "dawnshift_15", new SkillStatEffect(StatId.ImbueCrit, 10f) },         // Harden Edge
                { "dawnshift_18", new SkillStatEffect(StatId.ElementMemory, 15f) },     // Elemental Memory
                { "dawnshift_20", new SkillStatEffect(StatId.ElementDuration, 15f) },   // Warm Currents
                { "dawnreach_16", new SkillStatEffect(StatId.StillDamage, 20f) },       // Kneeling Focus
                { "dawnreach_18", new SkillStatEffect(StatId.LongRangeDamage, 15f) },   // Marksman
                { "dawnreach_20", new SkillStatEffect(StatId.FullManaDamage, 10f) },    // Overflow
                { "dawnforge_17", new SkillStatEffect(StatId.ShieldRegen, 10f) },       // Reforge
                { "dawnbind_19",  new SkillStatEffect(StatId.ExtraBind, 1f) }           // Double Bind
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

    /// <summary>Things only the host body can do.</summary>
    public interface ICasterBody
    {
        void RestoreStamina(float fraction);
        void Lighten(float seconds);
    }

    /// <summary>Told when an element goes onto the weapon.</summary>
    public interface IImbueWielder { void OnImbue(DamageType element, float duration); }

    /// <summary>Can share damage with others held by a tether.</summary>
    public interface ILinkable
    {
        bool IsTethered { get; }
        void Link(List<ILinkable> group, float seconds);
        void TakeShared(float amount);
    }

    /// <summary>Weak enough to be puppeted.</summary>
    public interface IWeak { bool IsWeak { get; } }

    public sealed class StaminaEffect : IAbilityEffect
    {
        public readonly float Fraction;
        public StaminaEffect(float fraction) { Fraction = fraction; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Body != null) ctx.Services.Body.RestoreStamina(Fraction); }
    }

    public sealed class LightenEffect : IAbilityEffect
    {
        public readonly float Duration;
        public LightenEffect(float duration) { Duration = duration; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Body != null) ctx.Services.Body.Lighten(Duration); }
    }

    public sealed class BeamEffect : IAbilityEffect
    {
        public readonly float Damage, Duration;
        public BeamEffect(float damage, float duration) { Damage = damage; Duration = duration; }
        public void Apply(AbilityContext ctx) { if (ctx.Services.Field != null) ctx.Services.Field.Channel(ctx.Caster, Damage, Duration); }
    }

    /// <summary>A solid wall across the aim.</summary>
    public sealed class WallEffect : IAbilityEffect
    {
        public readonly float Distance, HalfWidth, Duration;
        public WallEffect(float distance, float halfWidth, float duration) { Distance = distance; HalfWidth = halfWidth; Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            ctx.Services.Field.Add(new AbilityZone { Kind = ZoneKind.Wall, Center = ctx.Caster.Position + ctx.Aim * Distance,
                Facing = ctx.Aim, Radius = HalfWidth, Owner = ctx.Caster,
                Remaining = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f) });
        }
    }

    /// <summary>Three platforms, each higher and further than the last.</summary>
    public sealed class StairsEffect : IAbilityEffect
    {
        public readonly float Duration;
        public StairsEffect(float duration) { Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            if (ctx.Services.Field == null) return;
            float time = Duration * (1f + ctx.Caster.GetStat(StatId.ConstructDuration) / 100f);
            for (int i = 1; i <= 3; i++)
                ctx.Services.Field.Add(new AbilityZone { Kind = ZoneKind.Platform, Center = ctx.Caster.Position + ctx.Aim * (1.2f * i),
                    Radius = 0.7f, Height = 0.5f * i, Remaining = time, Owner = ctx.Caster });
        }
    }

    /// <summary>Everyone in range who is already held by a tether.</summary>
    public sealed class TetheredSelector : TargetSelector
    {
        public float Range = 14f;
        public override void Select(AbilityContext ctx, List<IDamageable> results)
        {
            Gather(ctx, Range, results);
            results.RemoveAll(t => !(t is ILinkable) || !((ILinkable)t).IsTethered);
            if (results.Count < 2) results.Clear();   // one target has nobody to share with
        }
    }

    /// <summary>The closest weak enemy in range.</summary>
    public sealed class NearestWeakSelector : TargetSelector
    {
        public float Range = 8f;
        public override void Select(AbilityContext ctx, List<IDamageable> results)
        {
            Gather(ctx, Range, results);
            results.RemoveAll(t => !(t is IWeak) || !((IWeak)t).IsWeak);
            var from = ctx.Caster.Position;
            results.Sort((a, b) => Vec2.Distance(from, a.Position).CompareTo(Vec2.Distance(from, b.Position)));
            if (results.Count > 1) results.RemoveRange(1, results.Count - 1);
        }
    }

    public sealed class LinkEffect : IAbilityEffect
    {
        public readonly float Duration;
        public LinkEffect(float duration) { Duration = duration; }

        public void Apply(AbilityContext ctx)
        {
            var group = new List<ILinkable>();
            for (int i = 0; i < ctx.Targets.Count; i++)
                if (ctx.Targets[i] is ILinkable) group.Add((ILinkable)ctx.Targets[i]);
            for (int i = 0; i < group.Count; i++) group[i].Link(group, Duration);
        }
    }
}
