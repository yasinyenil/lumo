namespace Lumo.Core
{
    public static class Rules
    {
        /// <summary>A beam fades in the Nth fog cell it enters.</summary>
        public const int FogLimit = 2;

        /// <summary>
        /// Applies one player tap to a state vector: the tapped piece changes, then the clock ticks once
        /// and every running rotor turns. Returns false and leaves the states alone if the piece cannot be tapped.
        /// </summary>
        public static bool ApplyTap(LevelData level, int[] states, int pieceIndex)
        {
            var pieces = level.Pieces;
            if (pieceIndex < 0 || pieceIndex >= pieces.Count || !pieces[pieceIndex].CanTouch) return false;

            var piece = pieces[pieceIndex];
            states[pieceIndex] = piece.Type == PieceType.Rotor
                ? RotorState.ToggleRunning(states[pieceIndex])
                : (states[pieceIndex] + 1) % piece.StateCount;

            for (int i = 0; i < pieces.Count; i++)
                if (pieces[i].Type == PieceType.Rotor && RotorState.IsRunning(states[i]))
                    states[i] = RotorState.Turn(states[i]);

            return true;
        }
    }

    /// <summary>
    /// A rotor's state packs its mirror orientation (bit 0: 0 = "/", 1 = "\") and whether it is running (bit 1).
    /// A running rotor turns once per player move; tapping it stops or restarts it. See docs/04-oyun-tasarimi-gdd.md.
    /// </summary>
    public static class RotorState
    {
        public const int Count = 4;

        public static int Encode(int orientation, bool running) => (orientation & 1) | (running ? 2 : 0);

        public static int Orientation(int state) => state & 1;

        public static bool IsRunning(int state) => (state & 2) != 0;

        public static int ToggleRunning(int state) => state ^ 2;

        public static int Turn(int state) => state ^ 1;
    }
}
