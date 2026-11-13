// Validates every island in unity/Assets/Islands with the same Core code the game uses (docs/v3/04):
// ids and references, and that following the help finds every clue, finishes every quest, makes every
// recipe and opens every zone.
//   dotnet run --project tools/island-validator
//   dotnet run --project tools/island-validator -- --steps   also print the walkthrough
using System;
using System.IO;
using System.Linq;
using Lumo.Core;
using Lumo.Core.Explore;

bool steps = args.Contains("--steps");
string root = args.FirstOrDefault(a => !a.StartsWith("--"))
    ?? Path.Combine(Path.GetDirectoryName(LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory())), "Islands");

var files = Directory.GetFiles(root, "*.json").OrderBy(f => f, StringComparer.Ordinal).ToArray();
Console.WriteLine($"{files.Length} islands in {root}");
Console.WriteLine($"{"id",-10}{"zones",6}{"clues",6}{"items",6}{"quests",7}{"recipes",8}{"steps",6}  status");

int errors = 0;
foreach (var path in files)
{
    IslandData island;
    try
    {
        island = IslandJson.Parse(File.ReadAllText(path));
    }
    catch (IslandFormatException e)
    {
        errors++;
        Console.WriteLine($"{Path.GetFileNameWithoutExtension(path),-10}  ERROR");
        Console.WriteLine($"    error: {e.Message}");
        continue;
    }

    var problems = WorldSolver.Check(island);
    string levels = LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory());
    foreach (var room in island.Rooms)
        if (!string.IsNullOrEmpty(room.Level) && Directory.GetFiles(levels, room.Level + ".json", SearchOption.AllDirectories).Length == 0)
            problems.Add($"Room {room.Id}: level {room.Level} is not in Assets/Levels");
    var state = new WorldState(island);
    int count = 0;
    var walk = new System.Collections.Generic.List<string>();
    if (problems.Count == 0)
        for (var step = WorldSolver.NextStep(island, state); step != null && count < 10000; step = WorldSolver.NextStep(island, state))
        {
            state.Apply(step.Value);
            walk.Add(step.Value.ToString());
            count++;
        }

    Console.WriteLine($"{island.Id,-10}{island.Zones.Count,6}{island.Clues.Count,6}{island.Items.Count,6}{island.Quests.Count,7}{island.Recipes.Count,8}{count,6}  {(problems.Count == 0 ? "ok" : "ERROR")}");
    foreach (var p in problems) Console.WriteLine($"    error: {p}");
    if (steps) foreach (var w in walk) Console.WriteLine($"    {w}");
    errors += problems.Count;
}

Console.WriteLine($"{errors} errors");
return errors > 0 || files.Length == 0 ? 1 : 0;
