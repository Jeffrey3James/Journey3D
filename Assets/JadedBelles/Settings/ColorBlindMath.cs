using System;

namespace Settings
{
    public enum ColorBlindMode { Off = 0, Protanopia = 1, Deuteranopia = 2, Tritanopia = 3 }

    /// <summary>
    /// The colour correction as a 3x3 matrix (daltonisation): simulate what is lost (Machado 2009, full severity),
    /// then move that lost difference into channels the player can see. Rows are red, green, blue OUT.
    /// </summary>
    public static class ColorBlindMath
    {
        public static float[,] Correction(ColorBlindMode mode, float strength)
        {
            var result = new float[,] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            if (mode == ColorBlindMode.Off) return result;

            float[,] seen =
                mode == ColorBlindMode.Protanopia ? new float[,] { { 0.152286f, 1.052583f, -0.204868f }, { 0.114503f, 0.786281f, 0.099216f }, { -0.003882f, -0.048116f, 1.051998f } } :
                mode == ColorBlindMode.Deuteranopia ? new float[,] { { 0.367322f, 0.860646f, -0.227968f }, { 0.280085f, 0.672501f, 0.047413f }, { -0.011820f, 0.042940f, 0.968881f } } :
                new float[,] { { 1.255528f, -0.076749f, -0.178779f }, { -0.078411f, 0.930809f, 0.147602f }, { 0.004733f, 0.691367f, 0.303900f } };
            float[,] shift =
                mode == ColorBlindMode.Tritanopia ? new float[,] { { 1, 0, 0.7f }, { 0, 1, 0.7f }, { 0, 0, 0 } } :
                new float[,] { { 0, 0, 0 }, { 0.7f, 1, 0 }, { 0.7f, 0, 1 } };

            strength = Math.Max(0f, Math.Min(1f, strength));
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    for (int k = 0; k < 3; k++)
                        result[r, c] += strength * shift[r, k] * ((k == c ? 1f : 0f) - seen[k, c]);
            return result;
        }
    }
}
