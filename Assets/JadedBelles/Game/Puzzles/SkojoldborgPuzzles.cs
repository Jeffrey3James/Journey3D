namespace Game.Puzzles
{
    /// <summary>
    /// Counters that each wrap at Mod. Pressing one turns the counters linked to it. Solved when all match Target.
    /// Used by the rolling stacks, the reading lamps, the grain chutes and the wind vanes.
    /// </summary>
    public sealed class LinkedCounters
    {
        public readonly int[] Values;
        readonly int[] target;
        readonly int[][] links;
        readonly int mod;

        public LinkedCounters(int mod, int[] start, int[] target, int[][] links)
        {
            this.mod = mod; Values = (int[])start.Clone(); this.target = target; this.links = links;
        }

        public void Press(int i) { foreach (int k in links[i]) Values[k] = (Values[k] + 1) % mod; }

        public bool Solved
        {
            get
            {
                for (int i = 0; i < Values.Length; i++) if (Values[i] != target[i]) return false;
                return true;
            }
        }
    }

    /// <summary>Press in the right order. A wrong press starts over. Bells and cell levers.</summary>
    public sealed class OrderedPresses
    {
        readonly int[] order;
        public int Done { get; private set; }
        public OrderedPresses(params int[] order) { this.order = order; }
        public bool Solved { get { return Done == order.Length; } }

        public bool Press(int i)
        {
            if (Solved) return true;
            if (order[Done] == i) { Done++; return true; }
            Done = 0;
            return false;
        }
    }

    /// <summary>Switch weights on and off until they add up to exactly Target. The grain lift.</summary>
    public sealed class Counterweight
    {
        readonly int[] weights;
        public readonly bool[] On;
        public readonly int Target;
        public Counterweight(int target, params int[] weights) { Target = target; this.weights = weights; On = new bool[weights.Length]; }

        public void Toggle(int i) { On[i] = !On[i]; }

        public int Total
        {
            get
            {
                int t = 0;
                for (int i = 0; i < weights.Length; i++) if (On[i]) t += weights[i];
                return t;
            }
        }

        public bool Solved { get { return Total == Target; } }
    }

    /// <summary>Everything must be done within Seconds of the first one, or it all resets. Beacon ropes (and captive plates with no limit).</summary>
    public sealed class AllAtOnce
    {
        public readonly bool[] Done;
        readonly float seconds;
        float left;
        public AllAtOnce(int count, float seconds) { Done = new bool[count]; this.seconds = seconds; }

        public void Press(int i)
        {
            if (Count == 0) left = seconds;
            Done[i] = true;
        }

        /// <summary>True on the tick the timer runs out and resets.</summary>
        public bool Tick(float dt)
        {
            if (seconds <= 0f || Solved || Count == 0) return false;
            left -= dt;
            if (left > 0f) return false;
            for (int i = 0; i < Done.Length; i++) Done[i] = false;
            return true;
        }

        int Count { get { int n = 0; foreach (var d in Done) if (d) n++; return n; } }
        public bool Solved { get { return Count == Done.Length; } }
    }

    /// <summary>Carry one book at a time to the shelf with its mark.</summary>
    public sealed class BookReturn
    {
        public readonly bool[] Shelved;
        public int Carried { get; private set; }
        public BookReturn(int books) { Shelved = new bool[books]; Carried = -1; }

        public bool PickUp(int book)
        {
            if (Carried >= 0 || Shelved[book]) return false;
            Carried = book;
            return true;
        }

        public bool Place(int shelf)
        {
            if (Carried < 0 || shelf != Carried) return false;
            Shelved[shelf] = true;
            Carried = -1;
            return true;
        }

        public bool Solved { get { foreach (var s in Shelved) if (!s) return false; return true; } }
    }
}
