using System;

namespace Game.Puzzles
{
    /// <summary>
    /// Light the braziers in the right order. A wrong one puts them all out.
    /// State = how many are lit so far; the move = which brazier was touched.
    /// </summary>
    public sealed class BrazierOrderPuzzle : Puzzle<int, int>
    {
        readonly int[] order;

        public BrazierOrderPuzzle(string id, params int[] order) : base(id)
        {
            if (order == null || order.Length == 0) throw new ArgumentException("An order is needed.", "order");
            this.order = (int[])order.Clone();
        }

        public bool IsLit(int brazier)
        {
            for (int i = 0; i < State; i++) if (order[i] == brazier) return true;
            return false;
        }

        protected override int CreateInitialState(Random rng) { return 0; }

        protected override bool CanApply(int state, int move, out string reason)
        {
            for (int i = 0; i < state; i++)
                if (order[i] == move) { reason = "Already lit."; return false; }
            reason = null;
            return true;
        }

        protected override int Apply(int state, int move) { return order[state] == move ? state + 1 : 0; }
        protected override bool IsSolvedState(int state) { return state == order.Length; }
        protected override int[] ToNumbers(int state) { return new[] { state }; }
    }

    /// <summary>
    /// A ring of stones. Touching one flips it and its two neighbours; all of them must glow.
    /// Every start is solvable when the number of stones is not a multiple of 3.
    /// </summary>
    public sealed class StoneRingPuzzle : Puzzle<int, int>
    {
        readonly int count, start;

        /// <summary>startMask: bit i set = stone i starts glowing.</summary>
        public StoneRingPuzzle(string id, int count, int startMask) : base(id)
        {
            if (count < 4 || count % 3 == 0) throw new ArgumentException("Use 4, 5, 7, 8... stones.", "count");
            this.count = count;
            start = startMask;
        }

        public bool IsLit(int stone) { return (State & (1 << stone)) != 0; }

        protected override int CreateInitialState(Random rng) { return start; }

        protected override bool CanApply(int state, int move, out string reason)
        {
            reason = move < 0 || move >= count ? "No such stone." : null;
            return reason == null;
        }

        protected override int Apply(int state, int move)
        {
            return state ^ (1 << move) ^ (1 << ((move + 1) % count)) ^ (1 << ((move + count - 1) % count));
        }

        protected override bool IsSolvedState(int state) { return state == (1 << count) - 1; }
        protected override int[] ToNumbers(int state) { return new[] { state }; }
    }
}
