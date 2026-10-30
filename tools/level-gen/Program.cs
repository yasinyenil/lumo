// Generates candidate levels from a short spec and keeps the best one the solver likes. Used for Ada 6 and 7
// (docs/05 "Seviye üretimi"): random layouts, filtered by the same Core rules the game plays, so every file it
// writes is solvable, has a checked par and needs the island's new mechanic.
//   dotnet run --project tools/level-gen                 every spec below
//   dotnet run --project tools/level-gen -- 06-04 07-01  only these ids
// Seeds are fixed, so a run always writes the same files. Hand-tune a level afterwards if you like;
// tools/level-validator still checks it like any other.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Lumo.Core;

var only = new HashSet<string>(args.Where(a => !a.StartsWith("--")));
foreach (var a in args)
    if (a.StartsWith("--budget=")) Generator.Budget = TimeSpan.FromSeconds(int.Parse(a.Substring(9)));
string root = LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory());

foreach (var spec in Specs.All)
{
    if (only.Count > 0 && !only.Contains(spec.Id)) continue;
    var sw = Stopwatch.StartNew();
    var best = Generator.Find(spec);
    if (best == null)
    {
        Console.WriteLine($"{spec.Id}: nothing found in {sw.Elapsed.TotalSeconds:0}s");
        continue;
    }
    var path = Path.Combine(root, spec.Id.Substring(0, 2), spec.Id + ".json");
    File.WriteAllText(path, Writer.Json(spec, best.Level, best.Par));
    Console.WriteLine($"{spec.Id}: par {best.Par}, optimal {best.Optimal}, {best.Tries} tries, {sw.Elapsed.TotalSeconds:0.0}s");
}

/// <summary>What a level should contain and prove. Piece tokens: see Generator.Make.</summary>
sealed class Spec
{
    public string Id;
    public int W, H;
    public string[] Pieces;
    public int MinPar, MaxPar;
    public int MaxOptimal = 2;
    /// <summary>dim: the solution dims a source. order: gates open at two or more different moves.
    /// shade: without the shades the level gets shorter. used: every movable piece but one is touched.</summary>
    public string[] Needs = Array.Empty<string>();
    public string[] Mechanics;
    public string Story;
}

static class Specs
{
    static Spec S(string id, int w, int h, int minPar, int maxPar, string[] needs, string[] mechanics, string story, params string[] pieces) =>
        new Spec { Id = id, W = w, H = h, MinPar = minPar, MaxPar = maxPar, Needs = needs, Mechanics = mechanics, Story = story, Pieces = pieces };

    static string[] N(params string[] s) => s;

