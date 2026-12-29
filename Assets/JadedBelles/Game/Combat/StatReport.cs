using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;

namespace Game.Combat
{
    /// <summary>One line of the stats screen. Detail says where the number comes from and may be empty.</summary>
    public struct StatRow
    {
        public string Section;
        public string Name;
        public string Value;
        public string Detail;
    }

    /// <summary>
    /// Turns a combatant into rows of text for a stats screen. Engine-free: any UI can draw them.
    /// </summary>
    public static class StatReport
    {
        private struct Line
        {
            public StatId Stat;
            public string Section, Name, Unit;
            public Line(string section, StatId stat, string name, string unit) { Section = section; Stat = stat; Name = name; Unit = unit; }
        }

        private static readonly Line[] Lines =
        {
            new Line("Combat", StatId.Attack, "Attack", ""),
            new Line("Combat", StatId.Defense, "Defense", ""),
            new Line("Combat", StatId.Speed, "Attack speed", "%"),
            new Line("Combat", StatId.CritChance, "Crit chance", "%"),
            new Line("Combat", StatId.CritDamage, "Crit damage", "%"),
            new Line("Combat", StatId.Block, "Block chance", "%"),
            new Line("Body", StatId.MaxHealthPercent, "Max health bonus", "%"),
            new Line("Body", StatId.RegenPercent, "Regen every 5s", "%"),
            new Line("Body", StatId.Mana, "Bonus mana", ""),
            new Line("Body", StatId.Stamina, "Bonus stamina", ""),
            new Line("Body", StatId.StaminaPercent, "Max stamina bonus", "%"),
            new Line("Body", StatId.StaminaRegenPercent, "Stamina regen bonus", "%"),
            new Line("Body", StatId.KnockbackResist, "Knockback resist", ""),
            new Line("Abilities", StatId.ReachRange, "Dawnreach range", "%"),
            new Line("Abilities", StatId.ReachHaste, "Dawnreach cooldown cut", "%"),
            new Line("Abilities", StatId.EmissionDiscount, "Dawnreach mana discount", "%"),
            new Line("Abilities", StatId.BindRange, "Dawnbind range", "%"),
            new Line("Abilities", StatId.BindDuration, "Dawnbind duration", "%"),
            new Line("Abilities", StatId.BindDiscount, "Dawnbind mana discount", "%"),
            new Line("Abilities", StatId.ConstructHaste, "Dawnforge cast time cut", "%"),
            new Line("Abilities", StatId.ConstructDuration, "Dawnforge duration", "%"),
            new Line("Abilities", StatId.ConstructDurability, "Dawnforge durability", "%"),
            new Line("Abilities", StatId.ConstructDiscount, "Dawnforge mana discount", "%"),
            new Line("Abilities", StatId.ImbueDuration, "Imbue duration", "%"),
            new Line("Abilities", StatId.ImbueHaste, "Imbue cooldown cut", "%"),
            new Line("Abilities", StatId.AimWidth, "Dawnreach aim width", "%"),
            new Line("Abilities", StatId.TetheredMiss, "Tethered enemies miss", "%"),
            new Line("Abilities", StatId.MeleeBonusHealthy, "Melee bonus above half health", "%"),
            new Line("Abilities", StatId.StillDefense, "Defense when still", "%"),
            new Line("Abilities", StatId.ImbueCrit, "Imbued crit chance", "%"),
            new Line("Abilities", StatId.ElementMemory, "Last element damage", "%"),
            new Line("Abilities", StatId.ElementDuration, "Burn and freeze duration", "%"),
            new Line("Abilities", StatId.StillDamage, "Damage when still", "%"),
            new Line("Abilities", StatId.LongRangeDamage, "Long range damage", "%"),
            new Line("Abilities", StatId.FullManaDamage, "Dawnreach damage at high mana", "%"),
            new Line("Abilities", StatId.ShieldRegen, "Shield repair per second", "%"),
            new Line("Abilities", StatId.ExtraBind, "Extra tether targets", ""),
            new Line("Abilities", StatId.MeleeReflect, "Melee damage reflected", "%"),
            new Line("Abilities", StatId.LastStand, "Damage and defense when low", "%"),
            new Line("Abilities", StatId.DodgeChance, "Dodge chance", "%"),
            new Line("Abilities", StatId.BeamRamp, "Beam build-up per pulse", "%"),
            new Line("Abilities", StatId.Splinter, "Splinter damage", "%"),
            new Line("Abilities", StatId.ShieldLayer, "Extra shield layers", ""),
            new Line("Abilities", StatId.DamageCut, "Damage taken reduced", ""),
            new Line("Abilities", StatId.DamageBonus, "Damage dealt bonus", ""),
            new Line("Abilities", StatId.DefensePercent, "Defense bonus", ""),
            new Line("Abilities", StatId.HitDefenseStacks, "Blood to Iron max stacks", ""),
            new Line("Abilities", StatId.HitPowerStacks, "Pain Into Power per hit", ""),
            new Line("Abilities", StatId.Regrowth, "Regrowth per second", ""),
            new Line("Abilities", StatId.LastLight, "Last Light", ""),
            new Line("Abilities", StatId.Undawning, "Undawning", ""),
            new Line("Abilities", StatId.ElementCycle, "Elemental Cycle per stack", ""),
            new Line("Abilities", StatId.Chimera, "Chimera Imbue", ""),
            new Line("Abilities", StatId.ImbueDiscount, "Imbue discount", ""),
            new Line("Abilities", StatId.StillDuration, "Stasis duration", ""),
            new Line("Abilities", StatId.ShotEcho, "Shot echo chance", ""),
            new Line("Abilities", StatId.DistanceDamage, "Damage per metre", ""),
            new Line("Abilities", StatId.RangedCrit, "Long range crit bonus", ""),
            new Line("Resonance", StatId.ResHardenedHide, "Hardened Hide", ""),
            new Line("Resonance", StatId.ResChargedRounds, "Charged Rounds", ""),
            new Line("Resonance", StatId.ResChainedWorks, "Chained Works", ""),
            new Line("Resonance", StatId.ResBorrowedHurt, "Borrowed Hurt", ""),
            new Line("Resonance", StatId.ResArmoredAim, "Armored Aim", ""),
            new Line("Resonance", StatId.ResSharedFrame, "Shared Frame", ""),
            new Line("Resonance", StatId.ResMaterialCraft, "Material Craft", ""),
            new Line("Resonance", StatId.ResLiveWire, "Live Wire", ""),
            new Line("Resonance", StatId.ResHeldVolley, "Held Volley", "")
        };

