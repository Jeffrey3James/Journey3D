using System;
using System.Collections.Generic;

namespace Game.Puzzles
{
    // Three example puzzles, each showing a different way to end up at a number combination.
    // Delete this file when you have your own.

    // ===================================================================================
    // 1. SORT: state is an int[]. The code is DERIVED from the solved state (the sorted digits).
    // ===================================================================================
    public struct SwapMove
    {
        public int A, B;
        public SwapMove(int a, int b) { A = a; B = b; }
    }

    public sealed class SortPuzzle : Puzzle<int[], SwapMove>
    {
        private readonly int _size;
        private readonly int _maxValue;

        public SortPuzzle(string id, int seed, int size = 5, int maxValue = 9) : base(id, seed)
        {
            if (size < 2 || maxValue < size) throw new ArgumentException("Need size >= 2 and maxValue >= size.");
            _size = size;
            _maxValue = maxValue;
        }

        protected override int[] CreateInitialState(Random rng)
        {
            var pool = new List<int>();
            for (int v = 1; v <= _maxValue; v++) pool.Add(v);

            var values = new int[_size];
            for (int i = 0; i < _size; i++)
            {
                int k = rng.Next(pool.Count);
                values[i] = pool[k];
                pool.RemoveAt(k);
            }

            if (IsSortedAscending(values))   // never start already solved
            {
                int t = values[0]; values[0] = values[1]; values[1] = t;
            }
            return values;
        }

        protected override bool CanApply(int[] state, SwapMove m, out string reason)
        {
            reason = null;
            if (m.A < 0 || m.B < 0 || m.A >= state.Length || m.B >= state.Length) { reason = "Index out of range."; return false; }
            if (m.A == m.B) { reason = "Pick two different slots."; return false; }
            return true;
        }

        protected override int[] Apply(int[] state, SwapMove m)
        {
            var next = (int[])state.Clone();
            int t = next[m.A]; next[m.A] = next[m.B]; next[m.B] = t;
            return next;
        }

        protected override bool IsSolvedState(int[] state) { return IsSortedAscending(state); }

        protected override int[] ToNumbers(int[] state) { return (int[])state.Clone(); }

        protected override IEnumerable<SwapMove> EnumerateMoves(int[] state)
        {
            for (int i = 0; i < state.Length; i++)
                for (int j = i + 1; j < state.Length; j++)
                    yield return new SwapMove(i, j);
        }

        private static bool IsSortedAscending(int[] a)
        {
            for (int i = 1; i < a.Length; i++) if (a[i - 1] > a[i]) return false;
            return true;
        }
    }

    // ===================================================================================
    // 2. CODE BREAKER: state is a list of guesses. The numbers ARE the answer (a Mastermind-style secret).
    // ===================================================================================
    public sealed class CodeBreakerPuzzle : Puzzle<List<int[]>, int[]>
    {
        private readonly int _length;
        private readonly int _digitBase;
        private int[] _secret;

        /// <summary>Random secret from the seed.</summary>
        public CodeBreakerPuzzle(string id, int seed, int length = 4, int numberBase = 10) : base(id, seed)
        {
            _length = length;
            _digitBase = numberBase;
            CodeLength = length;
            CodeBase = numberBase;
        }

        /// <summary>Designer-chosen secret.</summary>
        public CodeBreakerPuzzle(string id, int[] secret, int numberBase = 10) : base(id, 0)
        {
            _length = secret.Length;
            _digitBase = numberBase;
            _secret = (int[])secret.Clone();
            CodeLength = _length;
            CodeBase = numberBase;
        }

        protected override List<int[]> CreateInitialState(Random rng)
        {
            if (_secret == null)
            {
                var secret = new int[_length];
                for (int i = 0; i < _length; i++) secret[i] = rng.Next(_digitBase);
                _secret = secret;
            }
            return new List<int[]>();
        }

        protected override bool CanApply(List<int[]> state, int[] guess, out string reason)
        {
            reason = null;
            if (guess == null || guess.Length != _length) { reason = "Guess must have " + _length + " digits."; return false; }
            foreach (int d in guess)
                if (d < 0 || d >= _digitBase) { reason = "Digits must be 0 to " + (_digitBase - 1) + "."; return false; }
            return true;
        }

