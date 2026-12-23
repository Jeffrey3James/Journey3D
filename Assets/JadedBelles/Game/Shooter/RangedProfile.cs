using System;
using System.Collections.Generic;

namespace Game.Shooter
{
    public enum ViewMode { ThirdPerson, FirstPerson }
    public enum RangedKind { Gun, Bow, Boomerang }

    /// <summary>
    /// How one weapon behaves in the 3D shooter. Damage, crit and on-hit effects still come from its WeaponData;
    /// this only says how it is triggered and how the shot travels. Register one per weapon id in RangedProfiles.
    /// </summary>
    [Serializable]
    public sealed class RangedProfile
    {
        public RangedKind Kind = RangedKind.Gun;

        // ---- shared
        public string AmmoItemId;               // bag item spent per shot; null or empty = no ammo
        public float FireInterval = 0.25f;      // seconds between shots
        public float Range = 40f;               // gun: ray length. arrow: how far it may fly. boomerang: longest throw
        public float HitRadius = 0f;            // thickness of the shot, 0 = a thin ray
        public float DamageMultiplier = 1f;
        public float Knockback = 0f;

        // ---- gun
        public bool Automatic;                  // hold to keep firing
        public int MagazineSize = 8;
        public float ReloadTime = 1.2f;
        public float SpreadDegrees = 1.5f;      // cone half angle from the hip
        public float AimSpreadScale = 0.35f;    // spread is multiplied by this while aiming
        public float BloomPerShot = 0.6f;       // degrees added by each shot
        public float BloomMax = 4f;
        public float BloomDecay = 8f;           // degrees per second
        public float RecoilPitch = 1.2f;        // camera kick, degrees
        public float RecoilYaw = 0.4f;          // random sideways kick, degrees either way
        public float FalloffStart = 20f;        // full damage up to here
        public float FalloffMin = 0.5f;         // damage share left at full Range

        // ---- bow
        public float DrawTime = 0.8f;           // seconds to full draw
        public float MinDraw = 0.2f;            // releasing below this share of a full draw cancels the shot
        public float MinSpeed = 14f;
        public float MaxSpeed = 42f;
        public float Gravity = 14f;             // pulls the arrow down
        public float MinDamageScale = 0.4f;     // damage share at the weakest draw

        // ---- boomerang
        public float ChargeTime = 0.6f;         // hold this long for the longest throw
        public float MinThrowRange = 7f;
        public float ThrowSpeed = 18f;
        public float CurveWidth = 0.22f;        // sideways bulge as a share of the throw range
        public float ReturnSpeed = 22f;         // used after it clips a wall
        public float CatchRadius = 0.8f;

        public float Falloff(float distance)
        {
            if (distance <= FalloffStart || Range <= FalloffStart) return 1f;
            float t = Math.Min(1f, (distance - FalloffStart) / (Range - FalloffStart));
            return 1f + (FalloffMin - 1f) * t;
        }

        public bool UsesAmmo { get { return !string.IsNullOrEmpty(AmmoItemId); } }

        public static RangedProfile Bow()
        {
            return new RangedProfile
            {
                Kind = RangedKind.Bow, AmmoItemId = "arrow", FireInterval = 0.35f, Range = 80f, HitRadius = 0.05f,
                DamageMultiplier = 1.5f, Knockback = 1.5f, SpreadDegrees = 0f, BloomPerShot = 0f, RecoilPitch = 0f, RecoilYaw = 0f
            };
        }

        public static RangedProfile Boomerang()
        {
            return new RangedProfile
            {
                Kind = RangedKind.Boomerang, FireInterval = 0.2f, Range = 18f, HitRadius = 0.35f, Knockback = 2f,
                SpreadDegrees = 0f, BloomPerShot = 0f, RecoilPitch = 0f, RecoilYaw = 0f
            };
        }

        public static RangedProfile Pistol()
        {
            return new RangedProfile { Kind = RangedKind.Gun, AmmoItemId = "pistol_ammo", FireInterval = 0.2f, Range = 45f };
        }
    }

    /// <summary>Which weapon ids are ranged in 3D, and how each behaves. Weapons not listed keep their melee behaviour.</summary>
    public static class RangedProfiles
    {
        static readonly Dictionary<int, RangedProfile> map = new Dictionary<int, RangedProfile>();

        public static void Register(int weaponId, RangedProfile profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            map[weaponId] = profile;
        }

        public static bool TryGet(int weaponId, out RangedProfile profile) { return map.TryGetValue(weaponId, out profile); }
        public static bool IsRanged(int weaponId) { return map.ContainsKey(weaponId); }
    }
}
