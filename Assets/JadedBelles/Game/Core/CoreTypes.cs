using System;

namespace Game.Core
{
    // The 7 primary stats. Shared by every system.
    public enum StatId { Attack, Defense, Speed, CritChance, CritDamage, Block, Mana, EmissionDiscount, BindDiscount, BindDuration, ImbueDuration,
        RegenPercent, MaxHealthPercent, ReachRange, ReachHaste, BindRange, ConstructDuration, ConstructHaste, ConstructDurability, ConstructDiscount,
        Stamina, StaminaPercent, StaminaRegenPercent, KnockbackResist, AimWidth, ImbueHaste, TetheredMiss,
        MeleeBonusHealthy, StillDefense, ImbueCrit, ElementMemory, ElementDuration, StillDamage, LongRangeDamage, FullManaDamage, ShieldRegen, ExtraBind,
        MeleeReflect, LastStand, DodgeChance, BeamRamp, Splinter, ShieldLayer,
        ResHardenedHide, ResChargedRounds, ResChainedWorks, ResBorrowedHurt, ResArmoredAim, ResSharedFrame, ResMaterialCraft, ResLiveWire, ResHeldVolley,
        DamageCut, DamageBonus, DefensePercent, HitDefenseStacks, HitPowerStacks, Regrowth, LastLight, Undawning, ElementCycle, Chimera, ImbueDiscount, StillDuration, ShotEcho, DistanceDamage, RangedCrit }

    /// <summary>Engine-free 2D vector so the assembly stays pure C#.</summary>
    [Serializable]
    public struct Vec2
    {
        public float X;
        public float Y;

        public Vec2(float x, float y) { X = x; Y = y; }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public float SqrLength { get { return X * X + Y * Y; } }
        public float Length { get { return (float)Math.Sqrt(SqrLength); } }

        public Vec2 Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-6f ? new Vec2(X / l, Y / l) : Zero;
            }
        }

        public static float Dot(Vec2 a, Vec2 b) { return a.X * b.X + a.Y * b.Y; }
        public static float Distance(Vec2 a, Vec2 b) { return (a - b).Length; }

        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Y + b.Y); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Y - b.Y); }
        public static Vec2 operator *(Vec2 a, float s) { return new Vec2(a.X * s, a.Y * s); }

        public Vec2 Rotated(float degrees)
        {
            float r = degrees * (float)Math.PI / 180f;
            float c = (float)Math.Cos(r);
            float s = (float)Math.Sin(r);
            return new Vec2(X * c - Y * s, X * s + Y * c);
        }
    }
}
