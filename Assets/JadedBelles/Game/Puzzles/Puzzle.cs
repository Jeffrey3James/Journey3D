using System;
using System.Collections.Generic;

namespace Game.Puzzles
{
    public enum PuzzleStatus { NotStarted, InProgress, Solved, Failed }

    public struct MoveResult
    {
        public bool Accepted;
        public string Reason;            // why a move was rejected
        public bool CompletedPuzzle;     // this move solved it

        public static MoveResult Reject(string reason)
        {
            return new MoveResult { Accepted = false, Reason = reason };
        }
    }

    /// <summary>Everything that happened in a solved (or in-progress) puzzle. Feed it to DeriveNumbers.</summary>
    public sealed class PuzzleRecord<TState, TMove>
    {
        public int Seed;
        public TState Initial;
        public TState Final;
        public IList<TMove> Moves;
    }

    /// <summary>Non-generic face of a puzzle, so UIs and sequences can hold puzzles of any type together.</summary>
    public interface IPuzzle
    {
        string Id { get; }
        PuzzleStatus Status { get; }
        bool IsSolved { get; }
        int MoveCount { get; }
        float Elapsed { get; }

        /// <summary>The number combination this puzzle reverts to. Null until solved.</summary>
        Combination Code { get; }
        int CodeLength { get; }
        int CodeBase { get; }

        event Action<IPuzzle> Solved;
        event Action<IPuzzle> Failed;
        event Action<IPuzzle> StateChanged;   // redraw your UI from this

        void Start();
        void Reset();
        bool Undo();
        bool Redo();
        void Tick(float dt);
    }

    /// <summary>
    /// Base class for every puzzle. TState can be ANY data structure (array, grid, list, dictionary, graph, your own class);
    /// TMove is whatever the player does. Implement four methods and you have a puzzle:
    ///   CreateInitialState, Apply, IsSolvedState, ToNumbers.
    /// ToNumbers is the heart of the engine: it reverts the state to ints, which become the puzzle's number combination.
    /// Apply must return a NEW state and never mutate the one passed in (that is what makes undo/redo and hints work).
    /// </summary>
    public abstract class Puzzle<TState, TMove> : IPuzzle
    {
        private readonly List<TState> _states = new List<TState>();   // _states[0] = initial
        private readonly List<TMove> _moves = new List<TMove>();
        private int _cursor;                                          // number of moves currently applied
        private int _codeLength = 1;
        private int _codeBase = 10;

        public string Id { get; private set; }
        public int Seed { get; private set; }
        public PuzzleStatus Status { get; private set; }
        public Combination Code { get; private set; }
        public float Elapsed { get; private set; }

        /// <summary>If set, solving the puzzle awards this exact combination (designer-assigned reward) instead of a derived one.</summary>
        public Combination FixedCode { get; set; }

        public int CodeLength
        {
            get { return FixedCode != null ? FixedCode.Length : _codeLength; }
            set { _codeLength = Math.Max(1, value); }
        }

        public int CodeBase
        {
            get { return FixedCode != null ? FixedCode.Base : _codeBase; }
            set { _codeBase = Math.Max(2, value); }
        }

        public int MoveLimit { get; set; }                // 0 = unlimited; reaching it unsolved fails the puzzle
        public int HintSearchLimit { get; set; }          // max states the hint solver may explore

        public event Action<IPuzzle> Solved;
        public event Action<IPuzzle> Failed;
        public event Action<IPuzzle> StateChanged;
        public event Action<TMove, TState> MoveApplied;

        protected Puzzle(string id, int seed = 0)
        {
            Id = id;
            Seed = seed;
            HintSearchLimit = 100000;
        }

        // ------------------------------------------------------------ you implement these

        /// <summary>Build the starting state. Use rng (seeded) for any randomness so the puzzle is reproducible.</summary>
        protected abstract TState CreateInitialState(Random rng);

        /// <summary>Return the state after the move. Do not mutate 'state'.</summary>
        protected abstract TState Apply(TState state, TMove move);

        protected abstract bool IsSolvedState(TState state);

        /// <summary>Revert this state to ints. Must be deterministic.</summary>
        protected abstract int[] ToNumbers(TState state);

        // ------------------------------------------------------------ optional overrides

        protected virtual bool CanApply(TState state, TMove move, out string reason)
        {
            reason = null;
            return true;
        }

        /// <summary>Which numbers become the code. Default: the final state. Override to use the initial state, the move history, a secret, etc.</summary>
        protected virtual int[] DeriveNumbers(PuzzleRecord<TState, TMove> record)
        {
            return ToNumbers(record.Final);
        }

        /// <summary>Return every move you could make from this state to enable hints. Null (default) = no hints.</summary>
        protected virtual IEnumerable<TMove> EnumerateMoves(TState state) { return null; }

        protected virtual string StateKey(TState state) { return Numbers.Key(ToNumbers(state)); }

