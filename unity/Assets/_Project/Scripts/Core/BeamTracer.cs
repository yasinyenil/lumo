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
        /// <summary>Passed a color glass and took its color; the next segment starts at the glass cell.</summary>
        Recolored,
        /// <summary>Entered a portal; the next segment starts at its partner.</summary>
        Teleported,
        /// <summary>Split by a prism; two new segments start at the prism cell, turned left and right.</summary>
        Split,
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

    /// <summary>
    /// A prism is a T: its state is the direction its stem points to. Light coming up the stem
    /// (travelling opposite to the stem) splits to both sides of the bar; light from any other side is blocked.
    /// </summary>
    public static class Prism
    {
        public static bool Accepts(Dir stem, Dir travel) => travel == stem.RotateCw().RotateCw();
    }

    /// <summary>Deterministic beam simulation over a level and a vector of piece states.</summary>
    public static class BeamTracer
    {
        public static BeamResult Trace(LevelData level, int[] cellToPiece, int[] states)
        {
            var pieces = level.Pieces;
            cellToPiece = WithGlass(level, cellToPiece, states);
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
                if (pieces[i].Type != PieceType.Lamp && pieces[i].Type != PieceType.TimedLamp) continue;
                lamps++;
                hits.TryGetValue(i, out var received);
                if (pieces[i].IsAwake(states[i]) && LightColors.Satisfies(pieces[i].Color, received)) satisfied++;
            }

            return new BeamResult(segments, hits, lamps, satisfied);
        }

        /// <summary>The static cell index plus every glass, ice block and portal on the cell its state says it is on.</summary>
        static int[] WithGlass(LevelData level, int[] cellToPiece, int[] states)
        {
            int[] cells = null;
            for (int i = 0; i < level.Pieces.Count; i++)
            {
                if (!level.Pieces[i].IsMobile) continue;
                cells ??= (int[])cellToPiece.Clone();
                cells[states[i]] = i;
            }
            return cells ?? cellToPiece;
        }

        static int Partner(LevelData level, int portal)
        {
            var pair = level.Pieces[portal].Pair;
            for (int i = 0; i < level.Pieces.Count; i++)
                if (i != portal && level.Pieces[i].Type == PieceType.Portal && level.Pieces[i].Pair == pair) return i;
            return portal;
        }

        /// <summary>0 = "/", 1 = "\" for a mirror or rotor in the given state.</summary>
        public static int MirrorOrientation(PieceData piece, int state) =>
            piece.Type == PieceType.Rotor ? RotorState.Orientation(state) : piece.Type == PieceType.Ice ? piece.State : state;

        readonly struct Ray
        {
            public readonly int X, Y, Fog;
            public readonly Dir Dir;
            public readonly LightColor Color;

            public Ray(int x, int y, Dir dir, LightColor color, int fog)
            {
                X = x;
                Y = y;
                Dir = dir;
                Color = color;
                Fog = fog;
            }
        }

        static void TraceOne(LevelData level, int[] cellToPiece, int[] states, int x, int y, Dir dir,
            LightColor color, List<BeamSegment> segments, Dictionary<int, LightColor> hits, HashSet<int> visited)
        {
            // A prism splits a ray in two, so rays wait on a stack. Each one starts at the cell it leaves from.
            var pending = new Stack<Ray>();
            pending.Push(new Ray(x, y, dir, color, 0));
            while (pending.Count > 0) TraceRay(level, cellToPiece, states, pending.Pop(), pending, segments, hits, visited);
        }

        static void TraceRay(LevelData level, int[] cellToPiece, int[] states, Ray ray, Stack<Ray> pending,
            List<BeamSegment> segments, Dictionary<int, LightColor> hits, HashSet<int> visited)
        {
            int w = level.Width, h = level.Height;
            int x = ray.X, y = ray.Y, fog = ray.Fog;
            int startX = x, startY = y;
            var dir = ray.Dir;
            var color = ray.Color;

            while (true)
            {
                int nx = x + dir.Dx(), ny = y + dir.Dy();
                if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                {
                    segments.Add(new BeamSegment(startX, startY, nx, ny, dir, color, BeamEnd.Exited));
                    return;
                }

                // Fog count and color are part of the key: the same cell and direction can lead elsewhere with either changed.
                int key = ((((ny * w) + nx) * 4 + (int)dir) * Rules.FogLimit + fog) * 8 + (int)color;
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
                    case PieceType.Ice when level.Pieces[pi].State == 2:
                    case PieceType.Wall:
                    case PieceType.Source:
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Blocked));
                        return;

                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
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
                    case PieceType.Ice:
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Reflected));
                        dir = Mirror.Reflect(dir, MirrorOrientation(level.Pieces[pi], states[pi]));
                        startX = x;
                        startY = y;
                        break;

                    case PieceType.Portal:
                    {
                        int partner = Partner(level, pi);
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Teleported));
                        x = states[partner] % w;
                        y = states[partner] / w;
                        startX = x;
                        startY = y;
                        break;
                    }

                    case PieceType.Glass:
                    {
                        var painted = level.Pieces[pi].Color;
                        if (painted == color) break;
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Recolored));
                        color = painted;
                        startX = x;
                        startY = y;
                        break;
                    }

                    case PieceType.Prism:
                        if (!Prism.Accepts((Dir)states[pi], dir))
                        {
                            segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Blocked));
                            return;
                        }
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, BeamEnd.Split));
                        pending.Push(new Ray(x, y, dir.RotateCw().RotateCw().RotateCw(), color, fog));
                        pending.Push(new Ray(x, y, dir.RotateCw(), color, fog));
                        return;
                }
            }
        }
    }
}
