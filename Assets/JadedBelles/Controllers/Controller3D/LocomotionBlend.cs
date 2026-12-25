using System;

namespace Characters
{
    /// <summary>
    /// The numbers Synty's locomotion blend trees read, worked out from how the body is moving.
    /// Changes how things look only; PlayerCore3D still owns the real movement.
    /// </summary>
    public sealed class LocomotionBlend
    {
        // The speeds Synty placed their clips at in the blend tree (metres per second).
        public const float WalkClip = 1.4f, RunClip = 2.5f, SprintClip = 7f;

        const float WalkShare = 0.4f;                     // our walk, as a share of MoveSpeed
        const float ForwardMin = -55f, ForwardMax = 125f; // move angles that use the forward strafe set
        const float SpeedDamp = 10f, DirectionDamp = 20f, ForwardDamp = 5f;
        const float SwordDamp = 20f;
        const float ArmShare = 0.65f;   // Synty's guide: 0.6 to 0.7, so the arm keeps some of the run swing

        public float MoveSpeed { get; private set; }
        public float DirectionX { get; private set; }
        public float DirectionZ { get; private set; } = 1f;
        public float ForwardStrafe { get; private set; } = 1f;
        public float Strafing { get; private set; }
        public float PlayRate { get; private set; } = 1f;
        float sword;
        public float SwordArmWeight => sword * ArmShare;
        public float SwordHandWeight => sword;
        float guard;
        public float GuardWeight => guard;

        /// <param name="runSpeed">Our full running speed, after speed stats.</param>
        /// <param name="sprintMultiplier">Sprint speed as a multiple of runSpeed.</param>
        public void Update(float vx, float vz, float yawDegrees, float runSpeed, float sprintMultiplier, bool lockedOn, float dt)
        {
            float speed = (float)Math.Sqrt(vx * vx + vz * vz);
            float share = speed / Math.Max(0.01f, runSpeed);

            float target;
            if (share <= WalkShare) target = WalkClip * share / WalkShare;
            else if (share <= 1f) target = Lerp(WalkClip, RunClip, (share - WalkShare) / (1f - WalkShare));
            else target = Lerp(RunClip, SprintClip, (share - 1f) / Math.Max(0.01f, sprintMultiplier - 1f));
            if (lockedOn) target = Math.Min(target, RunClip);   // Synty has no strafing sprint

            MoveSpeed = Damp(MoveSpeed, target, SpeedDamp, dt);
            Strafing = Damp(Strafing, lockedOn ? 1f : 0f, DirectionDamp, dt);

            float x = 0f, z = 1f;   // unlocked: the body faces where it goes
            if (lockedOn && speed > 0.1f)
            {
                double yaw = yawDegrees * Math.PI / 180.0;
                x = (float)(vx * Math.Cos(yaw) - vz * Math.Sin(yaw)) / speed;
                z = (float)(vx * Math.Sin(yaw) + vz * Math.Cos(yaw)) / speed;
            }
            DirectionX = Damp(DirectionX, x, DirectionDamp, dt);
            DirectionZ = Damp(DirectionZ, z, DirectionDamp, dt);

            double angle = Math.Atan2(x, z) * 180.0 / Math.PI;
            float forward = angle >= ForwardMin && angle <= ForwardMax ? 1f : 0f;
            ForwardStrafe = Damp(ForwardStrafe, forward, ForwardDamp, dt);

            // Speed the clips up or down so the feet keep pace with the ground.
            PlayRate = Math.Max(0.6f, Math.Min(1.7f, speed / Math.Max(WalkClip * 0.5f, target)));
        }

        /// <param name="holding">Armed, and the body is playing idle, locomotion or air clips rather than a sword action.</param>
        public void UpdateSwordPose(bool holding, float dt) => sword = Damp(sword, holding ? 1f : 0f, SwordDamp, dt);

        public void UpdateGuardPose(bool blocking, float dt) => guard = Damp(guard, blocking ? 1f : 0f, SwordDamp, dt);

        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
        static float Damp(float from, float to, float rate, float dt) => Lerp(from, to, 1f - (float)Math.Exp(-rate * dt));
    }
}
