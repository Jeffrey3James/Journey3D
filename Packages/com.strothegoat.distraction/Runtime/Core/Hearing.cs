using System;

namespace StroTheGoat.Distraction
{
    /// <summary>The hearing rule: silent outside the radius, then loudness fades linearly to nothing at the edge.</summary>
    public static class Hearing
    {
        /// <summary>How loud the sound is to a listener at (x, y, z). 0 when out of range.</summary>
        public static float Perceived(SoundEvent sound, float x, float y, float z)
        {
            if (sound.Radius <= 0f) return 0f;
            float dx = x - sound.X, dy = y - sound.Y, dz = z - sound.Z;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance > sound.Radius) return 0f;
            return sound.Loudness * (1f - distance / sound.Radius);
        }

        /// <summary>True when the listener hears it at or above the threshold. perceived is what they heard.</summary>
        public static bool TryHear(SoundEvent sound, float x, float y, float z, float threshold, out float perceived)
        {
            perceived = Perceived(sound, x, y, z);
            return perceived > 0f && perceived >= threshold;
        }
    }
}
