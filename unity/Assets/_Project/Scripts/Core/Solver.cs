using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    public sealed class SolveResult
    {
        public bool Solvable { get; }

        /// <summary>Minimum number of moves; -1 when unsolvable.</summary>
        public int Par { get; }

        /// <summary>One shortest solution.</summary>
        public IReadOnlyList<Move> Solution { get; }

        /// <summary>Distinct solved configurations reachable in exactly Par moves. Many means the level is loose.</summary>
        public int OptimalSolvedStates { get; }

        public int ExploredStates { get; }

        /// <summary>The search stopped at the state limit, so "unsolvable" is not proven.</summary>
        public bool HitStateLimit { get; }

        internal SolveResult(bool solvable, int par, IReadOnlyList<Move> solution, int optimalSolvedStates,
            int exploredStates, bool hitStateLimit)
        {
            Solvable = solvable;
            Par = par;
            Solution = solution;
            OptimalSolvedStates = optimalSolvedStates;
            ExploredStates = exploredStates;
            HitStateLimit = hitStateLimit;
        }
    }

    /// <summary>Breadth-first search over the states of the movable pieces.</summary>
    public static class Solver
    {
        public const int DefaultMaxStates = 200_000;

        readonly struct Node
        {
            public readonly long Parent;
            public readonly int Movable;
            public readonly int Depth;

            public Node(long parent, int movable, int depth)
            {
                Parent = parent;
                Movable = movable;
                Depth = depth;
            }
        }

        public static SolveResult Solve(LevelData level, int[] startStates = null, int maxStates = DefaultMaxStates)
        {
            var cells = Board.BuildCellIndex(level);
            var work = startStates != null ? (int[])startStates.Clone() : Board.InitialStates(level);

            var movable = new List<int>();
            for (int i = 0; i < level.Pieces.Count; i++)
                if (level.Pieces[i].StateCount > 1) movable.Add(i);

            var radix = new long[movable.Count];
            var weight = new long[movable.Count];
            long w = 1;
            for (int j = 0; j < movable.Count; j++)
            {
                radix[j] = level.Pieces[movable[j]].StateCount;
                weight[j] = w;
                if (w > long.MaxValue / radix[j])
                    throw new NotSupportedException($"Level {level.Id}: too many movable pieces for the solver");
                w *= radix[j];
            }

            long Encode()
            {
                long key = 0;
                for (int j = 0; j < movable.Count; j++) key += work[movable[j]] * weight[j];
                return key;
            }

            void Decode(long key)
            {
                for (int j = 0; j < movable.Count; j++) work[movable[j]] = (int)(key / weight[j] % radix[j]);
            }

            long start = Encode();
            var nodes = new Dictionary<long, Node> { [start] = new Node(-1, -1, 0) };
            var queue = new Queue<long>();
            queue.Enqueue(start);

            long found = -1;
            int foundDepth = -1, optimal = 0;
            bool hitLimit = false;

            while (queue.Count > 0)
            {
                long key = queue.Dequeue();
                var node = nodes[key];
                if (found >= 0 && node.Depth > foundDepth) break;

                Decode(key);
                if (BeamTracer.Trace(level, cells, work).IsSolved)
                {
                    if (found < 0)
                    {
                        found = key;
                        foundDepth = node.Depth;
                    }
                    optimal++;
                    continue;
                }

                if (found >= 0) continue;

                for (int j = 0; j < movable.Count; j++)
                {
                    long digit = key / weight[j] % radix[j];
                    long next = key + ((digit + 1) % radix[j] - digit) * weight[j];
                    if (nodes.ContainsKey(next)) continue;
                    if (nodes.Count >= maxStates)
                    {
                        hitLimit = true;
                        continue;
                    }
                    nodes[next] = new Node(key, j, node.Depth + 1);
                    queue.Enqueue(next);
                }
            }

            if (found < 0)
                return new SolveResult(false, -1, Array.Empty<Move>(), 0, nodes.Count, hitLimit);

            var path = new List<Move>(foundDepth);
            for (long k = found; nodes[k].Parent >= 0; k = nodes[k].Parent)
                path.Add(Move.Rotate(movable[nodes[k].Movable]));
            path.Reverse();

            return new SolveResult(true, foundDepth, path, optimal, nodes.Count, hitLimit);
        }

        /// <summary>The first move of a shortest solution from the board's current state, or null.</summary>
        public static Move? NextHint(Board board)
        {
            if (board.IsSolved) return null;
            var result = Solve(board.Level, board.CopyStates());
            return result.Solvable && result.Solution.Count > 0 ? result.Solution[0] : (Move?)null;
        }
    }
}
