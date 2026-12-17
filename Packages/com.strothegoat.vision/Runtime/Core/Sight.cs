using System;
using StroTheGoat.Senses;

namespace StroTheGoat.Vision
{
    /// <summary>The sight rule: close enough, inside the view cone, and nothing in the way.</summary>
    public static class Sight
    {
        public static bool InRange(VisionProfile p, float ex, float ey, float ez, float tx, float ty, float tz)
        {
            float dx = tx - ex, dy = ty - ey, dz = tz - ez;
            return dx * dx + dy * dy + dz * dz <= p.ViewDistance * p.ViewDistance;
        }

        /// <summary>Is the target inside the cone that opens along (fx, fy, fz)?</summary>
        public static bool InCone(VisionProfile p, float fx, float fy, float fz, float ex, float ey, float ez, float tx, float ty, float tz)
        {
            float dx = tx - ex, dy = ty - ey, dz = tz - ez;
            float dl = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            float fl = (float)Math.Sqrt(fx * fx + fy * fy + fz * fz);
            if (dl < 1e-5f || fl < 1e-5f) return true;      // standing on top of each other
            float cos = (fx * dx + fy * dy + fz * dz) / (fl * dl);
            float cosHalf = (float)Math.Cos(p.ViewAngle * 0.5f * Math.PI / 180.0);
            return cos >= cosHalf - 1e-6f;
        }

        /// <summary>All three checks. los may be null (then nothing blocks the view).</summary>
        public static bool Sees(VisionProfile p, ILineOfSight los,
                                float ex, float ey, float ez,
                                float fx, float fy, float fz,
                                float tx, float ty, float tz)
        {
            if (!InRange(p, ex, ey, ez, tx, ty, tz)) return false;
            if (!InCone(p, fx, fy, fz, ex, ey, ez, tx, ty, tz)) return false;
            return los == null || !los.IsBlocked(ex, ey, ez, tx, ty, tz);
        }
    }
}
