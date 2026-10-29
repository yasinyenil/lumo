using System;

namespace Lumo.Core
{
    public enum MoveKind
    {
        /// <summary>Tap a piece: a mirror flips, a source turns clockwise, a rotor stops or restarts, a prism turns.</summary>
        Rotate,
        /// <summary>Carry a color glass to an empty cell; Arg is the target cell (y * width + x).</summary>
        Place,
        /// <summary>Push an ice block; Arg is the Dir. It slides until the next cell is the edge or taken.</summary>
        Slide,
        /// <summary>Press the clock button: nothing changes but time. Only in levels with a timed lamp.</summary>
        Wait,
        /// <summary>Dim a dimmable source one step: bright → soft → dim → bright.</summary>
        Dim,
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

        public static Move Wait() => new Move(-1, MoveKind.Wait);

        public static Move Dim(int pieceIndex) => new Move(pieceIndex, MoveKind.Dim);

        public static Move Slide(int pieceIndex, Dir dir) => new Move(pieceIndex, MoveKind.Slide, (int)dir);

        public bool Equals(Move other) => PieceIndex == other.PieceIndex && Kind == other.Kind && Arg == other.Arg;

        public override bool Equals(object obj) => obj is Move m && Equals(m);

        public override int GetHashCode() => (((PieceIndex * 397) ^ (int)Kind) * 397) ^ Arg;

        public override string ToString() =>
            Kind == MoveKind.Place ? $"Place({PieceIndex}->{Arg})" :
            Kind == MoveKind.Slide ? $"Slide({PieceIndex} {(Dir)Arg})" :
            Kind == MoveKind.Wait ? "Wait" : $"{Kind}({PieceIndex})";
    }
}