    public static readonly Spec[] All =
    {
        // Ada 6 — Lacivert Mağara: light intensity, Sisli and shaded corners.
        S("06-01", 7, 5, 1, 2, N("dim"), N("intensity", "sisli"), "DLG_06_DIM", "src:dim", "sisli", "mirror:fixed", "wall", "wall"),
        S("06-02", 7, 5, 2, 3, N("dim", "used"), N("intensity", "sisli", "mirror"), null, "src:dim", "sisli", "mirror", "mirror", "wall"),
        S("06-03", 7, 5, 2, 4, N("dim", "used"), N("intensity", "sisli", "mirror"), null, "src:dim", "src", "sisli", "lamp:bright", "mirror", "mirror", "wall"),
        S("06-04", 7, 5, 2, 4, N("shade", "used"), N("shade", "mirror"), "DLG_06_SHADE", "src", "shade", "lamp", "mirror", "mirror", "mirror:fixed"),
        S("06-05", 8, 5, 3, 5, N("shade", "used"), N("shade", "intensity", "mirror"), null, "src:dim", "shade", "shade", "lamp", "mirror", "mirror", "wall"),
        S("06-06", 8, 6, 3, 5, N("dim", "used"), N("intensity", "sisli", "mirror", "fog"), null, "src:rotdim", "sisli", "mirror", "mirror", "fog", "wall"),
        S("06-07", 8, 6, 3, 6, N("dim", "used"), N("intensity", "sisli", "prism", "mirror"), "DLG_06_MID", "src:dim", "sisli", "lamp", "prism", "mirror", "mirror"),
        S("06-08", 8, 6, 4, 6, N("shade", "used"), N("shade", "prism", "mirror"), null, "src", "shade", "lamp", "lamp", "prism", "mirror", "mirror", "wall"),
        S("06-09", 9, 6, 4, 7, N("dim", "used"), N("intensity", "sisli", "glass", "mirror"), null, "src:dim", "src", "sisli", "lamp:red", "glass:red", "mirror", "mirror", "wall"),
        S("06-10", 9, 6, 4, 7, N("shade", "used"), N("shade", "ice", "mirror"), null, "src", "shade", "lamp", "ice:/", "ice", "mirror", "mirror:fixed", "wall"),
        S("06-11", 9, 6, 4, 7, N("dim", "used"), N("intensity", "sisli", "rotor", "mirror"), null, "src:dim", "sisli", "lamp:bright", "src", "rotor", "mirror", "mirror", "wall"),
        S("06-12", 9, 7, 5, 8, N("dim", "shade", "used"), N("intensity", "sisli", "shade", "mirror"), null, "src:dim", "src", "sisli", "shade", "lamp:bright", "mirror", "mirror", "mirror", "wall"),
        S("06-13", 10, 7, 4, 8, N("dim", "used"), N("intensity", "sisli", "prism", "glass", "mirror", "fog"), null, "src:dim", "sisli", "lamp:blue", "prism", "glass:blue:fixed", "mirror", "mirror", "mirror", "fog"),
        S("06-14", 10, 7, 6, 9, N("dim", "shade", "used"), N("intensity", "sisli", "shade", "prism", "mirror"), null, "src:dim", "sisli", "shade", "lamp", "prism", "mirror", "mirror", "mirror", "wall"),
        S("06-15", 11, 7, 6, 10, N("dim", "shade", "used"), N("intensity", "sisli", "shade", "prism", "mirror", "rotor"), "DLG_06_FACE", "src:dim", "src", "sisli", "shade", "lamp:bright", "lamp", "prism", "rotor", "mirror", "mirror", "wall"),

        // Ada 7 — Mor Saat Kulesi: gates that open in order; 07-12..15 are the four stages of the finale.
        S("07-01", 7, 5, 3, 6, N("order"), N("gate"), "DLG_07_GATE", "src:rot", "gate:1", "gate:2", "lamp", "wall"),
        S("07-02", 7, 5, 3, 6, N("order", "used"), N("gate", "mirror"), null, "src", "gate:1", "gate:2", "lamp", "mirror", "mirror"),
        S("07-03", 8, 5, 4, 7, N("order", "used"), N("gate", "mirror"), null, "src:rot", "gate:1", "gate:2", "gate:3", "lamp", "mirror", "wall"),
        S("07-04", 8, 6, 3, 9, N("order", "used"), N("gate", "glass", "mirror"), "DLG_07_DAYNIGHT", "src:rot", "gate:1:yellow", "gate:2:blue", "lamp", "glass:yellow:fixed", "glass:blue:fixed", "mirror", "mirror"),
        S("07-05", 8, 6, 4, 8, N("order", "used"), N("gate", "prism", "mirror"), null, "src", "gate:1", "gate:2", "lamp", "lamp", "prism", "mirror", "mirror", "wall"),
        S("07-06", 9, 6, 5, 8, N("order", "used"), N("gate", "rotor", "mirror"), null, "src", "gate:1", "gate:2", "lamp", "rotor", "mirror", "mirror", "wall"),
        S("07-07", 9, 6, 5, 9, N("order", "used"), N("gate", "ice", "mirror"), "DLG_07_MID", "src", "gate:1", "gate:2", "lamp", "ice:/", "mirror", "mirror", "wall", "fog"),
        S("07-08", 9, 6, 5, 9, N("order", "dim", "used"), N("gate", "intensity", "sisli", "mirror"), null, "src:dim", "gate:1", "sisli", "src", "gate:2", "mirror", "mirror", "wall"),
        S("07-09", 9, 7, 5, 9, N("order", "shade", "used"), N("gate", "shade", "mirror"), null, "src:rot", "gate:1", "gate:2", "gate:3", "shade", "lamp", "mirror", "mirror"),
        S("07-10", 10, 7, 5, 10, N("order", "used"), N("gate", "glass", "prism", "mirror"), null, "src:rot", "gate:1:red", "gate:2:blue", "lamp", "glass:red:fixed", "glass:blue:fixed", "prism", "mirror", "mirror"),
        S("07-11", 10, 7, 6, 10, N("order", "dim", "used"), N("gate", "intensity", "lamp", "mirror"), null, "src:rotdim", "gate:1:white:bright", "gate:2", "sisli", "mirror", "mirror", "wall", "fog"),
        // Finale: 1 join the paths, 2 share the colors, 3 set the time, 4 make room for Sisli.
        S("07-12", 10, 7, 5, 9, N("used"), N("mirror", "prism"), "DLG_07_FINAL1", "src", "lamp", "lamp", "lamp", "prism", "mirror", "mirror", "mirror", "mirror:fixed", "wall"),
        S("07-13", 10, 7, 4, 10, N("used"), N("prism", "glass", "mirror"), "DLG_07_FINAL2", "src", "lamp:red", "lamp:yellow", "prism", "glass:red:fixed", "glass:yellow:fixed", "mirror", "mirror", "mirror", "wall"),
        S("07-14", 11, 7, 6, 10, N("order", "used"), N("gate", "rotor", "mirror"), "DLG_07_FINAL3", "src", "gate:1", "gate:2", "gate:3", "lamp", "rotor", "mirror", "mirror", "mirror"),
        S("07-15", 11, 8, 6, 12, N("order", "dim"), N("gate", "intensity", "sisli", "shade", "mirror"), "DLG_07_FINAL4", "src:dim", "src", "gate:1", "gate:2", "sisli", "shade", "lamp", "mirror", "mirror", "mirror", "wall"),

        // Gece Bulmacaları (after the finale, on Sisli's island): keep the dark corners dark, give Sisli soft light.
        S("06-N1", 7, 5, 2, 3, N("dim", "used"), N("intensity", "sisli", "shade"), "DLG_06_NIGHT", "src:dim", "sisli", "shade", "mirror", "wall"),
        S("06-N2", 7, 5, 2, 4, N("shade", "used"), N("shade", "mirror"), null, "src", "shade", "shade", "lamp", "mirror", "mirror", "wall"),
        S("06-N3", 8, 5, 3, 5, N("dim", "used"), N("intensity", "sisli", "shade", "mirror", "fog"), null, "src:dim", "src", "sisli", "shade", "mirror", "mirror", "fog"),
        S("06-N4", 8, 6, 3, 6, N("shade", "used"), N("shade", "intensity", "prism", "mirror"), null, "src:dim", "shade", "lamp:bright", "prism", "mirror", "mirror"),
        S("06-N5", 8, 6, 4, 7, N("dim", "shade", "used"), N("intensity", "sisli", "shade", "rotor", "mirror"), null, "src:dim", "sisli", "shade", "lamp", "mirror", "mirror", "rotor"),
        S("06-N6", 9, 6, 4, 7, N("dim", "used"), N("intensity", "sisli", "shade", "prism", "mirror"), null, "src:rotdim", "sisli", "shade", "lamp", "prism", "mirror", "mirror", "wall"),
        S("06-N7", 9, 6, 5, 8, N("dim", "shade", "used"), N("intensity", "sisli", "shade", "mirror"), null, "src:dim", "src", "sisli", "shade", "shade", "lamp:bright", "mirror", "mirror", "mirror"),
        S("06-N8", 9, 7, 6, 10, N("dim", "used"), N("intensity", "sisli", "shade", "prism", "mirror"), null, "src:dim", "src", "sisli", "shade", "lamp:bright", "prism", "mirror", "mirror", "mirror", "wall"),
    };
}

