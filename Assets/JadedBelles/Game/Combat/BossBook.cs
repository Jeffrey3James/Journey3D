using System;
using System.Collections.Generic;

namespace Game.Combat
{
    /// <summary>
    /// Every boss, in one place. RULE: every boss room has a feast or pantry outside it that restores full health,
    /// so a BossDef cannot be made without one.
    /// </summary>
    public sealed class BossDef
    {
        public readonly string Key, Name, Pantry, PantryLine;
        /// <summary>Phases, and so sections on the health bar. Most bosses have 3.</summary>
        public readonly int Sections;
        /// <summary>0 = keep the enemy's own health.</summary>
        public readonly float Health;

        public BossDef(string key, string name, int sections, float health, string pantry, string pantryLine)
        {
            if (string.IsNullOrEmpty(pantry)) throw new ArgumentException("Every boss room needs a feast or pantry outside it.", "pantry");
            Key = key; Name = name; Sections = Math.Max(1, sections); Health = health;
            Pantry = pantry; PantryLine = pantryLine;
        }

        /// <summary>Which phase (0 first) a health fraction belongs to.</summary>
        public int PhaseFor(float fraction)
        {
            int phase = 0;
            while (phase < Sections - 1 && fraction <= FloorOf(phase) + 0.0001f) phase++;
            return phase;
        }

        /// <summary>The health fraction where this phase ends. 0 for the last one.</summary>
        public float FloorOf(int phase)
        {
            if (floors != null) return phase >= 0 && phase < floors.Length ? floors[phase] : 0f;
            return Math.Max(0f, 1f - (phase + 1f) / Sections);
        }

        readonly float[] floors;

        /// <summary>Uneven phases: the health fraction where each phase but the last ends, highest first.</summary>
        public BossDef(string key, string name, float[] phaseFloors, float health, string pantry, string pantryLine)
            : this(key, name, phaseFloors.Length + 1, health, pantry, pantryLine) { floors = (float[])phaseFloors.Clone(); }
    }

    public static class BossBook
    {
        static readonly Dictionary<string, BossDef> all = new Dictionary<string, BossDef>();

        static BossBook()
        {
            Add(new BossDef("banyorp", "Banyorp", 2, 600f, "The Keep Larder", "Salt pork and black bread from Banyorp's own stores."));
            Add(new BossDef("mary_the_fogger", "Mary the Fogger", new[] { 0.75f, 0.25f }, 0f, "The Atrium Pantry", "What the old Reach put by for winter."));
            Add(new BossDef("antzy_ansly", "Antzy Ansly", 3, 0f, "The Gatewatch Mess", "The night shift's supper, still warm."));
            Add(new BossDef("dire_wolf_boss", "Dire Wolf Alpha", 3, 0f, "The Hunter's Cache", "Smoked meat a hunter never came back for."));
        }

        static void Add(BossDef d) { all.Add(d.Key, d); }

        /// <summary>The listed boss, or a plain three-phase one for anything set to the Boss tier. Null for everyone else.</summary>
        public static BossDef For(string key, EnemyTier tier)
        {
            BossDef d;
            if (key != null && all.TryGetValue(key, out d)) return d;
            return tier == EnemyTier.Boss ? new BossDef(key, key, 3, 0f, "The Feast Table", "A table laid for whoever goes in.") : null;
        }
    }

    /// <summary>The least XP a story enemy is worth, whatever the number saved in its scene.</summary>
    public static class XpRewards
    {
        public static int Floor(string key)
        {
            switch (key)
            {
                case "banyorp_elite": case "tower_elite": case "atrium_guard":
                case "stormfang_guard": case "city_stormfang_city_guard": return 40;
                case "fire_sprite": return 30;
                case "carter": case "carson": case "winthorpe_thief": return 60;
                case "penelope": case "valeria": return 150;
                case "thornyell": return 200;
                case "banyorp": return 300;
                case "mary_the_fogger": return 700;
                case "antzy_ansly": return 500;
                default: return 0;
            }
        }
    }
}
