using System;

namespace JadedBelles.LocalPlayers
{
    /// <summary>Shared-screen party rules on the ground plane (x, z). Pure C#.</summary>
    public static class PartyRules
    {
        /// <summary>
        /// The screen edge: at or beyond maxRadius from the center, the part of a velocity that heads further out
        /// is removed. Sliding along the edge and walking back in still work.
        /// </summary>
        public static void KeepInFrame(float x, float z, float centerX, float centerZ, float maxRadius, ref float vx, ref float vz)
        {
            float dx = x - centerX, dz = z - centerZ;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (distance < maxRadius || distance < 0.0001f) return;
            dx /= distance;
            dz /= distance;
            float outward = vx * dx + vz * dz;
            if (outward <= 0f) return;
            vx -= dx * outward;
            vz -= dz * outward;
        }
    }
}