sealed class Found
{
    public LevelData Level;
    public int Par, Optimal, Tries;
}

static class Generator
{
    const int Candidates = 24;
    /// <summary>Search time per level; --budget=SECONDS raises it for hard specs.</summary>
    public static TimeSpan Budget = TimeSpan.FromSeconds(90);

    public static Found Find(Spec spec)
    {
        int seed = spec.Id.Aggregate(17, (h, c) => h * 31 + c);
        var rng = new Random(seed);
        var sw = Stopwatch.StartNew();
        Found best = null;
        double bestScore = double.MinValue;
        int accepted = 0, tries = 0;
        while (accepted < Candidates && sw.Elapsed < Budget)
        {
            tries++;
            var level = Make(spec, rng);
            if (level == null) continue;
            var found = Check(spec, level);
            if (found == null) continue;
            accepted++;
            found.Tries = tries;
            double score = found.Par * 10 - found.Optimal * 4 + Spread(level) * 2;
            if (score > bestScore)
            {
                bestScore = score;
                best = found;
            }
        }
        return best;
    }

    /// <summary>Rough measure of how much of the board the pieces use, so levels do not bunch in a corner.</summary>
    static double Spread(LevelData level)
    {
        var xs = level.Pieces.Select(p => p.X).ToList();
        var ys = level.Pieces.Select(p => p.Y).ToList();
        return (xs.Max() - xs.Min()) / (double)level.Width + (ys.Max() - ys.Min()) / (double)level.Height;
    }

