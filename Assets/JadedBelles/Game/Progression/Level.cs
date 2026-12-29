using System;

using Game.Core;

namespace Game.Progression
{
    public interface IXpCurve
    {
        /// <summary>XP needed to go from this level to the next.</summary>
        int XpToNext(int level);
    }

    /// <summary>XP = Base * level ^ Exponent. Tweak or swap for a table-driven curve.</summary>
    public sealed class PolynomialXpCurve : IXpCurve
    {
        public float Base = 100f;
        public float Exponent = 1.5f;
        public int XpToNext(int level) { return Math.Max(1, (int)Math.Round(Base * Math.Pow(level, Exponent))); }
    }

    /// <summary>Put on enemies/NPCs so a kill can award XP: if (target is IXpSource x) levels.AddXp(x.XpValue).</summary>
    public interface IXpSource { int XpValue { get; } }

    public sealed class LevelSystem
    {
        public IXpCurve Curve;
        public int MaxLevel;

        // Every level-up grants one Skill Point and one Paragon Point (matches the ability system's progression).
        public int SkillPointsPerLevel = 1;
        public int ParagonPointsPerLevel = 1;

        /// <summary>While true, levelling gives no Skill Points (the story has not opened the skill tree yet).</summary>
        public bool SkillPointsLocked;

        public int Level { get; private set; }
        public int CurrentXp { get; private set; }
        public int SkillPoints { get; private set; }
        public int ParagonPoints { get; private set; }

        public event Action<int> XpGained;
        public event Action<int, int> LevelUp;   // (oldLevel, newLevel), fires once even for multi-level jumps

        public LevelSystem(int maxLevel = 50, IXpCurve curve = null)
        {
            MaxLevel = Math.Max(1, maxLevel);
            Curve = curve ?? new PolynomialXpCurve();
            Level = 1;
        }

        public bool IsMaxLevel { get { return Level >= MaxLevel; } }
        public int XpToNext { get { return IsMaxLevel ? 0 : Curve.XpToNext(Level); } }
        public float Progress { get { return IsMaxLevel ? 1f : (float)CurrentXp / XpToNext; } }

        /// <summary>Adds XP, rolls over extra levels, returns how many levels were gained.</summary>
        public int AddXp(int amount)
        {
            if (amount <= 0 || IsMaxLevel) return 0;

            if (XpGained != null) XpGained(amount);
            int oldLevel = Level;
            CurrentXp += amount;

            while (!IsMaxLevel && CurrentXp >= Curve.XpToNext(Level))
            {
                CurrentXp -= Curve.XpToNext(Level);
                Level++;
                if (!SkillPointsLocked) SkillPoints += SkillPointsPerLevel;
                ParagonPoints += ParagonPointsPerLevel;
            }
            if (IsMaxLevel) CurrentXp = 0;

            int gained = Level - oldLevel;
            if (gained > 0 && LevelUp != null) LevelUp(oldLevel, Level);
            return gained;
        }

        /// <summary>Opens Skill Points with a starting amount. Does nothing if they are already open, so it is safe to call again.</summary>
        public bool UnlockSkillPoints(int startingPoints)
        {
            if (!SkillPointsLocked) return false;
            SkillPointsLocked = false;
            SkillPoints = Math.Max(0, startingPoints);
            return true;
        }

        public bool SpendSkillPoints(int n = 1)
        {
            if (n <= 0 || SkillPoints < n) return false;
            SkillPoints -= n;
            return true;
        }

        public bool SpendParagonPoints(int n = 1)
        {
            if (n <= 0 || ParagonPoints < n) return false;
            ParagonPoints -= n;
            return true;
        }

        /// <summary>Respec is free: hand spent points back.</summary>
        public void RefundSkillPoints(int n) { if (n > 0) SkillPoints += n; }
        public void RefundParagonPoints(int n) { if (n > 0) ParagonPoints += n; }

        /// <summary>For loading saves. Does not fire LevelUp or grant points.</summary>
        public void Load(int level, int xp, int skillPoints, int paragonPoints)
        {
            Level = Math.Max(1, Math.Min(MaxLevel, level));
            CurrentXp = Math.Max(0, xp);
            SkillPoints = Math.Max(0, skillPoints);
            ParagonPoints = Math.Max(0, paragonPoints);
        }
    }

    /// <summary>Per-level stat gains applied to a StatSheet: gain = perLevel * (level - 1).</summary>
    public sealed class LevelStatGrowth : IStatSource
    {
        public string StatSourceName { get { return "Level"; } }

        private readonly float[] _perLevel = new float[Enum.GetValues(typeof(StatId)).Length];

        public void Set(StatId stat, float perLevel) { _perLevel[(int)stat] = perLevel; }

        public void Apply(StatSheet sheet, int level)
        {
            sheet.RemoveModifiers(this);
            for (int i = 0; i < _perLevel.Length; i++)
                if (_perLevel[i] != 0f) sheet.AddModifier(this, (StatId)i, _perLevel[i] * (level - 1));
        }
    }
}
