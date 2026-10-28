namespace Lumo.Core
{
    public enum PieceType
    {
        Source,
        Lamp,
        Wall,
        Mirror,
        Fog,
        Rotor,
        Prism,
        Glass,
        /// <summary>A pedestal: light passes over it; when a level has any, glass can only be put down on them.</summary>
        Slot,
        /// <summary>A sliding ice block; frozen mirror orientation in State (0 "/", 1 "\\") or 2 for solid ice.</summary>
        Ice,
        /// <summary>Light entering a portal leaves its partner (same Pair) in the same direction.</summary>
        Portal,
        /// <summary>A lamp that only counts on some ticks: its state is the tick within Period, lit-able in [WindowFrom, WindowTo].</summary>
        TimedLamp,
    }

    /// <summary>Immutable description of one piece as authored in the level file.</summary>
    public sealed class PieceData
    {
        public PieceType Type { get; }
        public int X { get; }
        public int Y { get; }

        /// <summary>Initial facing of a source, or the direction a prism's stem points to.</summary>
        public Dir Dir { get; }

        /// <summary>Initial mirror or rotor orientation: 0 = "/", 1 = "\".</summary>
        public int State { get; }

        /// <summary>Whether a rotor starts turning. Only used by rotors.</summary>
        public bool Running { get; }

        /// <summary>Color a lamp needs, or the color a glass paints light.</summary>
        public LightColor Color { get; }

        public bool Fixed { get; }

        /// <summary>Timed lamp: ticks per cycle, and the inclusive tick range in which it can be lit.</summary>
        public int Period { get; }
        public int WindowFrom { get; }
        public int WindowTo { get; }

        /// <summary>Portal pair label; exactly two portals share one.</summary>
        public string Pair { get; }

        public PieceData(PieceType type, int x, int y, Dir dir = Dir.N, int state = 0,
            LightColor color = LightColor.White, bool isFixed = true, bool running = false, string pair = null,
            int period = 1, int windowFrom = 0, int windowTo = 0)
        {
            Type = type;
            X = x;
            Y = y;
            Dir = dir;
            State = state;
            Color = color;
            Fixed = isFixed;
            Running = running;
            Pair = pair;
            Period = period;
            WindowFrom = windowFrom;
            WindowTo = windowTo;
        }

        /// <summary>The player can tap this piece.</summary>
        public bool CanTouch => !Fixed && (Type == PieceType.Mirror || Type == PieceType.Source || Type == PieceType.Rotor || Type == PieceType.Prism);

        /// <summary>The player can carry this piece to another cell (a color glass or a movable portal).</summary>
        public bool CanCarry => !Fixed && (Type == PieceType.Glass || Type == PieceType.Portal);

        /// <summary>The player can slide this piece (an ice block).</summary>
        public bool CanSlide => !Fixed && Type == PieceType.Ice;

        /// <summary>The piece changes cell during play, so its state is its cell (y * width + x).</summary>
        public bool IsMobile => Type == PieceType.Glass || Type == PieceType.Ice || Type == PieceType.Portal;

        /// <summary>
        /// How many values this piece's state can take. 1 means it never changes.
        /// A glass's state is its cell, so it depends on the grid; use LevelData.StateCountOf.
        /// </summary>
        public int StateCount
        {
            get
            {
                if (Type == PieceType.Rotor) return Running || !Fixed ? RotorState.Count : 1;
                if (Type == PieceType.TimedLamp) return Period;
                if (Fixed) return 1;
                switch (Type)
                {
                    case PieceType.Mirror: return 2;
                    case PieceType.Source:
                    case PieceType.Prism: return 4;
                    default: return 1;
                }
            }
        }

        public int InitialState
        {
            get
            {
                switch (Type)
                {
                    case PieceType.Source:
                    case PieceType.Prism: return (int)Dir;
                    case PieceType.Mirror: return State;
                    case PieceType.Rotor: return RotorState.Encode(State, Running);
                    case PieceType.TimedLamp: return State;
                    default: return 0;
                }
            }
        }

        public static PieceData Source(int x, int y, Dir dir, bool isFixed = true) =>
            new PieceData(PieceType.Source, x, y, dir: dir, isFixed: isFixed);

        public static PieceData Lamp(int x, int y, LightColor color = LightColor.White) =>
            new PieceData(PieceType.Lamp, x, y, color: color);

        public static PieceData Wall(int x, int y) => new PieceData(PieceType.Wall, x, y);

        public static PieceData Fog(int x, int y) => new PieceData(PieceType.Fog, x, y);

        public static PieceData Mirror(int x, int y, int state, bool isFixed = false) =>
            new PieceData(PieceType.Mirror, x, y, state: state, isFixed: isFixed);

        public static PieceData Glass(int x, int y, LightColor color, bool isFixed = false) =>
            new PieceData(PieceType.Glass, x, y, color: color, isFixed: isFixed);

        /// <summary>Ice block; state 0 "/" or 1 "\" holds a frozen mirror, 2 is solid ice that stops light.</summary>
        public static PieceData Ice(int x, int y, int state, bool isFixed = false) =>
            new PieceData(PieceType.Ice, x, y, state: state, isFixed: isFixed);

        public static PieceData Portal(int x, int y, string pair, bool isFixed = true) =>
            new PieceData(PieceType.Portal, x, y, isFixed: isFixed, pair: pair);

        /// <summary>Lamp lit-able only while its tick (starting at <paramref name="phase"/>) is in [from, to] of each cycle.</summary>
        public static PieceData TimedLamp(int x, int y, int period, int from, int to, int phase = 0, LightColor color = LightColor.White) =>
            new PieceData(PieceType.TimedLamp, x, y, state: phase, color: color, period: period, windowFrom: from, windowTo: to);

        /// <summary>Whether a timed lamp in tick <paramref name="state"/> can count as lit.</summary>
        public bool IsAwake(int state) => Type != PieceType.TimedLamp || (state >= WindowFrom && state <= WindowTo);

        public static PieceData Slot(int x, int y) => new PieceData(PieceType.Slot, x, y);

        public static PieceData Prism(int x, int y, Dir stem, bool isFixed = false) =>
            new PieceData(PieceType.Prism, x, y, dir: stem, isFixed: isFixed);

        public static PieceData Rotor(int x, int y, int state, bool running = true, bool isFixed = false) =>
            new PieceData(PieceType.Rotor, x, y, state: state, isFixed: isFixed, running: running);
    }
}
