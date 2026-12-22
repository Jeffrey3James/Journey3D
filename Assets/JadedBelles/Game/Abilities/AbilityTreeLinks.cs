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
                { "dawnshift_01", AbilityIds.SparkTouch },
                { "dawnshift_02", AbilityIds.EmberEdge },
                { "dawnshift_03", AbilityIds.ChillTouch },
                { "dawnward_04", AbilityIds.ShoulderCharge },
                { "dawnward_09", AbilityIds.AnsweringBlock },
                { "dawnreach_03", AbilityIds.ChargedShot },
                { "dawnshift_05", AbilityIds.SlickPatch },
                { "dawnshift_09", AbilityIds.DullTheEdge },
                { "dawnforge_02", AbilityIds.AuraShield },
                { "dawnforge_04", AbilityIds.SpikeWall },
                { "dawnforge_06", AbilityIds.AuraRope },
                { "dawnforge_09", AbilityIds.SteppingStone },
                { "dawnbind_05", AbilityIds.Snare },
                { "dawnward_11", AbilityIds.Stoneskin },
                { "dawnward_14", AbilityIds.GroundSlam },
                { "dawnward_17", AbilityIds.RallyingShout },
                { "dawnward_19", AbilityIds.CounterStance },
                { "dawnshift_11", AbilityIds.FlameWave },
                { "dawnshift_12", AbilityIds.ShockChain },
                { "dawnshift_13", AbilityIds.BrittleFrost },
                { "dawnshift_14", AbilityIds.CorrosionTouch },
                { "dawnshift_17", AbilityIds.MudStep },
                { "dawnreach_11", AbilityIds.PiercingBolt },
                { "dawnreach_12", AbilityIds.ArcShot },
                { "dawnreach_13", AbilityIds.BounceShot },
                { "dawnreach_14", AbilityIds.RapidFire },
                { "dawnreach_19", AbilityIds.ScatterBurst },
                { "dawnforge_11", AbilityIds.ArmorPlate },
                { "dawnforge_16", AbilityIds.SpearWall },
                { "dawnforge_18", AbilityIds.ChainWhip },
                { "dawnbind_11", AbilityIds.RootingCord },
                { "dawnbind_13", AbilityIds.Web },
                { "dawnshift_50", AbilityIds.ManySkins },
                { "dawnward_24", AbilityIds.BoneMend },
                { "dawnward_25", AbilityIds.WardensMantle },
                { "dawnward_28", AbilityIds.MeteorFist },
                { "dawnshift_22", AbilityIds.SteamBurst },
                { "dawnshift_23", AbilityIds.Rust },
                { "dawnshift_25", AbilityIds.Quicksand },
                { "dawnreach_21", AbilityIds.HomingShot },
                { "dawnreach_22", AbilityIds.ExplosiveRound },
                { "dawnreach_24", AbilityIds.Overcharge },
                { "dawnreach_25", AbilityIds.ChainVolley },
                { "dawnreach_29", AbilityIds.Suppression },
                { "dawnforge_14", AbilityIds.Turret },
                { "dawnforge_21", AbilityIds.Greatsword },
                { "dawnforge_29", AbilityIds.SiegeCannon },
                { "dawnbind_21", AbilityIds.ChainPull },
                { "dawnbind_23", AbilityIds.HeavyChains },
                { "dawnbind_25", AbilityIds.GravityKnot },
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
