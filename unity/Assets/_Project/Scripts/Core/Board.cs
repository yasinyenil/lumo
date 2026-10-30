using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>Mutable play state of one level: piece states, move history and the current beam.</summary>
    public sealed class Board
    {
        readonly int[] _cellToPiece;
        readonly int[] _initial;
        readonly int[] _states;
        readonly Stack<int[]> _history = new Stack<int[]>();
        BeamResult _beam;

        public LevelData Level { get; }
        public int Width => Level.Width;
        public int Height => Level.Height;
        public int MoveCount => _history.Count;

        public Board(LevelData level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            _cellToPiece = BuildCellIndex(level);
            _initial = InitialStates(level);
            _states = (int[])_initial.Clone();
        }

        /// <summary>The piece on a cell, including a glass carried there; -1 when empty or outside.</summary>
        public int PieceAt(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return -1;
            int c = y * Width + x;
            for (int i = 0; i < _states.Length; i++)
                if (Level.Pieces[i].IsMobile && _states[i] == c) return i;
            return _cellToPiece[c];
        }

        /// <summary>Where a piece is now: a glass may have been carried away from its authored cell.</summary>
        public (int x, int y) PositionOf(int pieceIndex)
        {
            var p = Level.Pieces[pieceIndex];
            if (!p.IsMobile) return (p.X, p.Y);
            return (_states[pieceIndex] % Width, _states[pieceIndex] / Width);
        }

        public int GetState(int pieceIndex) => _states[pieceIndex];

        public bool IsMovable(int pieceIndex) =>
            pieceIndex >= 0 && pieceIndex < Level.Pieces.Count &&
            (Level.Pieces[pieceIndex].CanTouch || Level.Pieces[pieceIndex].CanCarry || Level.Pieces[pieceIndex].CanSlide ||
             Level.Pieces[pieceIndex].CanDim);

        public bool IsLegal(Move move) => Rules.IsLegal(Level, _cellToPiece, _states, move);

        public int[] CopyStates() => (int[])_states.Clone();

        /// <summary>The piece states a move would lead to, without making it (the hint's ghost); null when illegal.</summary>
        public int[] StatesAfter(Move move)
        {
            var after = (int[])_states.Clone();
            return Rules.Apply(Level, _cellToPiece, after, move) ? after : null;
        }

        /// <summary>Where a piece would stand in <paramref name="states"/> (StatesAfter); fixed pieces never move.</summary>
        public (int x, int y) PositionIn(int[] states, int pieceIndex)
        {
            var p = Level.Pieces[pieceIndex];
            if (!p.IsMobile) return (p.X, p.Y);
            return (states[pieceIndex] % Width, states[pieceIndex] / Width);
        }

        public bool TryApply(Move move)
        {
            var before = (int[])_states.Clone();
            if (!Rules.Apply(Level, _cellToPiece, _states, move)) return false;
            _history.Push(before);
            _beam = null;
            return true;
        }

        public bool Undo()
        {
            if (_history.Count == 0) return false;

            Array.Copy(_history.Pop(), _states, _states.Length);
            _beam = null;
            return true;
        }

        public void Reset()
        {
            Array.Copy(_initial, _states, _states.Length);
            _history.Clear();
            _beam = null;
        }

        public BeamResult Simulate() => _beam ??= BeamTracer.Trace(Level, _cellToPiece, _states);

        public bool IsSolved => Simulate().IsSolved;

        internal static int[] BuildCellIndex(LevelData level)
        {
            if (level.Width <= 0 || level.Height <= 0)
                throw new LevelFormatException($"Level {level.Id}: size must be positive, got {level.Width}x{level.Height}");

            var cells = new int[level.Width * level.Height];
            for (int c = 0; c < cells.Length; c++) cells[c] = -1;

            for (int i = 0; i < level.Pieces.Count; i++)
            {
                var p = level.Pieces[i];
                if (p.X < 0 || p.Y < 0 || p.X >= level.Width || p.Y >= level.Height)
                    throw new LevelFormatException($"Level {level.Id}: piece {i} ({p.Type}) at ({p.X},{p.Y}) is outside the grid");

                if (p.IsMobile) continue;

                int c = p.Y * level.Width + p.X;
                if (cells[c] >= 0)
                    throw new LevelFormatException($"Level {level.Id}: pieces {cells[c]} and {i} share cell ({p.X},{p.Y})");
                cells[c] = i;
            }

            // Glass, ice and portals move, so their cells are part of the state rather than of this index.
            // A glass or portal may start on a slot, the one place two pieces share a cell.
            for (int i = 0; i < level.Pieces.Count; i++)
            {
                var p = level.Pieces[i];
                if (!p.IsMobile) continue;
                for (int j = 0; j < level.Pieces.Count; j++)
                    if (j != i && level.Pieces[j].X == p.X && level.Pieces[j].Y == p.Y &&
                        !(p.Type != PieceType.Ice && level.Pieces[j].Type == PieceType.Slot))
                        throw new LevelFormatException($"Level {level.Id}: pieces {Math.Min(i, j)} and {Math.Max(i, j)} share cell ({p.X},{p.Y})");
            }

            for (int i = 0; i < level.Pieces.Count; i++)
            {
                var p = level.Pieces[i];
                if (p.Type != PieceType.Portal) continue;
                if (string.IsNullOrEmpty(p.Pair))
                    throw new LevelFormatException($"Level {level.Id}: portal {i} has no pair");
                int same = 0;
                foreach (var q in level.Pieces)
                    if (q.Type == PieceType.Portal && q.Pair == p.Pair) same++;
                if (same != 2)
                    throw new LevelFormatException($"Level {level.Id}: portal pair '{p.Pair}' has {same} portals, needs 2");
            }

            // Gates are numbered 1..n with no gaps or repeats, so the sequence is always clear to the player.
            int gates = 0;
            foreach (var p in level.Pieces)
                if (p.Type == PieceType.Gate) gates++;
            for (int order = 1; order <= gates; order++)
            {
                int same = 0;
                foreach (var p in level.Pieces)
                    if (p.Type == PieceType.Gate && p.Order == order) same++;
                if (same != 1)
                    throw new LevelFormatException($"Level {level.Id}: gates must be numbered 1..{gates} once each; {order} appears {same} times");
            }

            return cells;
        }

        internal static int[] InitialStates(LevelData level)
        {
            var states = new int[level.Pieces.Count];
            for (int i = 0; i < states.Length; i++) states[i] = level.InitialStateOf(i);
            Rules.Latch(level, BuildCellIndex(level), states);
            return states;
        }
    }
}
