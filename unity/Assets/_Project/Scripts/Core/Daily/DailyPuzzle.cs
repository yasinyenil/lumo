using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>
    /// SplitMix64: a tiny, fully specified pseudo-random generator. Unlike System.Random its sequence is the same on
    /// every runtime (Mono, IL2CPP, .NET) and is easy to port, so a seed always means the same puzzle (CLAUDE.md rule 1).
    /// </summary>
    public sealed class Prng
    {
        ulong _state;

        public Prng(ulong seed) => _state = seed;

        public ulong NextULong()
        {
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>0 ≤ result &lt; <paramref name="max"/>.</summary>
        public int Next(int max) => max <= 1 ? 0 : (int)(NextULong() % (ulong)max);

        /// <summary><paramref name="min"/> ≤ result ≤ <paramref name="max"/>.</summary>
        public int Range(int min, int max) => min + Next(max - min + 1);
    }

    /// <summary>
    /// "Günlük Işık" (docs/04 "Günlük Bulmaca", offline in v2): one puzzle per calendar day, the same for everyone,
    /// made on the device from the date. It is built backwards: light paths are laid from border sources to lamps with
    /// mirrors on every turn, then the mirrors are knocked out of place (some become turning mirrors), decoys, walls and
    /// fog are added, and the Solver checks the result (solvable, par in the day's range, few equally short answers).
    /// The best of a few candidates wins. Only the mechanics of islands 1–2 appear, so it opens early and stays free.
    /// Difficulty climbs through the week: Monday is gentle, Sunday the hardest.
    /// </summary>
    public static class DailyPuzzle
    {
        public const string IdPrefix = "D-";

        /// <summary>The daily opens once the player has met turning mirrors and played a few of them.</summary>
        public const string UnlockLevel = "02-05";

        const int Candidates = 4;
        const int MaxTries = 2000;
        const int MaxStates = 60_000;

        sealed class Spec
        {
            public int W, H, MinPar, MaxPar;
            public int Paths, MinTurns, MaxTurns, Rotors, Decoys, Walls, Fogs;
        }

        // By difficulty 0..3: Monday–Tuesday 0, Wednesday–Thursday 1, Friday–Saturday 2, Sunday 3.
        static readonly Spec[] Specs =
        {
            new Spec { W = 7, H = 5, MinPar = 2, MaxPar = 4, Paths = 1, MinTurns = 2, MaxTurns = 3, Rotors = 0, Decoys = 1, Walls = 1, Fogs = 0 },
            new Spec { W = 7, H = 5, MinPar = 3, MaxPar = 5, Paths = 2, MinTurns = 2, MaxTurns = 3, Rotors = 0, Decoys = 1, Walls = 1, Fogs = 1 },
            new Spec { W = 8, H = 5, MinPar = 4, MaxPar = 7, Paths = 2, MinTurns = 3, MaxTurns = 4, Rotors = 1, Decoys = 1, Walls = 1, Fogs = 1 },
            new Spec { W = 9, H = 6, MinPar = 6, MaxPar = 10, Paths = 2, MinTurns = 3, MaxTurns = 5, Rotors = 1, Decoys = 2, Walls = 2, Fogs = 1 },
        };

        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        public static string Id(DateTime date) => IdPrefix + Key(date);

        public static bool IsDailyId(string id) => id != null && id.StartsWith(IdPrefix, StringComparison.Ordinal);

        /// <summary>The date of a daily id ("D-2026-10-30").</summary>
        public static bool TryParseId(string id, out DateTime date)
        {
            date = default;
            return IsDailyId(id) && DateTime.TryParseExact(id.Substring(IdPrefix.Length), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date);
        }

        /// <summary>0 (Monday, Tuesday) … 3 (Sunday).</summary>
        public static int Difficulty(DateTime date)
        {
            int weekday = ((int)date.DayOfWeek + 6) % 7; // Monday 0 … Sunday 6
            return weekday == 6 ? 3 : weekday / 2;
        }

        /// <summary>
        /// The puzzle of <paramref name="date"/> (only the calendar day counts). Deterministic; can take a few hundred
        /// milliseconds on a phone, so call it off the main thread (CLAUDE.md "Çözücü ana thread'de çalışmaz").
        /// </summary>
        public static LevelData Generate(DateTime date)
        {
            date = date.Date;
            var spec = Specs[Difficulty(date)];
            ulong seed = (ulong)(date.Year * 10000 + date.Month * 100 + date.Day) * 2654435761UL;

            // Strict first; if a day's seed is unlucky, relax the par range so there is always a puzzle.
            var level = Find(date, spec, new Prng(seed), relax: 0)
                        ?? Find(date, spec, new Prng(seed ^ 0x5DEECE66DUL), relax: 1)
                        ?? Find(date, Specs[0], new Prng(seed ^ 0xB5AD4ECEUL), relax: 2);
            if (level == null) throw new InvalidOperationException($"No daily puzzle for {Key(date)}.");
            return level;
        }

        static LevelData Find(DateTime date, Spec spec, Prng rng, int relax)
        {
            int minPar = Math.Max(2, spec.MinPar - relax), maxPar = spec.MaxPar + relax, maxOptimal = 3 + relax * 2;
            LevelData best = null;
            int bestScore = int.MinValue, accepted = 0;
            for (int t = 0; t < MaxTries && accepted < Candidates; t++)
            {
                var level = Make(date, spec, rng);
                if (level == null) continue;
                var r = Check(level, minPar, maxPar, maxOptimal);
                if (r == null) continue;
                accepted++;
                level.Par = r.Par;
                int score = r.Par * 10 - r.OptimalSolvedStates * 4 + Spread(level);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = level;
                }
            }
            return best;
        }

        /// <summary>How much of the board the pieces span (0..20), so puzzles do not bunch in a corner.</summary>
        static int Spread(LevelData level)
        {
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var p in level.Pieces)
            {
                minX = Math.Min(minX, p.X);
                maxX = Math.Max(maxX, p.X);
                minY = Math.Min(minY, p.Y);
                maxY = Math.Max(maxY, p.Y);
            }
            return (maxX - minX) * 10 / level.Width + (maxY - minY) * 10 / level.Height;
        }

        static LevelData Make(DateTime date, Spec spec, Prng rng)
        {
            var level = new LevelData
            {
                Id = Id(date),
                Island = 1 + date.DayOfYear % 2,
                TitleKey = "UI_DAILY_TITLE",
                Width = spec.W,
                Height = spec.H,
            };
            int w = spec.W, h = spec.H;
            var occupied = new HashSet<int>(); // cells holding a piece
            var lit = new HashSet<int>();      // cells a solution beam crosses: nothing may stand there later
            var turns = new List<int>();       // indexes of the mirrors on the paths

            bool Inside(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;
            bool Free(int x, int y) => Inside(x, y) && !occupied.Contains(y * w + x) && !lit.Contains(y * w + x);

            for (int path = 0; path < spec.Paths; path++)
            {
                // A fixed source on the border, shining inwards.
                int sx = -1, sy = -1;
                for (int k = 0; k < 50 && sx < 0; k++)
                {
                    int edge = rng.Next(4);
                    int cx = edge == 0 ? 0 : edge == 1 ? w - 1 : rng.Next(w);
                    int cy = edge == 2 ? 0 : edge == 3 ? h - 1 : rng.Next(h);
                    if ((cx == 0 || cx == w - 1) && (cy == 0 || cy == h - 1)) continue; // no corners
                    if (Free(cx, cy))
                    {
                        sx = cx;
                        sy = cy;
                    }
                }
                if (sx < 0) return null;
                Dir dir = sx == 0 ? Dir.E : sx == w - 1 ? Dir.W : sy == 0 ? Dir.N : Dir.S;
                level.Pieces.Add(PieceData.Source(sx, sy, dir));
                occupied.Add(sy * w + sx);

                // Straight runs with a mirror at each turn, then the lamp; each step picks among the runs that fit.
                int x = sx, y = sy, turnsLeft = rng.Range(spec.MinTurns, spec.MaxTurns);
                var pathCells = new List<int>();
                bool Open(int cx, int cy) => Free(cx, cy) && !pathCells.Contains(cy * w + cx);
                var options = new List<(int run, Dir next)>();
                while (true)
                {
                    bool last = turnsLeft == 0;
                    options.Clear();
                    for (int run = 1; run <= 3; run++)
                    {
                        bool clear = true;
                        for (int s = 1; s <= run + 1 && clear; s++) clear = Open(x + dir.Dx() * s, y + dir.Dy() * s);
                        if (!clear) break;
                        int ex = x + dir.Dx() * (run + 1), ey = y + dir.Dy() * (run + 1);
                        if (last)
                        {
                            options.Add((run, dir));
                            continue;
                        }
                        // A turn only where the light can go on afterwards.
                        foreach (var turn in new[] { dir.RotateCw(), dir.RotateCw().RotateCw().RotateCw() })
                            if (Open(ex + turn.Dx(), ey + turn.Dy())) options.Add((run, turn));
                    }
                    if (options.Count == 0) return null;
                    var (len, next) = options[rng.Next(options.Count)];
                    for (int s = 0; s < len; s++)
                    {
                        x += dir.Dx();
                        y += dir.Dy();
                        pathCells.Add(y * w + x);
                    }
                    x += dir.Dx();
                    y += dir.Dy();
                    if (last)
                    {
                        level.Pieces.Add(PieceData.Lamp(x, y));
                        occupied.Add(y * w + x);
                        break;
                    }
                    turnsLeft--;
                    int state = Mirror.Reflect(dir, 0) == next ? 0 : 1;
                    turns.Add(level.Pieces.Count);
                    level.Pieces.Add(PieceData.Mirror(x, y, state));
                    occupied.Add(y * w + x);
                    dir = next;
                }
                foreach (int c in pathCells) lit.Add(c);
            }

            // Knock the path mirrors out of place; some become turning mirrors that must be stopped at the right time.
            for (int r = 0; r < spec.Rotors && turns.Count > 0; r++)
            {
                int pick = turns[rng.Next(turns.Count)];
                var m = level.Pieces[pick];
                level.Pieces[pick] = PieceData.Rotor(m.X, m.Y, rng.Next(2), running: true);
                turns.Remove(pick);
            }
            foreach (int i in turns)
            {
                var m = level.Pieces[i];
                if (rng.Next(4) > 0) level.Pieces[i] = PieceData.Mirror(m.X, m.Y, 1 - m.State);
            }

            // Decoys and obstacles away from the solution's beams.
            void Place(int count, Func<int, int, PieceData> make)
            {
                for (int n = 0; n < count; n++)
                    for (int k = 0; k < 30; k++)
                    {
                        int cx = rng.Next(w), cy = rng.Next(h);
                        if (!Free(cx, cy)) continue;
                        level.Pieces.Add(make(cx, cy));
                        occupied.Add(cy * w + cx);
                        break;
                    }
            }
            Place(spec.Decoys, (cx, cy) => PieceData.Mirror(cx, cy, rng.Next(2)));
            Place(spec.Walls, (cx, cy) => PieceData.Wall(cx, cy));
            Place(spec.Fogs, (cx, cy) => PieceData.Fog(cx, cy));
            return level;
        }

        static SolveResult Check(LevelData level, int minPar, int maxPar, int maxOptimal)
        {
            Board board;
            try
            {
                board = new Board(level);
            }
            catch (LevelFormatException)
            {
                return null;
            }
            if (board.IsSolved) return null;

            var r = Solver.Solve(level, maxStates: MaxStates);
            if (!r.Solvable || r.HitStateLimit || r.Par < minPar || r.Par > maxPar || r.OptimalSolvedStates > maxOptimal) return null;
            return r;
        }
    }
}
