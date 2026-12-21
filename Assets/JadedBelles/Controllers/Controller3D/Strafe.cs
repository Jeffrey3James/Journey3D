using System;

namespace Characters
{
    public enum StrafeDirection { Forward, Back, Left, Right }

    /// <summary>Which way the body is moving relative to where it faces, snapped to four directions.</summary>
    public static class Strafe
    {
        const double Stickiness = 1.2;   // a new axis must beat the current one by this much, so diagonals do not flicker

        /// <param name="x">World movement X.</param>
        /// <param name="z">World movement Z.</param>
        /// <param name="yawDegrees">Where the body faces; 0 = +Z, 90 = +X.</param>
        /// <param name="current">Returned when standing still, and favoured on diagonals.</param>
        public static StrafeDirection Pick(float x, float z, float yawDegrees, StrafeDirection current)
        {
            if (x * x + z * z < 0.01f) return current;

            double yaw = yawDegrees * Math.PI / 180.0;
            double side = x * Math.Cos(yaw) - z * Math.Sin(yaw);
            double ahead = x * Math.Sin(yaw) + z * Math.Cos(yaw);

            bool wasSide = current == StrafeDirection.Left || current == StrafeDirection.Right;
            bool sideways = Math.Abs(side) * (wasSide ? Stickiness : 1.0) > Math.Abs(ahead) * (wasSide ? 1.0 : Stickiness);

            if (sideways) return side < 0 ? StrafeDirection.Left : StrafeDirection.Right;
            return ahead < 0 ? StrafeDirection.Back : StrafeDirection.Forward;
        }
    }
}
