using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    /// <summary>Sample data to test with. Delete or replace with your JSON-driven weapons.</summary>
    public static class ExampleWeapons
    {
        public const int RustySword = 1;
        public const int HuntingBow = 2;
        public const int ApprenticeStaff = 3;
        public const int AbrahamsBlade = 4;

        public static void RegisterAll(WeaponDatabase db)
        {
            db.Register(new WeaponData {
              Id = AbrahamsBlade,
              DisplayName = "Abrahams Blade",
              Type = WeaponType.Sword,
              BaseDamage = 10f,
              DamagePerLevel = 2f,
              AttackSpeed = 1f,
              Combo = new List<AttackStep>
                {
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.0f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.1f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.6f, WindUp = 0.2f, Recovery = 0.35f, ComboWindow = 0f, Knockback = 4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.9f, ArcDegrees = 150f } }
                },
              StatBonuses = new List<StatBonus> { new StatBonus { Stat = StatId.Attack, Flat = 2f } }
            });
      
      // 3-hit melee combo; the finisher is a wide, knockback swing.
            db.Register(new WeaponData
            {
                Id = RustySword, DisplayName = "Rusty Sword", Type = WeaponType.Sword,
                BaseDamage = 10f, DamagePerLevel = 2f, AttackSpeed = 1f,
                Combo = new List<AttackStep>
                {
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.0f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.1f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.6f, WindUp = 0.2f, Recovery = 0.35f, ComboWindow = 0f, Knockback = 4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.9f, ArcDegrees = 150f } }
                },
                StatBonuses = new List<StatBonus> { new StatBonus { Stat = StatId.Attack, Flat = 2f } }
            });

            // Single ranged shot.
            db.Register(new WeaponData
            {
                Id = HuntingBow, DisplayName = "Hunting Bow", Type = WeaponType.Bow,
                BaseDamage = 8f, DamagePerLevel = 1.5f, AttackSpeed = 1f,
                Combo = new List<AttackStep>
                {
                    new AttackStep { Style = AttackStyle.Projectile, WindUp = 0.15f, Recovery = 0.3f, ComboWindow = 0f,
                        Projectile = new ProjectileData { Speed = 14f, Range = 11f, Radius = 0.2f } }
                },
                StatBonuses = new List<StatBonus> { new StatBonus { Stat = StatId.CritChance, Flat = 5f } }
            });

            // Mana-costing magic bolt with a chance to proc bonus fire damage.
            db.Register(new WeaponData
            {
                Id = ApprenticeStaff, DisplayName = "Apprentice Staff", Type = WeaponType.Staff, DamageType = DamageType.Magic,
                BaseDamage = 9f, DamagePerLevel = 2f, AttackSpeed = 0.9f,
                Combo = new List<AttackStep>
                {
                    new AttackStep { Style = AttackStyle.Projectile, WindUp = 0.2f, Recovery = 0.3f, ComboWindow = 0f, ManaCost = 3f,
                        Projectile = new ProjectileData { Speed = 10f, Range = 9f, Radius = 0.3f, Pierce = 1 } }
                },
                OnHitEffects = new List<OnHitEffect>
                {
                    new BonusDamageEffect { Chance = 0.3f, PercentOfHit = 0.5f, Type = DamageType.Fire }
                }
            });
        }
    }

  public static class JourneyToTheEndWeapons {

    public const int AbrahamsBlade = 1;

    public static void RegisterWeapons( WeaponDatabase db ) {
      db.Register(new WeaponData {
        Id = AbrahamsBlade,
        DisplayName = "Abrahams Blade",
        Type = WeaponType.Sword,
        BaseDamage = 10f,
        DamagePerLevel = 2f,
        AttackSpeed = 1f,
        Combo = new List<AttackStep>
                {
                    new() { Style = AttackStyle.Swing, DamageMultiplier = 1.0f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.1f, WindUp = 0.12f, Recovery = 0.18f, ComboWindow = 0.4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.6f, ArcDegrees = 90f } },
                    new AttackStep { Style = AttackStyle.Swing, DamageMultiplier = 1.6f, WindUp = 0.2f, Recovery = 0.35f, ComboWindow = 0f, Knockback = 4f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.9f, ArcDegrees = 150f } }
                },
        StatBonuses = new List<StatBonus> { new StatBonus { Stat = StatId.Attack, Flat = 2f } }
      });
    }
  }
}
