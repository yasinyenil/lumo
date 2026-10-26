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
        readonly Stack<Move> _history = new Stack<Move>();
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

        public int PieceAt(int x, int y) =>
            x < 0 || y < 0 || x >= Width || y >= Height ? -1 : _cellToPiece[y * Width + x];

        public int GetState(int pieceIndex) => _states[pieceIndex];

        public bool IsMovable(int pieceIndex) => Level.Pieces[pieceIndex].StateCount > 1;

        public int[] CopyStates() => (int[])_states.Clone();

        public bool TryApply(Move move)
        {
            int i = move.PieceIndex;
            if (i < 0 || i >= _states.Length || !IsMovable(i)) return false;

            _states[i] = (_states[i] + 1) % Level.Pieces[i].StateCount;
            _history.Push(move);
            _beam = null;
            return true;
        }

        public bool Undo()
        {
            if (_history.Count == 0) return false;

            int i = _history.Pop().PieceIndex;
            int count = Level.Pieces[i].StateCount;
            _states[i] = (_states[i] + count - 1) % count;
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

                int c = p.Y * level.Width + p.X;
                if (cells[c] >= 0)
                    throw new LevelFormatException($"Level {level.Id}: pieces {cells[c]} and {i} share cell ({p.X},{p.Y})");
                cells[c] = i;
            }

            return cells;
        }

        internal static int[] InitialStates(LevelData level)
        {
            var states = new int[level.Pieces.Count];
            for (int i = 0; i < states.Length; i++) states[i] = level.Pieces[i].InitialState;
            return states;
        }
    }
}
