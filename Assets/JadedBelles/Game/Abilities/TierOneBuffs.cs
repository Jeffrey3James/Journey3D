using System.Collections.Generic;

using Game.Core;
using Game.Progression;

namespace Game.Abilities
{
    /// <summary>The stat changes behind the Tier I Buff nodes built so far. Numbers are placeholders.</summary>
    public static class TierOneBuffs
    {
        public static Dictionary<string, SkillStatEffect> CreateDefault()
        {
            return new Dictionary<string, SkillStatEffect>
            {
                { "dawnward_06", new SkillStatEffect(StatId.RegenPercent, 1f) },   // Flesh Knits
                { "dawnward_08", new SkillStatEffect(StatId.MaxHealthPercent, 8f) },   // Thick Blood
                { "dawnreach_04", new SkillStatEffect(StatId.ReachRange, 10f) },   // Long Breath
                { "dawnreach_06", new SkillStatEffect(StatId.ReachHaste, 10f) },   // Quick Draw
                { "dawnforge_03", new SkillStatEffect(StatId.ConstructDuration, 20f) },   // Steady Hands
                { "dawnforge_05", new SkillStatEffect(StatId.ConstructHaste, 10f) },   // Quick Forge
                { "dawnforge_08", new SkillStatEffect(StatId.ConstructDurability, 15f) },   // Dense Aura
                { "dawnforge_10", new SkillStatEffect(StatId.ConstructDiscount, 10f) },   // Clean Lines
                { "dawnbind_04", new SkillStatEffect(StatId.BindRange, 15f) },   // Tether Range
                { "dawnward_01",  new SkillStatEffect(StatId.Defense, 5f) },           // Hardened Skin
                { "dawnshift_04", new SkillStatEffect(StatId.ImbueDuration, 10f) },    // Aura Tuning
                { "dawnshift_10", new SkillStatEffect(StatId.Mana, 10f) },             // Shifting Mind
                { "dawnreach_08", new SkillStatEffect(StatId.EmissionDiscount, 10f) }, // Mana Flow
                { "dawnreach_10", new SkillStatEffect(StatId.CritChance, 5f) },        // Clear Eye
                { "dawnbind_02",  new SkillStatEffect(StatId.BindDuration, 15f) },     // Steady Grip
                { "dawnbind_08",  new SkillStatEffect(StatId.BindDiscount, 10f) },     // Fine Threads
                { "dawnward_03",  new SkillStatEffect(StatId.StaminaRegenPercent, 10f) }, // Deep Lungs
                { "dawnward_05",  new SkillStatEffect(StatId.KnockbackResist, 2f) },    // Steady Footing: ignores shoves this weak
                { "dawnward_10",  new SkillStatEffect(StatId.StaminaPercent, 10f) },    // Waking Body
                { "dawnshift_07", new SkillStatEffect(StatId.ImbueHaste, 25f) },        // Quick Change
                { "dawnreach_02", new SkillStatEffect(StatId.AimWidth, 10f) },          // Steady Aim
                { "dawnbind_10",  new SkillStatEffect(StatId.TetheredMiss, 10f) }       // Light Touch
            };
        }

        /// <summary>Adds the effects to an imported tree, so buying a node changes the character's stats.</summary>
        public static void AddTo(SkillTreeDef tree)
        {
            foreach (var pair in CreateDefault())
            {
                SkillNodeDef node;
                if (tree.TryGet(new SkillId(pair.Key), out node)) node.Effects.Add(pair.Value);
            }
        }
    }
}
