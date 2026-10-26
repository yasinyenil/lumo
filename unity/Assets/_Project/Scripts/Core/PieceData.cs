namespace Lumo.Core
{
    public enum PieceType
    {
        Source,
        Lamp,
        Wall,
        Mirror,
        Fog,
    }

    /// <summary>Immutable description of one piece as authored in the level file.</summary>
    public sealed class PieceData
    {
        public PieceType Type { get; }
        public int X { get; }
        public int Y { get; }

        /// <summary>Initial facing of a source.</summary>
        public Dir Dir { get; }

        /// <summary>Initial mirror state: 0 = "/", 1 = "\".</summary>
        public int State { get; }

        /// <summary>Color a lamp needs.</summary>
        public LightColor Color { get; }

        public bool Fixed { get; }

        public PieceData(PieceType type, int x, int y, Dir dir = Dir.N, int state = 0,
            LightColor color = LightColor.White, bool isFixed = true)
        {
            Type = type;
            X = x;
            Y = y;
            Dir = dir;
            State = state;
            Color = color;
            Fixed = isFixed;
        }

        /// <summary>How many states the player can cycle through. 1 means the piece cannot be touched.</summary>
        public int StateCount
        {
            get
            {
                if (Fixed) return 1;
                switch (Type)
                {
                    case PieceType.Mirror: return 2;
                    case PieceType.Source: return 4;
                    default: return 1;
                }
            }
        }

        public int InitialState => Type == PieceType.Source ? (int)Dir : Type == PieceType.Mirror ? State : 0;

        public static PieceData Source(int x, int y, Dir dir, bool isFixed = true) =>
            new PieceData(PieceType.Source, x, y, dir: dir, isFixed: isFixed);

        public static PieceData Lamp(int x, int y, LightColor color = LightColor.White) =>
            new PieceData(PieceType.Lamp, x, y, color: color);

        public static PieceData Wall(int x, int y) => new PieceData(PieceType.Wall, x, y);

        public static PieceData Fog(int x, int y) => new PieceData(PieceType.Fog, x, y);

        public static PieceData Mirror(int x, int y, int state, bool isFixed = false) =>
            new PieceData(PieceType.Mirror, x, y, state: state, isFixed: isFixed);
    }
}