        protected override List<int[]> Apply(List<int[]> state, int[] guess)
        {
            var next = new List<int[]>(state);
            next.Add((int[])guess.Clone());
            return next;
        }

        protected override bool IsSolvedState(List<int[]> state)
        {
            if (state.Count == 0) return false;
            int[] last = state[state.Count - 1];
            for (int i = 0; i < _length; i++) if (last[i] != _secret[i]) return false;
            return true;
        }

        protected override int[] ToNumbers(List<int[]> state) { return Numbers.Flatten(state); }

        protected override int[] DeriveNumbers(PuzzleRecord<List<int[]>, int[]> record) { return (int[])_secret.Clone(); }

        /// <summary>Mastermind feedback: exact = right digit right place, misplaced = right digit wrong place.</summary>
        public void Feedback(int[] guess, out int exact, out int misplaced)
        {
            exact = 0; misplaced = 0;
            var secretCounts = new int[_digitBase];
            var guessCounts = new int[_digitBase];
            for (int i = 0; i < _length; i++)
            {
                if (guess[i] == _secret[i]) exact++;
                else { secretCounts[_secret[i]]++; guessCounts[guess[i]]++; }
            }
            for (int d = 0; d < _digitBase; d++) misplaced += Math.Min(secretCounts[d], guessCounts[d]);
        }
    }

    // ===================================================================================
    // 3. SLIDING TILES: state is a flat int[] board. The solved board is always the same, so give it a
    //    FIXED reward code (puzzle.FixedCode = new Combination(new[] { 7 })).
    // ===================================================================================
    public enum Slide { Up, Down, Left, Right }   // the direction the blank moves

    public sealed class SlidingPuzzle : Puzzle<int[], Slide>
    {
        private readonly int _w, _h, _shuffleMoves;

        public SlidingPuzzle(string id, int seed, int width = 3, int height = 3, int shuffleMoves = 40) : base(id, seed)
        {
            _w = width; _h = height; _shuffleMoves = shuffleMoves;
        }

        protected override int[] CreateInitialState(Random rng)
        {
            int n = _w * _h;
            var board = new int[n];
            for (int i = 0; i < n - 1; i++) board[i] = i + 1;   // 0 is the blank, last cell

            // random walk from the solved board, so it is always solvable
            var all = new[] { Slide.Up, Slide.Down, Slide.Left, Slide.Right };
            int steps = 0;
            while (steps < _shuffleMoves || IsSolvedState(board))
            {
                Slide m = all[rng.Next(4)];
                string reason;
                if (!CanApply(board, m, out reason)) continue;
                board = Apply(board, m);
                steps++;
            }
            return board;
        }

        protected override bool CanApply(int[] state, Slide m, out string reason)
        {
            int blank = Array.IndexOf(state, 0);
            int r = blank / _w, c = blank % _w;
            bool ok = (m == Slide.Up && r > 0) || (m == Slide.Down && r < _h - 1)
                   || (m == Slide.Left && c > 0) || (m == Slide.Right && c < _w - 1);
            reason = ok ? null : "Can't slide that way.";
            return ok;
        }

        protected override int[] Apply(int[] state, Slide m)
        {
            int blank = Array.IndexOf(state, 0);
            int target = blank;
            switch (m)
            {
                case Slide.Up: target = blank - _w; break;
                case Slide.Down: target = blank + _w; break;
                case Slide.Left: target = blank - 1; break;
                case Slide.Right: target = blank + 1; break;
            }
            var next = (int[])state.Clone();
            next[blank] = next[target];
            next[target] = 0;
            return next;
        }

        protected override bool IsSolvedState(int[] state)
        {
            for (int i = 0; i < state.Length - 1; i++) if (state[i] != i + 1) return false;
            return state[state.Length - 1] == 0;
        }

        protected override int[] ToNumbers(int[] state) { return (int[])state.Clone(); }

        protected override IEnumerable<Slide> EnumerateMoves(int[] state)
        {
            yield return Slide.Up;
            yield return Slide.Down;
            yield return Slide.Left;
            yield return Slide.Right;
        }
    }
}