    static LevelData Make(Spec spec, Random rng)
    {
        var level = new LevelData { Id = spec.Id, Island = int.Parse(spec.Id.Substring(0, 2)), Width = spec.W, Height = spec.H };
        var used = new HashSet<int>();

        (int x, int y) Free(bool border)
        {
            for (int k = 0; k < 200; k++)
            {
                int x = rng.Next(spec.W), y = rng.Next(spec.H);
                if (border && x != 0 && y != 0 && x != spec.W - 1 && y != spec.H - 1) continue;
                if (used.Add(y * spec.W + x)) return (x, y);
            }
            return (-1, -1);
        }

        foreach (var token in spec.Pieces)
        {
            var parts = token.Split(':');
            string kind = parts[0], arg = parts.Length > 1 ? parts[1] : "";
            bool rotatable = kind == "src" && arg.StartsWith("rot");
            var (x, y) = Free(kind == "src" && !rotatable);
            if (x < 0) return null;
            Dir inward = x == 0 ? Dir.E : x == spec.W - 1 ? Dir.W : y == 0 ? Dir.N : Dir.S;
            Dir any = (Dir)rng.Next(4);
            PieceData p;
            switch (kind)
            {
                case "src":
                    p = PieceData.Source(x, y, rotatable ? any : inward, isFixed: !rotatable, dimmable: arg.Contains("dim"));
                    break;
                case "mirror":
                    p = PieceData.Mirror(x, y, rng.Next(2), isFixed: arg == "fixed");
                    break;
                case "prism":
                    p = PieceData.Prism(x, y, any, isFixed: arg == "fixed");
                    break;
                case "rotor":
                    p = PieceData.Rotor(x, y, rng.Next(2), running: rng.Next(2) == 0);
                    break;
                case "ice":
                    p = PieceData.Ice(x, y, arg == "/" ? 0 : arg == "\\" ? 1 : 2);
                    break;
                case "glass":
                    LightColors.TryParse(arg, out var gc);
                    p = PieceData.Glass(x, y, gc, isFixed: parts.Length > 2 && parts[2] == "fixed");
                    break;
                case "lamp":
                {
                    var color = LightColor.White;
                    var needs = Intensity.Dim;
                    if (arg == "bright") needs = Intensity.Bright;
                    else if (arg != "") LightColors.TryParse(arg, out color);
                    p = PieceData.Lamp(x, y, color, needs);
                    break;
                }
                case "gate":
                {
                    var color = LightColor.White;
                    if (parts.Length > 2) LightColors.TryParse(parts[2], out color);
                    var needs = parts.Length > 3 && parts[3] == "bright" ? Intensity.Bright : Intensity.Dim;
                    p = PieceData.Gate(x, y, int.Parse(arg), color, needs);
                    break;
                }
                case "sisli": p = PieceData.Sisli(x, y); break;
                case "shade": p = PieceData.Shade(x, y); break;
                case "wall": p = PieceData.Wall(x, y); break;
                case "fog": p = PieceData.Fog(x, y); break;
                default: throw new ArgumentException($"{spec.Id}: unknown token {token}");
            }
            level.Pieces.Add(p);
        }
        return level;
    }

    static Found Check(Spec spec, LevelData level)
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
        for (int i = 0; i < level.Pieces.Count; i++)
            if (level.Pieces[i].Type == PieceType.Gate && board.GetState(i) == 1) return null;

        var r = Solver.Solve(level, maxStates: 120_000);
        if (!r.Solvable || r.HitStateLimit || r.Par < spec.MinPar || r.Par > spec.MaxPar || r.OptimalSolvedStates > spec.MaxOptimal)
            return null;

        if (spec.Needs.Contains("dim") && !r.Solution.Any(m => m.Kind == MoveKind.Dim)) return null;

        if (spec.Needs.Contains("used"))
        {
            int movable = level.Pieces.Count(p => p.CanTouch || p.CanCarry || p.CanSlide || p.CanDim);
            int touched = r.Solution.Select(m => m.PieceIndex).Where(i => i >= 0).Distinct().Count();
            if (touched < movable - 1) return null;
        }

        if (spec.Needs.Contains("order"))
        {
            // Replay the solution and note the move at which each gate opened: at least two different moves.
            var replay = new Board(level);
            var opened = new HashSet<int>();
            for (int step = 0; step < r.Solution.Count; step++)
            {
                var before = replay.CopyStates();
                replay.TryApply(r.Solution[step]);
                for (int i = 0; i < level.Pieces.Count; i++)
                    if (level.Pieces[i].Type == PieceType.Gate && before[i] == 0 && replay.GetState(i) == 1) opened.Add(step);
            }
            if (opened.Count < 2) return null;
        }

