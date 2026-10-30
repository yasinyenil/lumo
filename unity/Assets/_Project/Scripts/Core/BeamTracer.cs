using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    public enum BeamEnd
    {
        /// <summary>Turned by a mirror or rotor; the next segment starts at the mirror cell.</summary>
        Reflected,
        /// <summary>Stopped by a wall, a source or Sisli; End is the blocking cell.</summary>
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
        public readonly Intensity Intensity;
        public readonly BeamEnd End;

        public BeamSegment(int startX, int startY, int endX, int endY, Dir dir, LightColor color, Intensity intensity, BeamEnd end)
        {
            StartX = startX;
            StartY = startY;
            EndX = endX;
            EndY = endY;
            Dir = dir;
            Color = color;
            Intensity = intensity;
            End = end;
        }
    }

    public sealed class BeamResult
    {
        public IReadOnlyList<BeamSegment> Segments { get; }

        /// <summary>Target piece index to the mixed color that reached it. Targets no light reached are absent.</summary>
        public IReadOnlyDictionary<int, LightColor> LampHits { get; }

        /// <summary>Target piece index to the strongest intensity that reached it.</summary>
        public IReadOnlyDictionary<int, Intensity> IntensityHits { get; }

        /// <summary>Number of targets (lamps, gates, Sisli, shades) and how many are satisfied now.</summary>
        public int LampCount { get; }
        public int SatisfiedLampCount { get; }
        public bool IsSolved => LampCount > 0 && SatisfiedLampCount == LampCount;

        readonly HashSet<int> _satisfied;

        internal BeamResult(List<BeamSegment> segments, Dictionary<int, LightColor> lampHits,
            Dictionary<int, Intensity> intensityHits, HashSet<int> satisfied, int lampCount)
        {
            Segments = segments;
            LampHits = lampHits;
            IntensityHits = intensityHits;
            _satisfied = satisfied;
            LampCount = lampCount;
            SatisfiedLampCount = satisfied.Count;
        }

        public LightColor ReceivedAt(int lampIndex) =>
            LampHits.TryGetValue(lampIndex, out var c) ? c : LightColor.None;

        /// <summary>Strongest light at a target; null when no light reached it.</summary>
        public Intensity? IntensityAt(int index) =>
            IntensityHits.TryGetValue(index, out var i) ? i : (Intensity?)null;

        /// <summary>Whether this target is satisfied now (a lamp lit, a gate open, Sisli and shades at peace).</summary>
        public bool IsSatisfied(int index) => _satisfied.Contains(index);

        /// <summary>Whether any beam passes over cell (x, y): the spark check (docs/04 "Kıvılcım").</summary>
        public bool Crosses(int x, int y)
        {
            foreach (var s in Segments)
            {
                if (s.StartX == s.EndX && x == s.StartX && y >= Math.Min(s.StartY, s.EndY) && y <= Math.Max(s.StartY, s.EndY)) return true;
                if (s.StartY == s.EndY && y == s.StartY && x >= Math.Min(s.StartX, s.EndX) && x <= Math.Max(s.StartX, s.EndX)) return true;
            }
            return false;
        }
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
            var strength = new Dictionary<int, Intensity>();
            var visited = new HashSet<int>();

            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i].Type != PieceType.Source) continue;
                visited.Clear();
                var ray = new Ray(pieces[i].X, pieces[i].Y, SourceState.Facing(states[i]), LightColor.White,
                    SourceState.Intensity(states[i]), 0);
                TraceOne(level, cellToPiece, states, ray, segments, hits, strength, visited);
            }

            int targets = 0;
            var satisfied = new HashSet<int>();
            for (int i = 0; i < pieces.Count; i++)
            {
                if (!pieces[i].IsTarget) continue;
                targets++;
                if (IsSatisfied(pieces[i], states[i], hits, strength, i)) satisfied.Add(i);
            }

            return new BeamResult(segments, hits, strength, satisfied, targets);
        }

        /// <summary>Light good enough for this lamp or gate reaches it: the right color and strong enough.</summary>
        public static bool IsLit(PieceData piece, BeamResult beam, int index) =>
            IsLit(piece, beam.ReceivedAt(index), beam.IntensityAt(index));

        static bool IsLit(PieceData piece, LightColor received, Intensity? strength) =>
            LightColors.Satisfies(piece.Color, received) && strength.HasValue && strength.Value >= piece.MinIntensity;

        static bool IsSatisfied(PieceData piece, int state, Dictionary<int, LightColor> hits,
            Dictionary<int, Intensity> strength, int index)
        {
            hits.TryGetValue(index, out var received);
            Intensity? got = strength.TryGetValue(index, out var g) ? g : (Intensity?)null;
            switch (piece.Type)
            {
                case PieceType.Gate: return state == 1;
                case PieceType.Sisli: return got.HasValue && got.Value <= Intensity.Soft;
                case PieceType.Shade: return !got.HasValue || got.Value == Intensity.Dim;
                default: return piece.IsAwake(state) && IsLit(piece, received, got);
            }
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
            public readonly Intensity Intensity;

            public Ray(int x, int y, Dir dir, LightColor color, Intensity intensity, int fog)
            {
                X = x;
                Y = y;
                Dir = dir;
                Color = color;
                Intensity = intensity;
                Fog = fog;
            }
        }

        static void TraceOne(LevelData level, int[] cellToPiece, int[] states, Ray start, List<BeamSegment> segments,
            Dictionary<int, LightColor> hits, Dictionary<int, Intensity> strength, HashSet<int> visited)
        {
            // A prism splits a ray in two, so rays wait on a stack. Each one starts at the cell it leaves from.
            var pending = new Stack<Ray>();
            pending.Push(start);
            while (pending.Count > 0)
                TraceRay(level, cellToPiece, states, pending.Pop(), pending, segments, hits, strength, visited);
        }

        static void Hit(Dictionary<int, LightColor> hits, Dictionary<int, Intensity> strength, int pi, LightColor color,
            Intensity intensity)
        {
            hits.TryGetValue(pi, out var prev);
            hits[pi] = LightColors.Mix(prev, color);
            if (!strength.TryGetValue(pi, out var was) || intensity > was) strength[pi] = intensity;
        }

        // Every ray of one source has that source's intensity, and visited is cleared per source,
        // so intensity need not be part of the loop key.
        static void TraceRay(LevelData level, int[] cellToPiece, int[] states, Ray ray, Stack<Ray> pending,
            List<BeamSegment> segments, Dictionary<int, LightColor> hits, Dictionary<int, Intensity> strength,
            HashSet<int> visited)
        {
            int w = level.Width, h = level.Height;
            int x = ray.X, y = ray.Y, fog = ray.Fog;
            int startX = x, startY = y;
            var dir = ray.Dir;
            var color = ray.Color;
            var power = ray.Intensity;

            while (true)
            {
                int nx = x + dir.Dx(), ny = y + dir.Dy();
                if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                {
                    segments.Add(new BeamSegment(startX, startY, nx, ny, dir, color, power, BeamEnd.Exited));
                    return;
                }

                // Fog count and color are part of the key: the same cell and direction can lead elsewhere with either changed.
                int key = ((((ny * w) + nx) * 4 + (int)dir) * Rules.FogLimit + fog) * 8 + (int)color;
                if (!visited.Add(key))
                {
                    segments.Add(new BeamSegment(startX, startY, nx, ny, dir, color, power, BeamEnd.Looped));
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
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Blocked));
                        return;

                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                    case PieceType.Gate:
                    case PieceType.Shade:
                        Hit(hits, strength, pi, color, power);
                        break;

                    case PieceType.Sisli:
                        Hit(hits, strength, pi, color, power);
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Blocked));
                        return;

                    case PieceType.Fog:
                        if (++fog >= Rules.FogLimit)
                        {
                            segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Faded));
                            return;
                        }
                        break;

                    case PieceType.Mirror:
                    case PieceType.Rotor:
                    case PieceType.Ice:
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Reflected));
                        dir = Mirror.Reflect(dir, MirrorOrientation(level.Pieces[pi], states[pi]));
                        startX = x;
                        startY = y;
                        break;

                    case PieceType.Portal:
                    {
                        int partner = Partner(level, pi);
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Teleported));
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
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Recolored));
                        color = painted;
                        startX = x;
                        startY = y;
                        break;
                    }

                    case PieceType.Prism:
                        if (!Prism.Accepts((Dir)states[pi], dir))
                        {
                            segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Blocked));
                            return;
                        }
                        segments.Add(new BeamSegment(startX, startY, x, y, dir, color, power, BeamEnd.Split));
                        pending.Push(new Ray(x, y, dir.RotateCw().RotateCw().RotateCw(), color, power, fog));
                        pending.Push(new Ray(x, y, dir.RotateCw(), color, power, fog));
                        return;
                }
            }
        }
    }
}