        protected virtual void OnStarted(TState initial) { }

        // ------------------------------------------------------------ public API

        public TState State { get { EnsureStarted(); return _states[_cursor]; } }
        public int[] CurrentNumbers { get { return ToNumbers(State); } }
        public int MoveCount { get { return _cursor; } }
        public bool IsSolved { get { return Status == PuzzleStatus.Solved; } }

        public PuzzleRecord<TState, TMove> Record
        {
            get { EnsureStarted(); return BuildRecord(); }
        }

        public void Start()
        {
            if (Status == PuzzleStatus.NotStarted) Begin();
        }

        /// <summary>Back to the starting state (regenerated from the same seed).</summary>
        public void Reset()
        {
            Begin();
        }

        public MoveResult Move(TMove move)
        {
            EnsureStarted();
            if (Status == PuzzleStatus.Solved) return MoveResult.Reject("Already solved.");
            if (Status == PuzzleStatus.Failed) return MoveResult.Reject("Out of moves. Undo or reset.");

            TState current = _states[_cursor];
            string reason;
            if (!CanApply(current, move, out reason)) return MoveResult.Reject(reason ?? "Illegal move.");

            TState next = Apply(current, move);

            // a new move discards any redo history
            if (_cursor < _moves.Count)
            {
                _moves.RemoveRange(_cursor, _moves.Count - _cursor);
                _states.RemoveRange(_cursor + 1, _states.Count - _cursor - 1);
            }
            _moves.Add(move);
            _states.Add(next);
            _cursor++;

            if (MoveApplied != null) MoveApplied(move, next);
            bool solved = Evaluate(next);
            RaiseStateChanged();
            return new MoveResult { Accepted = true, CompletedPuzzle = solved };
        }

        public bool Undo()
        {
            EnsureStarted();
            if ((Status != PuzzleStatus.InProgress && Status != PuzzleStatus.Failed) || _cursor == 0) return false;
            _cursor--;
            Status = PuzzleStatus.InProgress;
            RaiseStateChanged();
            return true;
        }

        public bool Redo()
        {
            EnsureStarted();
            if (Status != PuzzleStatus.InProgress || _cursor >= _moves.Count) return false;
            _cursor++;
            Evaluate(_states[_cursor]);
            RaiseStateChanged();
            return true;
        }

        /// <summary>Asks the solver for the next best move. False if no hints are available (EnumerateMoves not overridden, or search limit hit).</summary>
        public bool TryHint(out TMove move)
        {
            move = default(TMove);
            EnsureStarted();
            if (Status != PuzzleStatus.InProgress) return false;
            if (EnumerateMoves(_states[_cursor]) == null) return false;

            List<TMove> path = StateSpaceSolver.Solve<TState, TMove>(
                _states[_cursor], LegalMoves, Apply, IsSolvedState, StateKey, HintSearchLimit);
            if (path == null || path.Count == 0) return false;
            move = path[0];
            return true;
        }

        public void Tick(float dt)
        {
            if (Status == PuzzleStatus.InProgress) Elapsed += dt;
        }

        // ------------------------------------------------------------ internals

        private void EnsureStarted()
        {
            if (Status == PuzzleStatus.NotStarted) Begin();
        }

        private void Begin()
        {
            _states.Clear();
            _moves.Clear();
            _cursor = 0;
            Elapsed = 0f;
            Code = null;

            TState initial = CreateInitialState(new Random(Seed));
            _states.Add(initial);
            Status = PuzzleStatus.InProgress;
            OnStarted(initial);
            RaiseStateChanged();
        }

        /// <summary>Checks the new current state for a win or a loss. Returns true if solved.</summary>
        private bool Evaluate(TState state)
        {
            if (IsSolvedState(state))
            {
                Status = PuzzleStatus.Solved;
                Code = FixedCode ?? Combination.FromNumbers(DeriveNumbers(BuildRecord()), CodeLength, CodeBase);
                if (Solved != null) Solved(this);
                return true;
            }

            if (MoveLimit > 0 && _cursor >= MoveLimit)
            {
                Status = PuzzleStatus.Failed;
                if (Failed != null) Failed(this);
            }
            return false;
        }

        private PuzzleRecord<TState, TMove> BuildRecord()
        {
            return new PuzzleRecord<TState, TMove>
            {
                Seed = Seed,
                Initial = _states[0],
                Final = _states[_cursor],
                Moves = _moves.GetRange(0, _cursor)
            };
        }

        private IEnumerable<TMove> LegalMoves(TState state)
        {
            IEnumerable<TMove> all = EnumerateMoves(state);
            if (all == null) yield break;
            foreach (TMove m in all)
            {
                string reason;
                if (CanApply(state, m, out reason)) yield return m;
            }
        }

        private void RaiseStateChanged()
        {
            if (StateChanged != null) StateChanged(this);
        }
    }
}