        if (spec.Needs.Contains("shade"))
        {
            // The shades must cost the player something: without them the level is solved faster.
            var open = new LevelData { Id = level.Id, Island = level.Island, Width = level.Width, Height = level.Height };
            open.Pieces.AddRange(level.Pieces.Where(p => p.Type != PieceType.Shade));
            if (new Board(open).IsSolved) return Accept(level, r);
            var without = Solver.Solve(open, maxStates: 120_000);
            if (without.Solvable && without.Par >= r.Par) return null;
        }

        return Accept(level, r);
    }

    static Found Accept(LevelData level, SolveResult r) => new Found { Level = level, Par = r.Par, Optimal = r.OptimalSolvedStates };
}

static class Writer
{
    static string Lower(LightColor c) => c.ToString().ToLowerInvariant();

    static string Intensity(Intensity i) => i.ToString().ToLowerInvariant();

    public static string Json(Spec spec, LevelData level, int par)
    {
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append($"  \"id\": \"{level.Id}\",\n");
        sb.Append("  \"version\": 1,\n");
        sb.Append($"  \"island\": {level.Island},\n");
        sb.Append($"  \"titleKey\": \"LVL_{level.Id.Replace('-', '_')}_TITLE\",\n");
        sb.Append($"  \"size\": {{ \"w\": {level.Width}, \"h\": {level.Height} }},\n");
        sb.Append($"  \"par\": {par},\n");
        sb.Append($"  \"mechanics\": [{string.Join(", ", spec.Mechanics.Select(m => $"\"{m}\""))}],\n");
        sb.Append("  \"pieces\": [\n");
        for (int i = 0; i < level.Pieces.Count; i++)
        {
            sb.Append("    ").Append(Piece(level.Pieces[i]));
            sb.Append(i < level.Pieces.Count - 1 ? ",\n" : "\n");
        }
        sb.Append("  ]");
        if (spec.Story != null) sb.Append($",\n  \"storyTrigger\": \"{spec.Story}\"");
        sb.Append("\n}\n");
        return sb.ToString();
    }

    static string Piece(PieceData p)
    {
        string at = $"\"x\": {p.X}, \"y\": {p.Y}";
        string fixedFlag = p.Fixed ? "true" : "false";
        switch (p.Type)
        {
            case PieceType.Source:
                return $"{{ \"type\": \"source\", {at}, \"dir\": \"{p.Dir}\", \"fixed\": {fixedFlag}" +
                       (p.Intensity != Lumo.Core.Intensity.Bright ? $", \"intensity\": \"{Intensity(p.Intensity)}\"" : "") +
                       (p.Dimmable ? ", \"dimmable\": true" : "") + " }";
            case PieceType.Mirror:
                return $"{{ \"type\": \"mirror\", {at}, \"state\": {p.State}, \"fixed\": {fixedFlag} }}";
            case PieceType.Prism:
                return $"{{ \"type\": \"prism\", {at}, \"dir\": \"{p.Dir}\", \"fixed\": {fixedFlag} }}";
            case PieceType.Rotor:
                return $"{{ \"type\": \"rotor\", {at}, \"state\": {p.State}, \"running\": {(p.Running ? "true" : "false")}, \"fixed\": {fixedFlag} }}";
            case PieceType.Ice:
                return p.State == 2
                    ? $"{{ \"type\": \"ice\", {at}, \"fixed\": {fixedFlag} }}"
                    : $"{{ \"type\": \"ice\", {at}, \"mirror\": \"{(p.State == 0 ? "/" : "\\\\")}\", \"fixed\": {fixedFlag} }}";
            case PieceType.Glass:
                return $"{{ \"type\": \"glass\", {at}, \"color\": \"{Lower(p.Color)}\", \"fixed\": {fixedFlag} }}";
            case PieceType.Lamp:
                return $"{{ \"type\": \"lamp\", {at}, \"color\": \"{Lower(p.Color)}\"" +
                       (p.MinIntensity != Lumo.Core.Intensity.Dim ? $", \"needs\": \"{Intensity(p.MinIntensity)}\"" : "") + " }";
            case PieceType.Gate:
                return $"{{ \"type\": \"gate\", {at}, \"order\": {p.Order}, \"color\": \"{Lower(p.Color)}\"" +
                       (p.MinIntensity != Lumo.Core.Intensity.Dim ? $", \"needs\": \"{Intensity(p.MinIntensity)}\"" : "") + " }";
            default:
                return $"{{ \"type\": \"{char.ToLowerInvariant(p.Type.ToString()[0]) + p.Type.ToString().Substring(1)}\", {at} }}";
        }
    }
}
