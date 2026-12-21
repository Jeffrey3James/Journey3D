using System.Collections.Generic;

namespace Game.Abilities
{
    /// <summary>
    /// Which skill-tree node unlocks which ability. Feed this to HemdawnTreeImporter.Import so the nodes get their AbilityId.
    /// Add a line here each time you build an ability for a node; nodes not listed stay as plain tree entries.
    /// </summary>
    public static class AbilityTreeLinks
    {
        public static Dictionary<string, string> CreateDefault()
        {
            return new Dictionary<string, string>
            {
                { "dawnbind_50", AbilityIds.Stilldawn },     // STILLDAWN, pinnacle
                { "dawnbind_01", AbilityIds.Thread },        // Thread
                { "dawnward_02", AbilityIds.IronStance },    // Iron Stance
                { "dawnreach_05", AbilityIds.AuraPulse },    // Aura Pulse
                { "dawnward_07", AbilityIds.GuardBreak },
                { "dawnshift_06", AbilityIds.StickyPalm },
                { "dawnreach_01", AbilityIds.AuraShot },
                { "dawnreach_07", AbilityIds.TwinShot },
                { "dawnreach_09", AbilityIds.SnapFire },
                { "dawnforge_01", AbilityIds.AuraBlade },
                { "dawnforge_07", AbilityIds.HammerStrike },
                { "dawnbind_03", AbilityIds.Pull },
                { "dawnbind_06", AbilityIds.Tangle }
            };
        }
    }
}
