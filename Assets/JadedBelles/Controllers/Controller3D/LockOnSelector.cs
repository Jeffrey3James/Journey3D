using System;
using System.Collections.Generic;

namespace Characters
{
    /// <summary>A lockable thing on the ground plane.</summary>
    public struct LockCandidate
    {
        public float X, Z;
        public LockCandidate(float x, float z) { X = x; Z = z; }
    }

    /// <summary>Pure C# target choice for lock-on. The engine-side wrapper supplies who is alive and visible.</summary>
    public static class LockOnSelector
    {
        const double RadToDeg = 180.0 / Math.PI;

        /// <summary>
        /// The first target: within range and within halfAngle of where the camera looks, preferring
        /// whoever is most central and closest. Returns an index into the list, or -1.
        /// </summary>
        public static int PickInitial(IList<LockCandidate> list, float px, float pz, float viewYaw, float range, float halfAngle)
        {
            int best = -1;
            double bestScore = double.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                double dist = Math.Sqrt(DistSq(list[i], px, pz));
                if (dist > range) continue;
                double off = Math.Abs(Wrap180(Bearing(list[i], px, pz) - viewYaw));
                if (off > halfAngle) continue;
                double score = off / 90.0 + dist / range;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        /// <summary>
        /// The next target clockwise around the player from the current one, wrapping around, so repeated
        /// presses visit every candidate. Returns current when there is nothing else.
        /// </summary>
        public static int Next(IList<LockCandidate> list, float px, float pz, int current)
        {
            int after = -1, first = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (i == current) continue;
                if (first < 0 || Compare(list, i, first, px, pz) < 0) first = i;
                if (Compare(list, i, current, px, pz) > 0 && (after < 0 || Compare(list, i, after, px, pz) < 0)) after = i;
            }
            if (after >= 0) return after;
            return first >= 0 ? first : current;
        }

        // Order: bearing, then distance, then index, so two enemies in a line are both reachable.
        static int Compare(IList<LockCandidate> list, int a, int b, float px, float pz)
        {
            int c = Bearing(list[a], px, pz).CompareTo(Bearing(list[b], px, pz));
            if (c != 0) return c;
            c = DistSq(list[a], px, pz).CompareTo(DistSq(list[b], px, pz));
            return c != 0 ? c : a.CompareTo(b);
        }

        static double Bearing(LockCandidate c, float px, float pz) { return Math.Atan2(c.X - px, c.Z - pz) * RadToDeg; }

        static float DistSq(LockCandidate c, float px, float pz)
        {
            float dx = c.X - px, dz = c.Z - pz;
            return dx * dx + dz * dz;
        }

        static double Wrap180(double degrees)
        {
            degrees %= 360.0;
            if (degrees > 180.0) degrees -= 360.0;
            else if (degrees < -180.0) degrees += 360.0;
            return degrees;
        }
    }
}
