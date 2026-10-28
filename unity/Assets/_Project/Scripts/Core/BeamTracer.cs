using System.Collections.Generic;

namespace Lumo.Core
{
    public enum BeamEnd
    {
        /// <summary>Turned by a mirror or rotor; the next segment starts at the mirror cell.</summary>
        Reflected,
        /// <summary>Stopped by a wall or a source; End is the blocking cell.</summary>
        Blocked,
        /// <summary>Left the grid; End is the first cell outside it.</summary>
        Exited,
        /// <summary>Died in fog; End is the fog cell where it faded.</summary>
        Faded,
        /// <summary>Re-entered a cell in a direction it already travelled.</summary>
        Looped,
    }

    public readonly struct BeamSegment
    {
        public readonly int StartX, StartY, EndX, EndY;
        public readonly Dir Dir;
        public readonly LightColor Color;
        public readonly BeamEnd End;

        public BeamSegment(int startX, int startY, int endX, int endY, Dir dir, LightColor color, BeamEnd end)
        {
            StartX = startX;
            StartY = startY;
            EndX = endX;
            EndY = endY;
            Dir = dir;
            Color = color;
            End = end;
        }
    }

    public sealed class BeamResult
    {
        public IReadOnlyList<BeamSegment> Segments { get; }

        /// <summary>Lamp piece index to the mixed color that reached it. Unlit lamps are absent.</summary>
        public IReadOnlyDictionary<int, LightColor> LampHits { get; }

        public int LampCount { get; }
        public int SatisfiedLampCount { get; }
        public bool IsSolved => LampCount > 0 && SatisfiedLampCount == LampCount;

        internal BeamResult(List<BeamSegment> segments, Dictionary<int, LightColor> lampHits, int lampCount, int satisfied)
        {
            Segments = segments;
            LampHits = lampHits;
            LampCount = lampCount;
            SatisfiedLampCount = satisfied;
        }

        public LightColor ReceivedAt(int lampIndex) =>
            LampHits.TryGetValue(lampIndex, out var c) ? c : LightColor.None;
    }

    public static class Mirror
    {
        /// <summary>State 0 is "/" (N&lt;-&gt;E, S&lt;-&gt;W), state 1 is "\" (N&lt;-&gt;W, S&lt;-&gt;E).</summary>
        public static Dir Reflect(Dir d, int state)
        {
            if (state == 0)
            {
                switch (d)
                {
                    case Dir.N: return Dir.E;
                    case Dir.E: return Dir.N;
                    case Dir.S: return Dir.W;
                    default: return Dir.S;
                }
            }

            switch (d)
            {
                case Dir.N: return Dir.W;
                case Dir.W: return Dir.N;
                case Dir.S: return Dir.E;
                default: return Dir.S;
            }
        }
    }

    /// <summary>Deterministic beam simulation over a level and a vector of piece states.</summary>
    public static class BeamTracer
    {
        public static BeamResult Trace(LevelData level, int[] cellToPiece, int[] states)
        {
            var pieces = level.Pieces;
            var segments = new List<BeamSegment>();
            var hits = new Dictionary<int, LightColor>();
            var visited = new HashSet<int>();

            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i].Type != PieceType.Source) continue;
                visited.Clear();
                TraceOne(level, cellToPiece, states, pieces[i].X, pieces[i].Y, (Dir)states[i], LightColor.White,
                    segments, hits, visited);
            }

            int lamps = 0, satisfied = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i].Type != PieceType.Lamp) continue;
                lamps++;
                hits.TryGetValue(i, out var received);
                if (LightColors.Satisfies(pieces[i].Color, received)) satisfied++;
            }

            return new BeamResult(segments, hits, lamps, satisfied);
        }

        /// <summary>0 = "/", 1 = "\" for a mirror or rotor in the given state.</summary>
        public static int MirrorOrientation(PieceData piece, int state) =>
            piece.Type == PieceType.Rotor ? RotorState.Orientation(state) : state;

        static void TraceOne(LevelData level, int[] cellToPiece, int[] states, int x, int y, Dir dir,
            LightColor color, List<BeamSegment> segments, Dictionary<int, LightColor> hits, HashSet<int> visited)
        {
            int w = level.Width, h = level.Height;
            int startX = x, startY = y;
            int fog = 0;

            while (true)
            {
                int nx = x + dir.Dx(), ny = y + dir.Dy();
                if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                {
                    segments.Add(new BeamSegment(startX, startY, nx, ny, dir, color, BeamEnd.Exited));
                    return;
                }

                int key = ((ny * w) + nx) * 4 + (int)dir;
                if (!visited.Add(key))
                {
                    segments.Add(new BeamSegment(startX, startY, nx, ny, dir, color, BeamEnd.Looped));
                    return;
                }

                x = nx;
                y = ny;
                int pi = cellToPiece[y * w + x];
                if (pi < 0) continue;

                switch (level.Pieces[pi].Type)
                {
                    case PieceType.Wall:
                    case PieceType.Source:
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Blocked));
                        return;

                    case PieceType.Lamp:
                        hits.TryGetValue(pi, out var prev);
                        hits[pi] = LightColors.Mix(prev, color);
                        break;

                    case PieceType.Fog:
                        if (++fog >= Rules.FogLimit)
                        {
                            segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Faded));
                            return;
                        }
                        break;

                    case PieceType.Mirror:
                    case PieceType.Rotor:
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Reflected));
                        dir = Mirror.Reflect(dir, MirrorOrientation(level.Pieces[pi], states[pi]));
                        startX = x;
                        startY = y;
                        break;
                }
            }
        }
    }
}
