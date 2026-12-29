using System;

using Game.Core;

namespace Game.Progression
{
    /// <summary>
    /// Pair passives. They are not bought: each turns on once 6 Tier III nodes are bought in BOTH its branches and the
    /// primary allows it (the anomaly, with no primary, gets every pair). Mirrors "resonances" in hemdawn_skill_tree.json.
    /// Cannon Barrel (Reach + Forge) is left out: walls block shots, so there is nothing to fire through yet.
    /// </summary>
    public static class Resonances
    {
        public const int NodesNeeded = 6;

        public sealed class Pair
        {
            public string Name;
            public StatId Stat;
            public AuraBranch A, B;
            public AuraBranch[] Primaries;
        }

        private static Pair P(string name, StatId stat, AuraBranch a, AuraBranch b, params AuraBranch[] primaries)
        {
            return new Pair { Name = name, Stat = stat, A = a, B = b, Primaries = primaries };
        }

        private const AuraBranch Ward = AuraBranch.Dawnward, Shift = AuraBranch.Dawnshift, Reach = AuraBranch.Dawnreach,
                                 Forge = AuraBranch.Dawnforge, Bind = AuraBranch.Dawnbind;

        public static readonly Pair[] All =
        {
            P("Hardened Hide",  StatId.ResHardenedHide,  Ward,  Shift, Ward, Shift),
            P("Charged Rounds", StatId.ResChargedRounds, Shift, Reach, Shift, Reach),
            P("Chained Works",  StatId.ResChainedWorks,  Forge, Bind,  Forge, Bind),
            P("Borrowed Hurt",  StatId.ResBorrowedHurt,  Bind,  Ward,  Ward, Bind),
            P("Armored Aim",    StatId.ResArmoredAim,    Ward,  Reach, Shift),
            P("Shared Frame",   StatId.ResSharedFrame,   Ward,  Forge, Bind),
            P("Material Craft", StatId.ResMaterialCraft, Shift, Forge, Reach),
            P("Live Wire",      StatId.ResLiveWire,      Shift, Bind,  Ward),
            P("Held Volley",    StatId.ResHeldVolley,    Reach, Bind,  Forge)
        };

        private static readonly object Source = new object();

        public static bool IsActive(SkillTreeState state, SkillTreeDef tree, Pair pair)
        {
            if (state.Primary.HasValue && Array.IndexOf(pair.Primaries, state.Primary.Value) < 0) return false;
            return Bought(state, tree, pair.A) >= NodesNeeded && Bought(state, tree, pair.B) >= NodesNeeded;
        }

        private static int Bought(SkillTreeState state, SkillTreeDef tree, AuraBranch branch)
        {
            string group = HemdawnTreeImporter.Group(branch, 3);
            int count = 0;
            foreach (var node in tree.Nodes)
                if (node.Group == group && state.RankOf(node.Id) > 0) count++;
            return count;
        }

        /// <summary>Puts the active pairs on the stat sheet, replacing whatever was there. Call after any tree change.</summary>
        public static void Apply(SkillTreeState state, SkillTreeDef tree, StatSheet stats)
        {
            stats.RemoveModifiers(Source);
            foreach (var pair in All)
                if (IsActive(state, tree, pair)) stats.AddModifier(Source, pair.Stat, 1f, 0f);
        }
    }
}
