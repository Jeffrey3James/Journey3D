using System;
using System.Collections.Generic;

namespace Game.Puzzles
{
    /// <summary>
    /// Generic breadth-first solver. Gives any puzzle hints and lets you verify a generated puzzle is solvable.
    /// Returns the shortest list of moves, an empty list if already solved, or null if not found within maxNodes.
    /// </summary>
    public static class StateSpaceSolver
    {
        private sealed class Node<TS, TM>
        {
            public TS State;
            public TM Move;
            public Node<TS, TM> Parent;
        }

        public static List<TMove> Solve<TState, TMove>(
            TState start,
            Func<TState, IEnumerable<TMove>> legalMoves,
            Func<TState, TMove, TState> apply,
            Func<TState, bool> isGoal,
            Func<TState, string> key,
            int maxNodes = 100000)
        {
            if (isGoal(start)) return new List<TMove>();

            var seen = new HashSet<string>();
            seen.Add(key(start));
            var queue = new Queue<Node<TState, TMove>>();
            queue.Enqueue(new Node<TState, TMove> { State = start });
            int visited = 0;

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();
                if (++visited > maxNodes) return null;

                foreach (TMove move in legalMoves(node.State))
                {
                    TState next = apply(node.State, move);
                    if (!seen.Add(key(next))) continue;

                    var child = new Node<TState, TMove> { State = next, Move = move, Parent = node };
                    if (isGoal(next)) return PathTo(child);
                    queue.Enqueue(child);
                }
            }
            return null;
        }

        private static List<TM> PathTo<TS, TM>(Node<TS, TM> node)
        {
            var path = new List<TM>();
            for (var n = node; n.Parent != null; n = n.Parent) path.Add(n.Move);
            path.Reverse();
            return path;
        }
    }
}
