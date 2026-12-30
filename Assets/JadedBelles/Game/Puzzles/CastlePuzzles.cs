using System;

namespace Game.CastleRiddles
{
    /// <summary>Five braziers in a row. Striking one flips it and its neighbours; light all five.</summary>
    public sealed class BrazierRow
    {
        public const int Count = 5;
        public readonly bool[] Lit = new bool[Count];

        public BrazierRow() { Reset(); }

        /// <summary>The start is made by striking a solved row, so it can always be solved.</summary>
        public void Reset()
        {
            for (int i = 0; i < Count; i++) Lit[i] = true;
            Strike(0); Strike(2); Strike(3);
        }

        public void Strike(int index)
        {
            for (int i = Math.Max(0, index - 1); i <= Math.Min(Count - 1, index + 1); i++) Lit[i] = !Lit[i];
        }

        public bool Solved { get { return Array.TrueForAll(Lit, l => l); } }
    }

    /// <summary>A 3 by 3 grid of lava channels. Turn them until lava runs from the west side to the east side of the middle row.</summary>
    public sealed class LavaGrid
    {
        public const int Size = 3;
        public const int North = 1, East = 2, South = 4, West = 8;

        // Row 0 is south. Open sides of each channel; the start is scrambled.
        readonly int[] open =
        {
            North | South, East | West,  North | East,
            South | West,  North | South, South | West,
            North | East,  North | South, East | South,
        };

        public int Open(int x, int z) { return open[z * Size + x]; }

        public void Turn(int x, int z)
        {
            int m = open[z * Size + x];
            open[z * Size + x] = ((m << 1) | (m >> 3)) & 15;   // a quarter turn clockwise
        }

        /// <summary>Which channels have lava in them now.</summary>
        public bool[] Flow()
        {
            var wet = new bool[Size * Size];
            Fill(wet, 0, 1, West);
            return wet;
        }

        public bool Solved { get { return Flow()[1 * Size + 2] && (Open(2, 1) & East) != 0; } }

        void Fill(bool[] wet, int x, int z, int from)
        {
            if (x < 0 || z < 0 || x >= Size || z >= Size) return;
            int i = z * Size + x;
            if (wet[i] || (open[i] & from) == 0) return;
            wet[i] = true;
            if ((open[i] & North) != 0) Fill(wet, x, z + 1, South);
            if ((open[i] & East) != 0) Fill(wet, x + 1, z, West);
            if ((open[i] & West) != 0) Fill(wet, x - 1, z, East);
            if ((open[i] & South) != 0) Fill(wet, x, z - 1, North);
        }
    }

    /// <summary>Stones over lava that cool and heat in a wave. A whole row changes together, and the wave runs south, away from the player.</summary>
    public static class CoolingWave
    {
        public const float Cycle = 3.6f, CoolFor = 2.4f, Step = 1.2f;

        static float At(float time, int column, int row) { return ((time - row * Step) % Cycle + Cycle) % Cycle; }

        public static bool IsCool(float time, int column, int row) { return At(time, column, row) < CoolFor; }

        /// <summary>Cool, but about to heat.</summary>
        public static bool Warning(float time, int column, int row)
        {
            float t = At(time, column, row);
            return t < CoolFor && t > CoolFor - 0.6f;
        }
    }
}
