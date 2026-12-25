using System.Collections.Generic;
using Game.Weapons;

namespace Game.Combat
{
    /// <summary>
    /// The weapons enemies swing, by id. 100 (Beast Claw) is registered by CombatWorld; RegisterTiered adds the rest,
    /// one per tier plus an enraged version for the Boss's last phase. Player weapons use ids 1 to 99.
    ///
    /// Every swing has a long wind-up on purpose: the wind-up is the window the player reads and dodges in.
    /// Keep an enemy's Attack Range (on its BrainHost) a little under the weapon's reach, or it swings at nothing.
    ///
    ///   id   weapon        reach   what it does
    ///   100  Beast Claw    1.2     one slow swipe
    ///   101  Elite Rend    1.4     two quick swipes, the second hits harder and shoves
    ///   102  Brute Slam    2.2     swing, then a slow ground slam all around it
    ///   103  Titan Cleave  3.0     two wide cleaves, then a huge slam
    ///   104  Titan Fury    3.0     the same moves, faster and harder (the enraged phase)
    /// </summary>
    public static class EnemyWeapons
    {
        public const int BeastClaw = 100;
        public const int EliteRend = 101;
        public const int BruteSlam = 102;
        public const int TitanCleave = 103;
        public const int TitanFury = 104;
        public const int AxeAndShield = 105;

        /// <summary>Adds the tier weapons to the database. Safe to call again: ids that already exist are left alone.</summary>
        public static void RegisterTiered(WeaponDatabase db)
        {
            Add(db, EliteRendData());
            Add(db, AxeAndShieldData());
            Add(db, BruteSlamData());
            Add(db, TitanData(TitanCleave, "Titan Cleave", 12f, 2.5f, 1f));
            Add(db, TitanData(TitanFury, "Titan Fury", 14f, 3f, 1.35f));
        }

        static void Add(WeaponDatabase db, WeaponData data)
        {
            WeaponData existing;
            if (!db.TryGet(data.Id, out existing)) db.Register(data);
        }

        static WeaponData EliteRendData()
        {
            return new WeaponData
            {
                Id = EliteRend, DisplayName = "Elite Rend", Type = WeaponType.Sword,
                BaseDamage = 7f, DamagePerLevel = 1.5f, AttackSpeed = 1f,
                Combo = new List<AttackStep>
                {
                    Swing(cone: 1.4f, arc: 120f, mult: 1f,   windUp: 0.35f, recovery: 0.30f, comboWindow: 0.5f, knockback: 0f),
                    Swing(cone: 1.4f, arc: 140f, mult: 1.3f, windUp: 0.30f, recovery: 0.80f, comboWindow: 0f,   knockback: 3f)
                }
            };
        }

        // Timed to the Brutal Axe & Shield clips combo01_1 to combo01_3: WindUp is when the axe connects,
        // WindUp + Recovery is the clip's length. AttackSpeed slows clip and hit together.
        static WeaponData AxeAndShieldData()
        {
            return new WeaponData
            {
                Id = AxeAndShield, DisplayName = "Axe and Shield", Type = WeaponType.Axe,
                BaseDamage = 7f, DamagePerLevel = 1.5f, AttackSpeed = 0.85f,
                Combo = new List<AttackStep>
                {
                    Swing(cone: 1.9f, arc: 120f, mult: 1f,   windUp: 0.42f, recovery: 0.85f, comboWindow: 0.5f, knockback: 1f),
                    Swing(cone: 1.9f, arc: 140f, mult: 1.1f, windUp: 0.28f, recovery: 0.92f, comboWindow: 0.5f, knockback: 1f),
                    Swing(cone: 1.9f, arc: 110f, mult: 1.5f, windUp: 0.68f, recovery: 0.85f, comboWindow: 0f,   knockback: 4f)
                }
            };
        }

        static WeaponData BruteSlamData()
        {
            return new WeaponData
            {
                Id = BruteSlam, DisplayName = "Brute Slam", Type = WeaponType.Hammer,
                BaseDamage = 10f, DamagePerLevel = 2f, AttackSpeed = 1f,
                Combo = new List<AttackStep>
                {
                    Swing(cone: 1.8f, arc: 100f, mult: 1f, windUp: 0.45f, recovery: 0.40f, comboWindow: 0.8f, knockback: 2f),
                    Slam(radius: 2.2f, mult: 1.5f, windUp: 0.80f, recovery: 1.00f, knockback: 5f)
                }
            };
        }

        // Cleave, cleave, slam. The Fury version is the same weapon with a faster AttackSpeed (every timing is divided by it).
        static WeaponData TitanData(int id, string name, float baseDamage, float perLevel, float speed)
        {
            return new WeaponData
            {
                Id = id, DisplayName = name, Type = WeaponType.Axe,
                BaseDamage = baseDamage, DamagePerLevel = perLevel, AttackSpeed = speed,
                Combo = new List<AttackStep>
                {
                    Swing(cone: 1.9f, arc: 150f, mult: 1f,   windUp: 0.50f, recovery: 0.35f, comboWindow: 0.5f, knockback: 2f),
                    Swing(cone: 1.9f, arc: 150f, mult: 1.1f, windUp: 0.40f, recovery: 0.40f, comboWindow: 0.5f, knockback: 2f),
                    Slam(radius: 3.0f, mult: 2f, windUp: 0.90f, recovery: 1.10f, knockback: 8f)
                }
            };
        }

        static AttackStep Swing(float cone, float arc, float mult, float windUp, float recovery, float comboWindow, float knockback)
        {
            return new AttackStep
            {
                Style = AttackStyle.Swing, DamageMultiplier = mult, WindUp = windUp, Recovery = recovery,
                ComboWindow = comboWindow, Knockback = knockback,
                Shape = new AttackShape { Kind = ShapeKind.Cone, Range = cone, ArcDegrees = arc }
            };
        }

        static AttackStep Slam(float radius, float mult, float windUp, float recovery, float knockback)
        {
            return new AttackStep
            {
                Style = AttackStyle.Area, DamageMultiplier = mult, WindUp = windUp, Recovery = recovery,
                ComboWindow = 0f, Knockback = knockback,
                Shape = new AttackShape { Kind = ShapeKind.Circle, Range = radius }
            };
        }
    }
}
