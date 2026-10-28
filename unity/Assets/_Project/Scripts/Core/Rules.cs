namespace Lumo.Core
{
    public static class Rules
    {
        /// <summary>A beam fades in the Nth fog cell it enters.</summary>
        public const int FogLimit = 2;

        /// <summary>
        /// Applies one player move to a state vector: the piece changes (a tap turns it, a place carries a glass,
        /// a slide pushes ice, a dim softens a source, a wait changes nothing), then the clock ticks once: every
        /// running rotor turns and every timed lamp moves to its next tick; last, lit gates latch open (Latch). Returns false and leaves the states alone
        /// if the move is not allowed. <paramref name="cells"/> is the static cell index from Board (glass excluded).
        /// </summary>
        public static bool Apply(LevelData level, int[] cells, int[] states, Move move)
        {
            if (!IsLegal(level, cells, states, move)) return false;

            var pieces = level.Pieces;
            int i = move.PieceIndex;
            if (move.Kind == MoveKind.Wait) { }
            else if (move.Kind == MoveKind.Place)
                states[i] = move.Arg;
            else if (move.Kind == MoveKind.Slide)
                states[i] = SlideTarget(level, cells, states, i, (Dir)move.Arg);
            else if (move.Kind == MoveKind.Dim)
                states[i] = SourceState.Dim(states[i]);
            else if (pieces[i].Type == PieceType.Rotor)
                states[i] = RotorState.ToggleRunning(states[i]);
            else if (pieces[i].Type == PieceType.Source)
                states[i] = SourceState.Turn(states[i]);
            else
                states[i] = (states[i] + 1) % pieces[i].StateCount;

            for (int r = 0; r < pieces.Count; r++)
            {
                if (pieces[r].Type == PieceType.Rotor && RotorState.IsRunning(states[r]))
                    states[r] = RotorState.Turn(states[r]);
                else if (pieces[r].Type == PieceType.TimedLamp)
                    states[r] = (states[r] + 1) % pieces[r].Period;
            }

            Latch(level, cells, states);
            return true;
        }

        /// <summary>
        /// Opens every gate that light reaches now and whose lower-numbered gates are all open. Gates are checked
        /// in order, so lighting 1 and 2 together opens both, while lighting 2 alone opens nothing (docs/04).
        /// An open gate stays open. Runs after each move and on the starting states.
        /// </summary>
        public static void Latch(LevelData level, int[] cells, int[] states)
        {
            if (!level.HasGates) return;
            var pieces = level.Pieces;
            var beam = BeamTracer.Trace(level, cells, states);
            for (int order = 1; ; order++)
            {
                int g = level.GateWithOrder(order);
                if (g < 0) return;
                if (states[g] == 1) continue;
                if (!BeamTracer.IsLit(pieces[g], beam, g)) return;
                states[g] = 1;
            }
        }

        public static bool IsLegal(LevelData level, int[] cells, int[] states, Move move)
        {
            var pieces = level.Pieces;
            if (move.Kind == MoveKind.Wait) return level.HasClock;
            int i = move.PieceIndex;
            if (i < 0 || i >= pieces.Count) return false;

            switch (move.Kind)
            {
                case MoveKind.Rotate:
                    return pieces[i].CanTouch;

                case MoveKind.Dim:
                    return pieces[i].CanDim;

                case MoveKind.Slide:
                    return pieces[i].CanSlide && move.Arg >= 0 && move.Arg < 4 &&
                        SlideTarget(level, cells, states, i, (Dir)move.Arg) != states[i];

                default:
                    if (!pieces[i].CanCarry || move.Arg < 0 || move.Arg >= cells.Length || move.Arg == states[i]) return false;
                    int there = cells[move.Arg];
                    if (there >= 0 ? pieces[there].Type != PieceType.Slot : level.HasSlots) return false;
                    return MobileAt(level, states, move.Arg, i) < 0;
            }
        }

        /// <summary>Where an ice block pushed in <paramref name="dir"/> stops: before the edge or any other piece.</summary>
        public static int SlideTarget(LevelData level, int[] cells, int[] states, int piece, Dir dir)
        {
            int w = level.Width, h = level.Height;
            int x = states[piece] % w, y = states[piece] / w;
            while (true)
            {
                int nx = x + dir.Dx(), ny = y + dir.Dy();
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) break;
                int c = ny * w + nx;
                if (cells[c] >= 0 || MobileAt(level, states, c, piece) >= 0) break;
                x = nx;
                y = ny;
            }
            return y * w + x;
        }

        /// <summary>The glass or ice block on <paramref name="cell"/> other than <paramref name="except"/>, or -1.</summary>
        static int MobileAt(LevelData level, int[] states, int cell, int except)
        {
            for (int g = 0; g < level.Pieces.Count; g++)
                if (g != except && level.Pieces[g].IsMobile && states[g] == cell) return g;
            return -1;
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
