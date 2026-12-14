# Game.Puzzles

A generic puzzle engine in pure C#. No dependencies on the other assemblies (add `Game.Core` later if you want).

## The one idea
**Everything reverts to ints.** Any data structure (array, grid, list, dictionary, graph, your own class) can be a puzzle
state, because each puzzle must be able to turn its state into `int[]`. Those ints fold into a `Combination`
(fixed-length digits, default base 10). Every puzzle ends in a combination, and a `PuzzleSequence` assembles them
into the final lock.

```
state (any structure) --ToNumbers--> int[] --fold--> Combination --> slot in the final combination --> CombinationLock
```

## Files
| File | What it does |
|---|---|
| Combination.cs | The number combination: digits, base, `FromNumbers` (deterministic fold), `Parse`, `ToInt`, equality |
| Numbers.cs | Helpers to turn structures into ints: `int[,]`, `bool[,]`, lists, enums, dictionaries, jagged arrays |
| Puzzle.cs | `IPuzzle` (non-generic face) and `Puzzle<TState, TMove>` (the base class): moves, undo/redo, hints, move limit, timer, events |
| StateSpaceSolver.cs | Generic BFS solver. Powers hints and lets you verify a generated puzzle is solvable |
| PuzzleSequence.cs | `PuzzleSequence` (chains any puzzles, slots, linear gating) and `CombinationLock` (the finale) |
| ExamplePuzzles.cs | Sort (int[]), CodeBreaker (list of guesses), SlidingPuzzle (grid). Delete when you have your own |

## Making a puzzle (4 methods)
```csharp
public class MyPuzzle : Puzzle<MyState, MyMove>      // MyState = ANY data structure
{
    public MyPuzzle(string id, int seed) : base(id, seed) { }

    protected override MyState CreateInitialState(Random rng) { ... }      // use rng so it's reproducible
    protected override MyState Apply(MyState s, MyMove m)     { ... }      // return a NEW state, never mutate s
    protected override bool IsSolvedState(MyState s)          { ... }
    protected override int[] ToNumbers(MyState s)             { ... }      // revert to ints (see Numbers.*)
}
```
Optional overrides: `CanApply` (validation + reason), `DeriveNumbers` (which numbers become the code; default is the
final state), `EnumerateMoves` (turns on hints), `StateKey`, `OnStarted`. For a mini game, subclass further
(e.g. `class TimedSortPuzzle : SortPuzzle`) or add your own events on top.

## Three ways a puzzle produces its code
1. **Derived from the solved state** (`SortPuzzle`): default. Set `CodeLength` to fold the numbers into that many digits.
2. **The numbers are the answer** (`CodeBreakerPuzzle`): override `DeriveNumbers` to return the secret.
3. **Designer-assigned reward** (`SlidingPuzzle`): set `puzzle.FixedCode = new Combination(new[] { 7 })`.
   Use this when the solved state is always the same, since a derived code would be constant too.

## Chaining to the final combination
```csharp
var seq = new PuzzleSequence();                      // base 10
seq.Add(new SortPuzzle("sort", seed: 12));           // slot 0
seq.Add(new CodeBreakerPuzzle("lock", secret: new[] { 4, 1 }));   // slot 1 (2 digits)
var slide = new SlidingPuzzle("slide", seed: 5) { FixedCode = new Combination(new[] { 7 }) };
seq.Add(slide, slot: 5);                             // explicit slot: sits last, solve order doesn't matter

seq.PuzzleSolved += (p, slot) => ShowDigits(seq.Display());   // "3-?-?-?"
seq.Completed += lk => ShowDialUI(lk);               // every puzzle solved: the lock appears

// player enters the combination on the final screen:
if (seq.Lock.TryUnlock(3, 4, 1, 7)) { /* open the door */ }
```
Digit order in the final combination follows the slots, not the order puzzles were solved.
All puzzles in a sequence must share the same `CodeBase`.

## Playing one puzzle
```csharp
var sort = new SortPuzzle("sort", seed: 12) { CodeLength = 3, MoveLimit = 12 };
sort.StateChanged += p => Redraw(sort.State);        // draw from sort.State / sort.CurrentNumbers
sort.Solved += p => Debug(sort.Code.ToString());      // e.g. "2-5-7"
var r = sort.Move(new SwapMove(0, 3));               // r.Accepted / r.Reason / r.CompletedPuzzle
sort.Undo(); sort.Redo();
SwapMove hint; if (sort.TryHint(out hint)) { /* highlight it */ }
// every frame: sort.Tick(dt);
```

## Notes
- `Apply` must not mutate the incoming state. Undo, redo and hints all depend on it.
- Same seed gives the same puzzle, so `Reset()` and saves are reproducible. Pass `Environment.TickCount` for random.
- Hints use BFS and give up after `HintSearchLimit` states (default 100000). Big puzzles may just return no hint.
- `Combination.FromNumbers` is a deterministic fold (never `GetHashCode`), safe to compare across runs and platforms.
- Status flow: NotStarted, InProgress, Solved, or Failed (only if `MoveLimit` is set). `Undo` recovers a Failed puzzle.
- Not compiled yet, so expect a typo or two on first import.
