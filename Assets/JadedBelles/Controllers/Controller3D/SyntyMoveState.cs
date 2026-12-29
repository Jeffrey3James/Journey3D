using System;

namespace Characters
{
    /// <summary>
    /// The extra facts Synty's own controller reads to pick starts, stops, jumps, landings and leaning.
    /// Looks only; PlayerCore3D still owns the movement.
    /// </summary>
    public sealed class SyntyMoveState
    {
        const float HeldAfter = 0.15f;      // seconds of input before a tap counts as held (Synty's value)
        const float LeanTurnRate = 360f;    // degrees per second that counts as a full lean

        public bool Tapped { get; private set; }
        public bool Pressed { get; private set; }
        public bool Held { get; private set; }
        public bool Stopped { get; private set; } = true;
        public int Gait { get; private set; }               // 0 idle, 1 walk, 2 run, 3 sprint
        public float StartDirection { get; private set; }   // -180 to 180, relative to the facing when you set off
        public float Lean { get; private set; }
        public float FallingSeconds { get; private set; }

        float inputSeconds = -1f;
        float lastYaw;

        public void Update(float vx, float vy, float vz, float yaw, bool grounded, float runSpeed, float dt)
        {
            float speed = (float)Math.Sqrt(vx * vx + vz * vz);
            bool moving = speed > 0.1f;

            Tapped = moving && inputSeconds < 0f;
            if (Tapped) StartDirection = Wrap((float)(Math.Atan2(vx, vz) * 180.0 / Math.PI) - lastYaw);
            inputSeconds = !moving ? -1f : Tapped ? 0f : inputSeconds + dt;
            Pressed = moving && !Tapped && inputSeconds < HeldAfter;
            Held = moving && inputSeconds >= HeldAfter;
            Stopped = !moving;

            float share = speed / Math.Max(0.01f, runSpeed);
            Gait = !moving ? 0 : share <= 0.55f ? 1 : share <= 1.1f ? 2 : 3;

            float turnRate = dt > 0f ? Wrap(yaw - lastYaw) / dt : 0f;
            float target = moving ? Math.Max(-1f, Math.Min(1f, turnRate / LeanTurnRate)) : 0f;
            Lean += (target - Lean) * Math.Min(1f, 5f * dt);
            lastYaw = yaw;

            FallingSeconds = !grounded && vy < 0f ? FallingSeconds + dt : 0f;
        }

        static float Wrap(float degrees) => degrees - 360f * (float)Math.Floor((degrees + 180f) / 360f);
    }
}
