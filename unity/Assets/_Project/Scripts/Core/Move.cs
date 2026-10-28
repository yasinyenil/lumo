using System;

namespace Lumo.Core
{
    public enum MoveKind
    {
        /// <summary>Tap a piece: a mirror flips, a source turns clockwise, a rotor stops or restarts.</summary>
        Rotate,
    }

    public readonly struct Move : IEquatable<Move>
    {
        public readonly int PieceIndex;
        public readonly MoveKind Kind;

        public Move(int pieceIndex, MoveKind kind)
        {
            PieceIndex = pieceIndex;
            Kind = kind;
        }

        public static Move Rotate(int pieceIndex) => new Move(pieceIndex, MoveKind.Rotate);

        public bool Equals(Move other) => PieceIndex == other.PieceIndex && Kind == other.Kind;

        public override bool Equals(object obj) => obj is Move m && Equals(m);

        public override int GetHashCode() => (PieceIndex * 397) ^ (int)Kind;

        public override string ToString() => $"{Kind}({PieceIndex})";
    }
}
