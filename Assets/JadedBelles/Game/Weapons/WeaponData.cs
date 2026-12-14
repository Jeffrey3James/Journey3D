using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    [Serializable]
    public class AttackShape
    {
        public ShapeKind Kind = ShapeKind.Cone;
        public float Range = 1.5f;
        public float ArcDegrees = 90f;   // Cone only
        public float Width = 0.6f;       // Line only

        /// <summary>facing must be normalized.</summary>
        public bool Contains(Vec2 origin, Vec2 facing, Vec2 pos, float targetRadius)
        {
            Vec2 d = pos - origin;
            float dist = d.Length;

            switch (Kind)
            {
                case ShapeKind.Circle:
                    return dist <= Range + targetRadius;

                case ShapeKind.Cone:
                {
                    if (dist > Range + targetRadius) return false;
                    if (dist <= targetRadius) return true;
                    float half = ArcDegrees * 0.5f * (float)Math.PI / 180f;
                    half += (float)Math.Asin(Math.Min(1f, targetRadius / dist)); // account for target size
                    if (half >= (float)Math.PI) return true;
                    float cos = Vec2.Dot(facing, d) / dist;
                    return cos >= (float)Math.Cos(half);
                }

                case ShapeKind.Line:
                {
                    float along = Vec2.Dot(facing, d);
                    if (along < -targetRadius || along > Range + targetRadius) return false;
                    float perp = Math.Abs(facing.X * d.Y - facing.Y * d.X);
                    return perp <= Width * 0.5f + targetRadius;
                }
            }
            return false;
        }
    }

    [Serializable]
    public class ProjectileData
    {
        public float Speed = 12f;
        public float Range = 10f;
        public float Radius = 0.25f;
        public int Pierce = 0;             // extra targets it passes through
        public int Count = 1;
        public float SpreadDegrees = 0f;   // total fan angle when Count > 1
    }

    /// <summary>One link in a weapon's combo chain.</summary>
    [Serializable]
    public class AttackStep
    {
        public AttackStyle Style = AttackStyle.Swing;
        public AttackShape Shape = new AttackShape();   // melee styles
        public ProjectileData Projectile;               // Projectile style
        public float DamageMultiplier = 1f;
        public float WindUp = 0.12f;       // seconds until the hit lands
        public float Recovery = 0.2f;      // seconds after the hit before you can act
        public float ComboWindow = 0.4f;   // seconds to chain the next step after recovery
        public float Knockback = 0f;
        public float ManaCost = 0f;
        public int MaxTargets = 0;         // 0 = unlimited, otherwise nearest first
    }

    [Serializable]
    public class StatBonus
    {
        public StatId Stat;
        public float Flat;
        public float Percent;
    }

    [Serializable]
    public class WeaponData
    {
        public int Id;
        public string DisplayName;
        public WeaponType Type;
        public DamageType DamageType = DamageType.Physical;
        public int RequiredLevel = 1;

        public float BaseDamage = 10f;
        public float DamagePerLevel = 2f;   // linear, matches ability scaling
        public float AttackSpeed = 1f;      // multiplies all step timings (2 = twice as fast)

        public List<AttackStep> Combo = new List<AttackStep>();
        public List<StatBonus> StatBonuses = new List<StatBonus>();
        public List<OnHitEffect> OnHitEffects = new List<OnHitEffect>();

        public int GrantedAbilityId = 0;    // 0 = none; read by your ability/hotbar code
    }

    /// <summary>A specific weapon the player owns: data + level + rarity + rolled bonuses.</summary>
    public sealed class WeaponInstance
    {
        public int InstanceId;
        public WeaponData Data;
        public int Level = 1;
        public WeaponRarity Rarity = WeaponRarity.Common;
        public List<StatBonus> ExtraBonuses = new List<StatBonus>();   // loot-rolled affixes

        // Tweak freely. Indexed by WeaponRarity.
        public static readonly float[] RarityDamage = { 1f, 1.1f, 1.25f, 1.45f, 1.75f };

        public float BaseDamage
        {
            get
            {
                float d = Data.BaseDamage + Data.DamagePerLevel * (Level - 1);
                return d * RarityDamage[(int)Rarity];
            }
        }

        public void GetStatBonus(StatId stat, out float flat, out float percent)
        {
            flat = 0f; percent = 0f;
            Accumulate(Data.StatBonuses, stat, ref flat, ref percent);
            Accumulate(ExtraBonuses, stat, ref flat, ref percent);
        }

        private static void Accumulate(List<StatBonus> list, StatId stat, ref float flat, ref float percent)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Stat != stat) continue;
                flat += list[i].Flat;
                percent += list[i].Percent;
            }
        }
    }

    /// <summary>Wraps your stat system and layers the equipped weapon's bonuses on top: (value + flat) * (1 + percent/100).</summary>
    public sealed class WeaponStatProvider : IStatProvider
    {
        private readonly IStatProvider _inner;
        public WeaponInstance Weapon;

        public WeaponStatProvider(IStatProvider inner) { _inner = inner; }

        public float GetStat(StatId stat)
        {
            float v = _inner.GetStat(stat);
            if (Weapon == null) return v;
            float flat, pct;
            Weapon.GetStatBonus(stat, out flat, out pct);
            return (v + flat) * (1f + pct / 100f);
        }
    }
}