        /// <param name="who">The character to report on.</param>
        /// <param name="withWeapon">Stats including the held weapon (WeaponController.StatsWithWeapon), or null.</param>
        /// <param name="mana">Current mana, or a negative number when there is no mana pool.</param>
        public static List<StatRow> Build(CombatantBase who, IStatProvider withWeapon, float mana, float maxMana)
        {
            if (who == null) throw new ArgumentNullException("who");
            var rows = new List<StatRow>();

            var lv = who.Levels;
            Add(rows, "Character", "Level", lv.Level.ToString(), "");
            Add(rows, "Character", "XP", lv.IsMaxLevel ? "max level" : lv.CurrentXp + " / " + lv.XpToNext, "");
            Add(rows, "Character", "Skill points", lv.SkillPoints.ToString(), "");
            Add(rows, "Character", "Health", Num(who.Health.Current) + " / " + Num(who.Health.Max), "");
            if (mana >= 0f) Add(rows, "Character", "Mana", Num(mana) + " / " + Num(maxMana), "");

            for (int i = 0; i < Lines.Length; i++)
            {
                var line = Lines[i];
                float own = who.Stats.GetStat(line.Stat);
                float total = withWeapon != null ? withWeapon.GetStat(line.Stat) : own;

                var parts = new List<string>();
                float start = who.Stats.GetBase(line.Stat);
                if (start != 0f) parts.Add("Base " + Num(start));
                foreach (var share in who.Stats.Breakdown(line.Stat))
                {
                    if (share.Flat != 0f) parts.Add(share.Source + " " + Signed(share.Flat) + line.Unit);
                    if (share.Percent != 0f) parts.Add(share.Source + " x" + Num(1f + share.Percent / 100f));
                }
                if (Math.Abs(total - own) > 0.001f) parts.Add("Weapon " + Signed(total - own) + line.Unit);

                string value = Num(total) + line.Unit;
                if (line.Stat == StatId.Defense && total > 0f) value += "  (" + Num(100f - 100f * 100f / (100f + total)) + "% less damage)";
                Add(rows, line.Section, line.Name, value, string.Join(", ", parts.ToArray()));
            }

            foreach (var status in who.Status.Snapshot())
                Add(rows, "Active effects", status.Key, Num(status.Value) + "s left", "");

            return rows;
        }

        private static void Add(List<StatRow> rows, string section, string name, string value, string detail)
        {
            rows.Add(new StatRow { Section = section, Name = name, Value = value, Detail = detail });
        }

        private static string Num(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
        private static string Signed(float v) { return (v > 0f ? "+" : "") + Num(v); }
    }
}
