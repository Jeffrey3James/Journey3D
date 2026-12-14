using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Puzzles
{
    /// <summary>
    /// The final lock. Every puzzle in a sequence contributes digits; the assembled number combination is what opens it.
    /// </summary>
    public sealed class CombinationLock
    {
        public Combination Target { get; private set; }
        public int MaxAttempts { get; set; }          // 0 = unlimited
        public int Attempts { get; private set; }
        public bool IsUnlocked { get; private set; }

        public bool IsLockedOut { get { return !IsUnlocked && MaxAttempts > 0 && Attempts >= MaxAttempts; } }
        public int AttemptsLeft { get { return MaxAttempts == 0 ? -1 : Math.Max(0, MaxAttempts - Attempts); } }

        public event Action Unlocked;
        public event Action<int> WrongGuess;          // attempts used so far
        public event Action LockedOut;

        public CombinationLock(Combination target, int maxAttempts = 0)
        {
            if (target == null) throw new ArgumentNullException("target");
            Target = target;
            MaxAttempts = maxAttempts;
        }

        public bool TryUnlock(Combination guess)
        {
            if (IsUnlocked) return true;
            if (IsLockedOut) return false;

            Attempts++;
            if (guess != null && guess.Equals(Target))
            {
                IsUnlocked = true;
                if (Unlocked != null) Unlocked();
                return true;
            }

            if (WrongGuess != null) WrongGuess(Attempts);
            if (IsLockedOut && LockedOut != null) LockedOut();
            return false;
        }

        public bool TryUnlock(params int[] digits)
        {
            return TryUnlock(new Combination(digits, Target.Base));
        }

        /// <summary>How many positions of the guess are right (handy for dial UIs).</summary>
        public int CountCorrect(Combination guess)
        {
            if (guess == null) return 0;
            int n = Math.Min(guess.Length, Target.Length), correct = 0;
            for (int i = 0; i < n; i++) if (guess[i] == Target[i]) correct++;
            return correct;
        }

        public void Reset()
        {
            Attempts = 0;
            IsUnlocked = false;
        }
    }

    /// <summary>
    /// Chains puzzles of any type. Each puzzle owns a slot in the final combination (default: the order you add them),
    /// so the order you SOLVE them in doesn't matter. When the last one is solved the combination lock appears.
    /// </summary>
    public sealed class PuzzleSequence
    {
        private sealed class Entry
        {
            public IPuzzle Puzzle;
            public int Slot;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        public int CodeBase { get; private set; }
        public bool Linear { get; set; }              // true = puzzles must be played in the order added (see CanPlay)
        public int MaxLockAttempts { get; set; }      // 0 = unlimited
        public CombinationLock Lock { get; private set; }   // null until every puzzle is solved

        public event Action<IPuzzle, int> PuzzleSolved;     // (puzzle, slot)
        public event Action<CombinationLock> Completed;

        public PuzzleSequence(int codeBase = 10)
        {
            CodeBase = codeBase;
            Linear = true;
        }

        public int Count { get { return _entries.Count; } }

        public void Add(IPuzzle puzzle, int slot = -1)
        {
            if (puzzle == null) throw new ArgumentNullException("puzzle");
            if (puzzle.CodeBase != CodeBase)
                throw new ArgumentException("Puzzle '" + puzzle.Id + "' uses base " + puzzle.CodeBase + " but the sequence uses base " + CodeBase + ".");

            if (slot < 0)
            {
                slot = 0;
                foreach (Entry e in _entries) slot = Math.Max(slot, e.Slot + 1);
            }
            else
            {
                foreach (Entry e in _entries)
                    if (e.Slot == slot) throw new ArgumentException("Slot " + slot + " is already taken.");
            }

            _entries.Add(new Entry { Puzzle = puzzle, Slot = slot });
            puzzle.Solved += OnPuzzleSolved;
            TryComplete();
        }

        public bool AllSolved
        {
            get
            {
                if (_entries.Count == 0) return false;
                foreach (Entry e in _entries) if (!e.Puzzle.IsSolved) return false;
                return true;
            }
        }

        /// <summary>First unsolved puzzle in the order added, or null when everything is solved.</summary>
        public IPuzzle Current
        {
            get
            {
                foreach (Entry e in _entries) if (!e.Puzzle.IsSolved) return e.Puzzle;
                return null;
            }
        }

        public bool CanPlay(IPuzzle puzzle)
        {
            if (!Linear) return true;
            foreach (Entry e in _entries)
            {
                if (ReferenceEquals(e.Puzzle, puzzle)) return true;
                if (!e.Puzzle.IsSolved) return false;
            }
            return false;
        }

        public int TotalLength
        {
            get
            {
                int total = 0;
                foreach (Entry e in _entries) total += e.Puzzle.CodeLength;
                return total;
            }
        }

        /// <summary>One entry per digit in final order: the digit if its puzzle is solved, null if not yet.</summary>
        public int?[] RevealedDigits()
        {
            var result = new List<int?>();
            foreach (Entry e in Sorted())
            {
                if (e.Puzzle.IsSolved && e.Puzzle.Code != null)
                    for (int i = 0; i < e.Puzzle.Code.Length; i++) result.Add(e.Puzzle.Code[i]);
                else
                    for (int i = 0; i < e.Puzzle.CodeLength; i++) result.Add((int?)null);
            }
            return result.ToArray();
        }

        /// <summary>For UI: "4-?-1".</summary>
        public string Display()
        {
            var sb = new StringBuilder();
            int?[] digits = RevealedDigits();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0) sb.Append('-');
                sb.Append(digits[i].HasValue ? digits[i].Value.ToString() : "?");
            }
            return sb.ToString();
        }

        /// <summary>Resets every puzzle and removes the lock.</summary>
        public void ResetAll()
        {
            Lock = null;
            foreach (Entry e in _entries) e.Puzzle.Reset();
        }

        // ------------------------------------------------------------

        private void OnPuzzleSolved(IPuzzle puzzle)
        {
            foreach (Entry e in _entries)
            {
                if (!ReferenceEquals(e.Puzzle, puzzle)) continue;
                if (PuzzleSolved != null) PuzzleSolved(puzzle, e.Slot);
                break;
            }
            TryComplete();
        }

        private void TryComplete()
        {
            if (Lock != null || !AllSolved) return;

            var digits = new List<int>();
            foreach (Entry e in Sorted())
            {
                Combination c = e.Puzzle.Code;
                for (int i = 0; i < c.Length; i++) digits.Add(c[i]);
            }

            Lock = new CombinationLock(new Combination(digits, CodeBase), MaxLockAttempts);
            if (Completed != null) Completed(Lock);
        }

        private List<Entry> Sorted()
        {
            var sorted = new List<Entry>(_entries);
            sorted.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            return sorted;
        }
    }
}
