using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    public enum WorkshopTool { Source, Lamp, Mirror, FixedMirror, Rotor, Prism, Wall, Fog, Erase }

    public enum WorkshopCheck
    {
        Ok,
        NoSource,
        NoLamp,
        NoMovable,
        /// <summary>Every lamp is lit before the first move.</summary>
        AlreadySolved,
        Unsolvable,
    }

    /// <summary>
    /// "Atölye" (docs/04 "Seviye Editörü"): the player builds small puzzles on the device. Local only: nothing is
    /// shared, there is no free text, and playing a design earns neither stars nor dust (it is a sandbox, not a farm).
    /// Pieces are those of islands 1–3. A tap with a tool places it; tapping the same kind of piece turns it.
    /// </summary>
    public static class Workshop
    {
        public const int Width = 7;
        public const int Height = 5;
        public const int Slots = 6;
        public const int MaxPieces = 14;
        public const string IdPrefix = "W-";

        /// <summary>Solver budget for the check; a design that needs more is reported as not solvable.</summary>
        public const int MaxStates = 60_000;

        public static string Id(int slot) => IdPrefix + slot;

        public static bool TryParseId(string id, out int slot)
        {
            slot = 0;
            return id != null && id.StartsWith(IdPrefix, StringComparison.Ordinal) &&
                   int.TryParse(id.Substring(IdPrefix.Length), out slot) && slot >= 1 && slot <= Slots;
        }

        public static LevelData Empty(int slot) =>
            new LevelData { Id = Id(slot), Island = 1, Width = Width, Height = Height };

        /// <summary>The player's design in a slot, or an empty board.</summary>
        public static LevelData Load(ProfileData profile, int slot)
        {
            foreach (var level in profile.Workshop)
                if (level.Id == Id(slot)) return level;
            return Empty(slot);
        }

        /// <summary>Keeps a design (replacing the slot's old one); an empty board frees the slot.</summary>
        public static void Store(ProfileData profile, LevelData level)
        {
            profile.Workshop.RemoveAll(l => l.Id == level.Id);
            if (level.Pieces.Count > 0) profile.Workshop.Add(level);
            profile.Workshop.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        }

        static int IndexAt(LevelData level, int x, int y)
        {
            for (int i = 0; i < level.Pieces.Count; i++)
                if (level.Pieces[i].X == x && level.Pieces[i].Y == y) return i;
            return -1;
        }

        static WorkshopTool? ToolOf(PieceData p)
        {
            switch (p.Type)
            {
                case PieceType.Source: return WorkshopTool.Source;
                case PieceType.Lamp: return WorkshopTool.Lamp;
                case PieceType.Mirror: return p.Fixed ? WorkshopTool.FixedMirror : WorkshopTool.Mirror;
                case PieceType.Rotor: return WorkshopTool.Rotor;
                case PieceType.Prism: return WorkshopTool.Prism;
                case PieceType.Wall: return WorkshopTool.Wall;
                case PieceType.Fog: return WorkshopTool.Fog;
                default: return null;
            }
        }

        static PieceData Make(WorkshopTool tool, int x, int y)
        {
            switch (tool)
            {
                case WorkshopTool.Source: return PieceData.Source(x, y, Dir.E);
                case WorkshopTool.Lamp: return PieceData.Lamp(x, y);
                case WorkshopTool.Mirror: return PieceData.Mirror(x, y, 0);
                case WorkshopTool.FixedMirror: return PieceData.Mirror(x, y, 0, isFixed: true);
                case WorkshopTool.Rotor: return PieceData.Rotor(x, y, 0);
                case WorkshopTool.Prism: return PieceData.Prism(x, y, Dir.N);
                case WorkshopTool.Wall: return PieceData.Wall(x, y);
                default: return PieceData.Fog(x, y);
            }
        }

        /// <summary>The next look of a piece when tapped with its own tool: sources and prisms turn, mirrors flip.</summary>
        static PieceData Turned(PieceData p)
        {
            switch (p.Type)
            {
                case PieceType.Source: return PieceData.Source(p.X, p.Y, p.Dir.RotateCw());
                case PieceType.Prism: return PieceData.Prism(p.X, p.Y, p.Dir.RotateCw());
                case PieceType.Mirror: return PieceData.Mirror(p.X, p.Y, 1 - p.State, p.Fixed);
                case PieceType.Rotor:
                    // Four looks: "/" running, "\" running, "/" stopped, "\" stopped.
                    return p.State == 0 ? PieceData.Rotor(p.X, p.Y, 1, p.Running) : PieceData.Rotor(p.X, p.Y, 0, !p.Running);
                default: return p;
            }
        }

        /// <summary>A tap on cell (x, y) with a tool. False when nothing changed (outside, full, nothing to turn).</summary>
        public static bool Apply(LevelData level, WorkshopTool tool, int x, int y)
        {
            if (x < 0 || y < 0 || x >= level.Width || y >= level.Height) return false;
            int at = IndexAt(level, x, y);
            if (tool == WorkshopTool.Erase)
            {
                if (at < 0) return false;
                level.Pieces.RemoveAt(at);
            }
            else if (at >= 0)
            {
                var p = level.Pieces[at];
                var next = ToolOf(p) == tool ? Turned(p) : Make(tool, x, y);
                if (ReferenceEquals(next, p)) return false;
                level.Pieces[at] = next;
            }
            else
            {
                if (level.Pieces.Count >= MaxPieces) return false;
                level.Pieces.Add(Make(tool, x, y));
            }
            level.Par = -1;
            return true;
        }

        /// <summary>Whether the design can be played, and its par when it can. Runs the solver: keep it off the main thread.</summary>
        public static (WorkshopCheck check, int par) Check(LevelData level)
        {
            int sources = 0, lamps = 0, movable = 0;
            foreach (var p in level.Pieces)
            {
                if (p.Type == PieceType.Source) sources++;
                if (p.IsTarget) lamps++;
                if (p.CanTouch) movable++;
            }
            if (sources == 0) return (WorkshopCheck.NoSource, -1);
            if (lamps == 0) return (WorkshopCheck.NoLamp, -1);
            if (movable == 0) return (WorkshopCheck.NoMovable, -1);
            if (new Board(level).IsSolved) return (WorkshopCheck.AlreadySolved, -1);
            var r = Solver.Solve(level, maxStates: MaxStates);
            return r.Solvable ? (WorkshopCheck.Ok, r.Par) : (WorkshopCheck.Unsolvable, -1);
        }

        // ------------------------------------------------------------------------------------------------- Save

        /// <summary>A design as save data: size and pieces as [type, x, y, dir, state, fixed, running].</summary>
        public static Dictionary<string, object> Encode(LevelData level)
        {
            var pieces = new List<object>();
            foreach (var p in level.Pieces)
                pieces.Add(new List<object>
                {
                    (long)p.Type, (long)p.X, (long)p.Y, (long)p.Dir, (long)p.State, p.Fixed ? 1L : 0L, p.Running ? 1L : 0L,
                });
            return new Dictionary<string, object> { ["id"] = level.Id, ["pieces"] = pieces };
        }

        /// <summary>The design back from save data; pieces the workshop does not offer are dropped.</summary>
        public static LevelData Decode(Dictionary<string, object> data)
        {
            if (!(data.TryGetValue("id", out var idObj) && idObj is string id && TryParseId(id, out int slot))) return null;
            var level = Empty(slot);
            if (data.TryGetValue("pieces", out var po) && po is List<object> pieces)
                foreach (var item in pieces)
                {
                    if (!(item is List<object> f) || f.Count < 7) continue;
                    long L(int i) => f[i] is long v ? v : 0;
                    var type = (PieceType)L(0);
                    int x = (int)L(1), y = (int)L(2), state = (int)L(4);
                    var dir = (Dir)(L(3) & 3);
                    bool isFixed = L(5) != 0, running = L(6) != 0;
                    if (x < 0 || y < 0 || x >= Width || y >= Height || IndexAt(level, x, y) >= 0) continue;
                    switch (type)
                    {
                        case PieceType.Source: level.Pieces.Add(PieceData.Source(x, y, dir)); break;
                        case PieceType.Lamp: level.Pieces.Add(PieceData.Lamp(x, y)); break;
                        case PieceType.Mirror: level.Pieces.Add(PieceData.Mirror(x, y, state & 1, isFixed)); break;
                        case PieceType.Rotor: level.Pieces.Add(PieceData.Rotor(x, y, state & 1, running)); break;
                        case PieceType.Prism: level.Pieces.Add(PieceData.Prism(x, y, dir)); break;
                        case PieceType.Wall: level.Pieces.Add(PieceData.Wall(x, y)); break;
                        case PieceType.Fog: level.Pieces.Add(PieceData.Fog(x, y)); break;
                    }
                }
            return level;
        }
    }
}
