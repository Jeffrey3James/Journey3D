using System;

namespace Characters
{
    /// <summary>
    /// Pure C# stamina pool. Running it dry locks sprint until part of it is back,
    /// so holding the button does not stutter between sprint and run.
    /// </summary>
    public sealed class Stamina
    {
        public float Max = 100f;
        public float DrainPerSecond = 20f;
        public float RegenPerSecond = 25f;
        public float RegenDelay = 0.8f;             // seconds of rest before it starts coming back
        public float RecoverFraction = 0.25f;       // after running dry, sprint returns at this much

        public float Current { get; private set; } = 100f;
        public bool Exhausted { get; private set; }
        public float Fraction { get { return Max > 0f ? Current / Max : 0f; } }
        public bool CanSprint { get { return !Exhausted && Current > 0f; } }

        float rested;

        public void Tick(float dt, bool draining)
        {
            if (draining)
            {
                rested = 0f;
                Current = Math.Max(0f, Current - DrainPerSecond * dt);
                if (Current <= 0f) Exhausted = true;
                return;
            }
            rested += dt;
            if (rested >= RegenDelay) Current = Math.Min(Max, Current + RegenPerSecond * dt);
            if (Exhausted && Current >= Max * RecoverFraction) Exhausted = false;
        }

        /// <summary>Changes the size of the pool. A bigger pool adds the difference, so a full bar stays full.</summary>
        public void SetMax(float max)
        {
            max = Math.Max(1f, max);
            if (max == Max) return;
            Current = Math.Max(0f, Math.Min(max, Current + Math.Max(0f, max - Max)));
            Max = max;
        }

        public void Restore(float amount)
        {
            Current = Math.Min(Max, Current + Math.Max(0f, amount));
            if (Exhausted && Current >= Max * RecoverFraction) Exhausted = false;
        }

        public void Refill()
        {
            Current = Max;
            Exhausted = false;
            rested = 0f;
        }
    }
}
