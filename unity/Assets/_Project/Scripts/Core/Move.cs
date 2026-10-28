using System;

namespace Lumo.Core
{
    public enum MoveKind
    {
        /// <summary>Tap a piece: a mirror flips, a source turns clockwise, a rotor stops or restarts, a prism turns.</summary>
        Rotate,
        /// <summary>Carry a color glass to an empty cell; Arg is the target cell (y * width + x).</summary>
        Place,
    }

    public readonly struct Move : IEquatable<Move>
    {
        public readonly int PieceIndex;
        public readonly MoveKind Kind;
        public readonly int Arg;

        public Move(int pieceIndex, MoveKind kind, int arg = 0)
        {
            PieceIndex = pieceIndex;
            Kind = kind;
            Arg = arg;
        }

        public static Move Rotate(int pieceIndex) => new Move(pieceIndex, MoveKind.Rotate);

        public static Move Place(int pieceIndex, int cell) => new Move(pieceIndex, MoveKind.Place, cell);

        public bool Equals(Move other) => PieceIndex == other.PieceIndex && Kind == other.Kind && Arg == other.Arg;

        public override bool Equals(object obj) => obj is Move m && Equals(m);

        public override int GetHashCode() => (((PieceIndex * 397) ^ (int)Kind) * 397) ^ Arg;

        public override string ToString() => Kind == MoveKind.Place ? $"Place({PieceIndex}->{Arg})" : $"{Kind}({PieceIndex})";
    }
}
