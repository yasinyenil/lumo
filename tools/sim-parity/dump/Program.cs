// Plays seeded random move sequences on every level with Lumo.Core and writes each step's legality checks,
// piece states and beam to a JSON file. test/parity.test.mjs replays the same steps with functions/src/sim.
//   dotnet run --project tools/sim-parity/dump -- <out.json> [walks per level] [steps per walk]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Lumo.Core;

string outPath = args.Length > 0 ? args[0] : "fixtures.json";
int walks = args.Length > 1 ? int.Parse(args[1]) : 6;
int stepsPerWalk = args.Length > 2 ? int.Parse(args[2]) : 14;

string root = LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory());
string repo = Path.GetFullPath(Path.Combine(root, "..", "..", ".."));
var sb = new StringBuilder("[");
int levels = 0, steps = 0;

foreach (var path in LevelCorpus.FindLevelFiles(root))
{
    var level = LevelJson.Parse(File.ReadAllText(path));
    // A seed from the id, so every run (and every machine) checks the same sequences.
    int seed = 17;
    foreach (char ch in level.Id) seed = seed * 31 + ch;
    var rng = new Random(seed);

    if (levels++ > 0) sb.Append(',');
    sb.Append("{\"file\":").Append(Str(Path.GetRelativePath(repo, path).Replace('\\', '/'))).Append(",\"walks\":[");
    for (int wk = 0; wk < walks; wk++)
    {
        var board = new Board(level);
        if (wk > 0) sb.Append(',');
        sb.Append("{\"start\":").Append(Snapshot(board)).Append(",\"steps\":[");
        for (int s = 0; s < stepsPerWalk; s++)
        {
            // Probe some random moves, legal or not, then play one legal move.
            var probes = new List<(Move move, bool legal)>();
            for (int k = 0; k < 4; k++)
            {
                var m = new Move(rng.Next(-1, level.Pieces.Count + 1), (MoveKind)rng.Next(5), rng.Next(-1, level.Width * level.Height + 1));
                probes.Add((m, board.IsLegal(m)));
            }
            var legal = Candidates(level).Where(board.IsLegal).ToList();
            if (legal.Count == 0) break;
            var move = legal[rng.Next(legal.Count)];
            board.TryApply(move);
            steps++;

            if (s > 0) sb.Append(',');
            sb.Append("{\"probes\":[").Append(string.Join(",", probes.Select(p => $"[{MoveJson(p.move)},{(p.legal ? "true" : "false")}]")))
              .Append("],\"move\":").Append(MoveJson(move)).Append(",\"after\":").Append(Snapshot(board)).Append('}');
        }
        sb.Append("]}");
    }
    sb.Append("]}");
}
sb.Append(']');
File.WriteAllText(outPath, sb.ToString());
Console.WriteLine($"{levels} levels, {steps} steps -> {outPath}");

static IEnumerable<Move> Candidates(LevelData level)
{
    yield return Move.Wait();
    for (int i = 0; i < level.Pieces.Count; i++)
    {
        yield return Move.Rotate(i);
        yield return Move.Dim(i);
        for (int d = 0; d < 4; d++) yield return Move.Slide(i, (Dir)d);
        for (int c = 0; c < level.Width * level.Height; c++) yield return Move.Place(i, c);
    }
}

static string MoveJson(Move m) => $"[{m.PieceIndex},{(int)m.Kind},{m.Arg}]";

static string Snapshot(Board board)
{
    var beam = board.Simulate();
    var hits = beam.LampHits.OrderBy(kv => kv.Key).Select(kv => $"[{kv.Key},{(int)kv.Value},{(int)beam.IntensityHits[kv.Key]}]");
    var segs = beam.Segments.Select(s => $"[{s.StartX},{s.StartY},{s.EndX},{s.EndY},{(int)s.Dir},{(int)s.Color},{(int)s.Intensity},{(int)s.End}]");
    return $"{{\"states\":[{string.Join(",", board.CopyStates())}],\"solved\":{(beam.IsSolved ? "true" : "false")}," +
           $"\"satisfied\":{beam.SatisfiedLampCount},\"hits\":[{string.Join(",", hits)}],\"segments\":[{string.Join(",", segs)}]}}";
}

static string Str(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
