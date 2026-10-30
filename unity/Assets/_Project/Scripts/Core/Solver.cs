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

    /// <summary>Breadth-first search over the states of the pieces that can change.</summary>
    public static class Solver
    {
        public const int DefaultMaxStates = 200_000;

        readonly struct Node
        {
            public readonly long Parent;
            public readonly Move Move;
            public readonly int Depth;

            public Node(long parent, Move move, int depth)
            {
                Parent = parent;
                Move = move;
                Depth = depth;
            }
        }

        /// <summary>
        /// The searchable state of a level: which pieces' states form the key, every move the player could make, and
        /// the encoding of a state as one number. Shared by Solve and SparkReach.
        /// </summary>
        sealed class StateSpace
        {
            public readonly LevelData Level;
            public readonly int[] Cells;
            public readonly int[] Work;
            public readonly List<Move> Moves = new List<Move>();
            readonly List<int> _stateful = new List<int>();
            readonly long[] _radix;
            readonly long[] _weight;

            public StateSpace(LevelData level, int[] startStates)
            {
                Level = level;
                Cells = Board.BuildCellIndex(level);
                Work = startStates != null ? (int[])startStates.Clone() : Board.InitialStates(level);

                // Pieces whose state is part of the search key (rotors turn even when the player cannot tap them),
                // and every move the player could make: taps, and carrying each glass to each cell.
                if (level.HasClock) Moves.Add(Move.Wait());
                for (int i = 0; i < level.Pieces.Count; i++)
                {
                    if (level.StateCountOf(i) > 1) _stateful.Add(i);
                    if (level.Pieces[i].CanTouch) Moves.Add(Move.Rotate(i));
                    if (level.Pieces[i].CanDim) Moves.Add(Move.Dim(i));
                    if (level.Pieces[i].CanCarry)
                        for (int c = 0; c < Cells.Length; c++)
                            if (Rules.IsLegal(level, Cells, BlankStates(level), Move.Place(i, c))) Moves.Add(Move.Place(i, c));
                    if (level.Pieces[i].CanSlide)
                        for (int d = 0; d < 4; d++) Moves.Add(Move.Slide(i, (Dir)d));
                }

                _radix = new long[_stateful.Count];
                _weight = new long[_stateful.Count];
                long w = 1;
                for (int j = 0; j < _stateful.Count; j++)
                {
                    _radix[j] = level.StateCountOf(_stateful[j]);
                    _weight[j] = w;
                    if (w > long.MaxValue / _radix[j])
                        throw new NotSupportedException($"Level {level.Id}: too many movable pieces for the solver");
                    w *= _radix[j];
                }
            }

            public long Encode()
            {
                long key = 0;
                for (int j = 0; j < _stateful.Count; j++) key += Work[_stateful[j]] * _weight[j];
                return key;
            }

            public void Decode(long key)
            {
                for (int j = 0; j < _stateful.Count; j++) Work[_stateful[j]] = (int)(key / _weight[j] % _radix[j]);
            }
        }

        public static SolveResult Solve(LevelData level, int[] startStates = null, int maxStates = DefaultMaxStates)
        {
            var space = new StateSpace(level, startStates);
            var work = space.Work;

            long start = space.Encode();
            var nodes = new Dictionary<long, Node> { [start] = new Node(-1, default, 0) };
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

                space.Decode(key);
                if (BeamTracer.Trace(level, space.Cells, work).IsSolved)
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

                foreach (var move in space.Moves)
                {
                    space.Decode(key);
                    if (!Rules.Apply(level, space.Cells, work, move)) continue;
                    long next = space.Encode();
                    if (nodes.ContainsKey(next)) continue;
                    if (nodes.Count >= maxStates)
                    {
                        hitLimit = true;
                        continue;
                    }
                    nodes[next] = new Node(key, move, node.Depth + 1);
                    queue.Enqueue(next);
                }
            }

            if (found < 0)
                return new SolveResult(false, -1, Array.Empty<Move>(), 0, nodes.Count, hitLimit);

            var path = new List<Move>(foundDepth);
            for (long k = found; nodes[k].Parent >= 0; k = nodes[k].Parent)
                path.Add(nodes[k].Move);
            path.Reverse();

            return new SolveResult(true, foundDepth, path, optimal, nodes.Count, hitLimit);
        }

        /// <summary>
        /// The optional spark (docs/04 "Kıvılcım"): for every cell, the fewest moves after which some beam crosses it,
        /// or -1 (0 means lit at the start). A level ends at its first solved state, so solved states are not searched
        /// past. Searches up to <paramref name="maxDepth"/> moves.
        /// </summary>
        public static int[] SparkReach(LevelData level, int maxDepth, int maxStates = DefaultMaxStates)
        {
            var space = new StateSpace(level, null);
            var work = space.Work;
            var reach = new int[level.Width * level.Height];
            for (int i = 0; i < reach.Length; i++) reach[i] = -1;

            long start = space.Encode();
            var depth = new Dictionary<long, int> { [start] = 0 };
            var queue = new Queue<long>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                long key = queue.Dequeue();
                int d = depth[key];
                space.Decode(key);
                var beam = BeamTracer.Trace(level, space.Cells, work);
                for (int c = 0; c < reach.Length; c++)
                    if (reach[c] < 0 && beam.Crosses(c % level.Width, c / level.Width)) reach[c] = d;
                if (beam.IsSolved || d >= maxDepth) continue;
                foreach (var move in space.Moves)
                {
                    space.Decode(key);
                    if (!Rules.Apply(level, space.Cells, work, move)) continue;
                    long next = space.Encode();
                    if (depth.ContainsKey(next) || depth.Count >= maxStates) continue;
                    depth[next] = d + 1;
                    queue.Enqueue(next);
                }
            }
            return reach;
        }

        // Candidate drop cells for glass i, ignoring where the other glasses are (Rules.Apply checks that per state).
        static int[] BlankStates(LevelData level)
        {
            var s = new int[level.Pieces.Count];
            for (int i = 0; i < s.Length; i++) s[i] = -1;
            return s;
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
