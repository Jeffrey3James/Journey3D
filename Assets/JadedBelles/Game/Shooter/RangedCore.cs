using System;

namespace Game.Shooter
{
    /// <summary>Where ammo lives (the bag, in the game).</summary>
    public interface IAmmoSource
    {
        int Count(string itemId);
        bool TryTake(string itemId, int amount);
    }

    public enum RangedState { Ready, Drawing, Reloading, Thrown }

    /// <summary>One shot leaving the weapon. Charge is 0..1: bow draw or boomerang wind-up; 1 for guns.</summary>
    public struct ShotRequest
    {
        public RangedProfile Profile;
        public float Charge;
        public float SpreadDegrees;
    }

    /// <summary>
    /// The trigger rules: draw and release, semi and automatic fire, magazine and reload, throw and catch.
    /// Call Update every frame with whether the attack button is held.
    ///
    /// Loaded rounds are only a counter: ammo leaves the bag when it is fired, so saving or swapping weapons never loses any.
    /// </summary>
    public sealed class RangedCore
    {
        readonly IAmmoSource ammo;
        bool wasHeld;
        float cooldown, drawn, reloadLeft;

        public RangedProfile Profile { get; private set; }
        public RangedState State { get; private set; }
        public int Loaded { get; private set; }
        public float Bloom { get; private set; }

        public event Action<ShotRequest> Fired;
        public event Action DryFired;               // pulled the trigger with no ammo
        public event Action ReloadStarted;

        public RangedCore(IAmmoSource ammo) { this.ammo = ammo; }

        /// <summary>0..1 while drawing a bow or winding up a throw.</summary>
        public float Charge
        {
            get
            {
                if (State != RangedState.Drawing || Profile == null) return 0f;
                float full = Profile.Kind == RangedKind.Bow ? Profile.DrawTime : Profile.ChargeTime;
                return full <= 0f ? 1f : Math.Min(1f, drawn / full);
            }
        }

        public int Reserve { get { return Profile != null && Profile.UsesAmmo ? ammo.Count(Profile.AmmoItemId) : 0; } }

        /// <summary>Switches weapon. loaded = what was left in this weapon's magazine; -1 loads a full one if the bag allows.</summary>
        public void Equip(RangedProfile profile, int loaded = -1)
        {
            Profile = profile;
            State = RangedState.Ready;
            cooldown = drawn = reloadLeft = 0f;
            Bloom = 0f;
            wasHeld = true;   // a button already held must be let go first
            Loaded = 0;
            if (profile == null || profile.Kind != RangedKind.Gun) return;
            int want = loaded < 0 ? profile.MagazineSize : Math.Min(loaded, profile.MagazineSize);
            Loaded = profile.UsesAmmo ? Math.Min(want, ammo.Count(profile.AmmoItemId)) : want;
        }

        /// <summary>Drops a draw or reload without firing (rolled, got hit, menu opened). A boomerang in the air stays there.</summary>
        public void Cancel()
        {
            if (State == RangedState.Drawing || State == RangedState.Reloading) State = RangedState.Ready;
            drawn = reloadLeft = 0f;
            wasHeld = true;
        }

        public void Caught()
        {
            if (State != RangedState.Thrown) return;
            State = RangedState.Ready;
            cooldown = Profile.FireInterval;
            wasHeld = true;   // still swinging the side blade must not throw again
        }

        public bool Reload()
        {
            if (Profile == null || Profile.Kind != RangedKind.Gun || State != RangedState.Ready) return false;
            if (Loaded >= Profile.MagazineSize) return false;
            if (Profile.UsesAmmo && ammo.Count(Profile.AmmoItemId) <= Loaded) return false;
            State = RangedState.Reloading;
            reloadLeft = Profile.ReloadTime;
            if (ReloadStarted != null) ReloadStarted();
            return true;
        }

        public void Update(float dt, bool held, bool aiming = false)
        {
            bool pressed = held && !wasHeld;
            bool released = !held && wasHeld;
            wasHeld = held;
            if (Profile == null) return;

            cooldown = Math.Max(0f, cooldown - dt);
            Bloom = Math.Max(0f, Bloom - Profile.BloomDecay * dt);

            switch (Profile.Kind)
            {
                case RangedKind.Gun: UpdateGun(dt, held, pressed, aiming); break;
                default: UpdateCharged(dt, held, pressed, released); break;
            }
        }

        void UpdateGun(float dt, bool held, bool pressed, bool aiming)
        {
            if (State == RangedState.Reloading)
            {
                reloadLeft -= dt;
                if (reloadLeft > 0f) return;
                Loaded = Profile.UsesAmmo ? Math.Min(Profile.MagazineSize, ammo.Count(Profile.AmmoItemId)) : Profile.MagazineSize;
                State = RangedState.Ready;
                return;
            }

            bool trigger = Profile.Automatic ? held : pressed;
            if (!trigger || cooldown > 0f) return;

            if (Loaded <= 0 || (Profile.UsesAmmo && !ammo.TryTake(Profile.AmmoItemId, 1)))
            {
                Loaded = 0;
                if (!Reload() && pressed && DryFired != null) DryFired();
                return;
            }

            Loaded--;
            cooldown = Profile.FireInterval;
            float spread = (Profile.SpreadDegrees + Bloom) * (aiming ? Profile.AimSpreadScale : 1f);
            Bloom = Math.Min(Profile.BloomMax, Bloom + Profile.BloomPerShot);
            Emit(1f, spread);
        }

        // Bow and boomerang: press to start, release to let go.
        void UpdateCharged(float dt, bool held, bool pressed, bool released)
        {
            if (State == RangedState.Ready)
            {
                if (!pressed || cooldown > 0f) return;
                if (Profile.UsesAmmo && ammo.Count(Profile.AmmoItemId) <= 0)
                {
                    if (DryFired != null) DryFired();
                    return;
                }
                State = RangedState.Drawing;
                drawn = 0f;
                return;
            }

            if (State != RangedState.Drawing) return;
            if (held) { drawn += dt; return; }
            if (!released) return;

            float charge = Charge;
            State = RangedState.Ready;
            drawn = 0f;

            if (Profile.Kind == RangedKind.Bow)
            {
                if (charge < Profile.MinDraw) return;
                if (Profile.UsesAmmo && !ammo.TryTake(Profile.AmmoItemId, 1)) return;
                cooldown = Profile.FireInterval;
            }
            else State = RangedState.Thrown;

            Emit(charge, 0f);
        }

        void Emit(float charge, float spread)
        {
            if (Fired != null) Fired(new ShotRequest { Profile = Profile, Charge = charge, SpreadDegrees = spread });
        }
    }
}
