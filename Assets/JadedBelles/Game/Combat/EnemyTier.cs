namespace Game.Combat
{
    /// <summary>
    /// How tough an enemy is meant to feel. Appended values only: the number is saved in scenes and prefabs,
    /// so never reorder or remove.
    /// </summary>
    public enum EnemyTier { Normal, Elite, MiniBoss, Boss }

    /// <summary>
    /// The numbers behind one tier. Pure C#, so it can be tested and balanced without Unity.
    /// An enemy's own Max Health, XP and so on are its Normal values; the tier multiplies or adds to them.
    /// </summary>
    public sealed class EnemyTierProfile
    {
        public readonly EnemyTier Tier;

        /// <summary>Multiplies the enemy's own max health.</summary>
        public readonly float HealthMultiplier;
        /// <summary>Multiplies the XP it awards.</summary>
        public readonly float XpMultiplier;
        /// <summary>Flat damage added to every hit it lands (the Attack stat, so Defense still reduces it).</summary>
        public readonly float AttackBonus;
        /// <summary>Flat Defense stat: damage taken is multiplied by 100 / (100 + Defense).</summary>
        public readonly float DefenseBonus;
        /// <summary>Multiplies its walk and run speed.</summary>
        public readonly float SpeedMultiplier;
        /// <summary>Multiplies the knockback it takes. 0 = cannot be pushed.</summary>
        public readonly float KnockbackMultiplier;
        /// <summary>Plays the hurt reaction on every hit. Off for big enemies so a fight is not an endless stagger.</summary>
        public readonly bool Flinches;
        /// <summary>The weapon it swings when its Weapon Id is left at 0 (see EnemyWeapons).</summary>
        public readonly int DefaultWeaponId;

        public EnemyTierProfile(EnemyTier tier, float health, float xp, float attackBonus, float defenseBonus,
                                float speed, float knockback, bool flinches, int defaultWeaponId)
        {
            Tier = tier;
            HealthMultiplier = health;
            XpMultiplier = xp;
            AttackBonus = attackBonus;
            DefenseBonus = defenseBonus;
            SpeedMultiplier = speed;
            KnockbackMultiplier = knockback;
            Flinches = flinches;
            DefaultWeaponId = defaultWeaponId;
        }

        /// <summary>MiniBoss and Boss: the tiers that are fights of their own rather than part of a pack.</summary>
        public bool IsBossLike { get { return Tier == EnemyTier.MiniBoss || Tier == EnemyTier.Boss; } }
    }

    /// <summary>The one place the tier numbers live. Tune the table below to rebalance every Elite, MiniBoss and Boss at once.</summary>
    public static class EnemyTiers
    {
        //                                                                  hp     xp    +atk  +def  speed  knock  flinch  weapon
        public static readonly EnemyTierProfile Normal   = new EnemyTierProfile(EnemyTier.Normal,   1f,    1f,   0f,   0f,   1f,    1f,    true,   EnemyWeapons.BeastClaw);
        public static readonly EnemyTierProfile Elite    = new EnemyTierProfile(EnemyTier.Elite,    2.5f,  3f,   2f,   10f,  1.1f,  0.6f,  true,   EnemyWeapons.EliteRend);
        public static readonly EnemyTierProfile MiniBoss = new EnemyTierProfile(EnemyTier.MiniBoss, 6f,    8f,   4f,   20f,  1f,    0.3f,  false,  EnemyWeapons.BruteSlam);
        public static readonly EnemyTierProfile Boss     = new EnemyTierProfile(EnemyTier.Boss,     15f,   25f,  8f,   30f,  1f,    0.1f,  false,  EnemyWeapons.TitanCleave);

        /// <summary>The profile for a tier. A value that is not a known tier (a stale scene) falls back to Normal.</summary>
        public static EnemyTierProfile Get(EnemyTier tier)
        {
            switch (tier)
            {
                case EnemyTier.Elite: return Elite;
                case EnemyTier.MiniBoss: return MiniBoss;
                case EnemyTier.Boss: return Boss;
                default: return Normal;
            }
        }
    }
}
