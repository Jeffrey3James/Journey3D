using System;
using Game.Core;

namespace Game.Combat
{
    /// <summary>
    /// A held shield. While it is up, hits from the front are stopped and wear it down; wear it out and it breaks,
    /// leaving the holder open. Hits from the side or behind go through.
    /// </summary>
    public sealed class ShieldGuard
    {
        public float Strength = 30f;          // damage it can stop before breaking
        public float ArcDegrees = 120f;       // centred on the holder's facing
        public float RaiseDelay = 0.35f;      // opening after a swing before the shield is back up
        public float BreakSeconds = 1.5f;     // stunned after a break
        public float RecoverPerSecond = 0.2f; // share of Strength regained each second

        float _worn, _delay, _broken;

        public bool Raised { get; private set; }
        public bool Broken { get { return _broken > 0f; } }

        public event Action Blocked;
        public event Action GuardBroken;

        /// <param name="wantsUp">The holder is in a fight and free to block (not swinging).</param>
        public void Tick(float dt, bool wantsUp)
        {
            if (Broken) { _broken -= dt; Raised = false; return; }
            _worn = Math.Max(0f, _worn - Strength * RecoverPerSecond * dt);
            if (!wantsUp) { _delay = RaiseDelay; Raised = false; return; }
            if (_delay > 0f) _delay -= dt;
            Raised = _delay <= 0f;
        }

        /// <summary>True = the shield took the hit and no damage must be applied.</summary>
        public bool TryBlock(Vec2 holder, Vec2 facing, Vec2 attacker, float amount)
        {
            if (!Raised) return false;
            Vec2 to = (attacker - holder).Normalized;
            if (Vec2.Dot(facing.Normalized, to) < (float)Math.Cos(ArcDegrees * 0.5 * Math.PI / 180.0)) return false;

            _worn += amount;
            if (_worn < Strength) { if (Blocked != null) Blocked(); return true; }

            _worn = 0f;                       // the breaking hit is still stopped
            _broken = BreakSeconds;
            Raised = false;
            if (GuardBroken != null) GuardBroken();
            return true;
        }

        /// <summary>Shatters the shield whether or not it is worn down, stunning the holder.</summary>
        public void Break()
        {
            _worn = 0f;
            _broken = BreakSeconds;
            Raised = false;
            if (GuardBroken != null) GuardBroken();
        }

        public void Reset() { _worn = _delay = _broken = 0f; Raised = false; }
    }
}
