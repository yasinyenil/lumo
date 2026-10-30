// Validates every level in unity/Assets/Levels with the same Core code the game uses.
//   dotnet run --project tools/level-validator              check only
//   dotnet run --project tools/level-validator -- --write   also write the solver's par into the files
//   dotnet run --project tools/level-validator -- --sparks  place each level's optional spark (docs/04 "Kıvılcım")
using System;
using System.IO;
using System.Linq;
using Lumo.Core;

bool write = args.Contains("--write");
bool sparks = args.Contains("--sparks");
string root = args.FirstOrDefault(a => !a.StartsWith("--")) ?? LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory());

int errors = 0, warnings = 0;
var files = LevelCorpus.FindLevelFiles(root);
Console.WriteLine($"{files.Count} levels in {root}");
Console.WriteLine($"{"id",-7}{"par",4}{"optimal",9}{"explored",10}  status");

foreach (var path in files)
{
    if (sparks) PlaceSpark(path);
    var result = LevelCorpus.ValidateFile(path, write);
    if (result.ParseError != null)
    {
        errors++;
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(path),-7}{"-",4}{"-",9}{"-",10}  ERROR");
        Console.WriteLine($"    error: {result.ParseError}");
        continue;
    }

    var r = result.Report;
    var s = r.Solve;
    string status = !r.IsValid ? "ERROR" : r.Warnings.Count > 0 ? "warn" : "ok";
    if (result.WrotePar) status += " (par written)";
    Console.WriteLine($"{r.Level.Id,-7}{(s?.Par ?? -1),4}{(s?.OptimalSolvedStates ?? 0),9}{(s?.ExploredStates ?? 0),10}  {status}");

    foreach (var e in r.Errors) Console.WriteLine($"    error: {e}");
    foreach (var w in r.Warnings) Console.WriteLine($"    warning: {w}");
    errors += r.Errors.Count;
    warnings += r.Warnings.Count;
}

Console.WriteLine($"{errors} errors, {warnings} warnings");
return errors > 0 ? 1 : 0;

// Levels that already have a spark keep it; the rest get one when a good cell exists.
static void PlaceSpark(string path)
{
    var json = File.ReadAllText(path);
    LevelData level;
    try
    {
        level = LevelJson.Parse(json);
    }
    catch (LevelFormatException)
    {
        return;
    }
    if (level.HasSpark) return;
    var spark = LevelCorpus.ChooseSpark(level);
    if (spark == null)
    {
        Console.WriteLine($"{level.Id}: no spark cell");
        return;
    }
    File.WriteAllText(path, LevelCorpus.WithSpark(json, spark.Value.x, spark.Value.y));
}
