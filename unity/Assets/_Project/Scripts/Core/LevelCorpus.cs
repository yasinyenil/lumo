using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace Lumo.Core
{
    public sealed class LevelFileResult
    {
        public string Path { get; }
        public LevelReport Report { get; }

        /// <summary>Set when the file could not be parsed at all.</summary>
        public string ParseError { get; }

        public bool WrotePar { get; }

        public bool IsValid => ParseError == null && Report.IsValid;

        public LevelFileResult(string path, LevelReport report, string parseError, bool wrotePar)
        {
            Path = path;
            Report = report;
            ParseError = parseError;
            WrotePar = wrotePar;
        }
    }

    /// <summary>File-level helpers shared by the Unity editor validator, the dotnet tool and the tests.</summary>
    public static class LevelCorpus
    {
        static readonly Regex ParField = new Regex("\"par\"\\s*:\\s*-?\\d+");

        /// <summary>Finds Assets/Levels from a Unity project dir, the repo root, or any folder below it.</summary>
        public static string FindLevelsRoot(string startDir)
        {
            for (var dir = new DirectoryInfo(startDir); dir != null; dir = dir.Parent)
            {
                foreach (var candidate in new[] { Path.Combine(dir.FullName, "Assets", "Levels"), Path.Combine(dir.FullName, "unity", "Assets", "Levels") })
                    if (Directory.Exists(candidate)) return candidate;
            }
            throw new DirectoryNotFoundException($"Could not find Assets/Levels above {startDir}");
        }

        public static IReadOnlyList<string> FindLevelFiles(string levelsRoot)
        {
            var files = Directory.GetFiles(levelsRoot, "*.json", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }

        /// <summary>
        /// Where a level's spark should go (docs/04 "Kıvılcım"): an empty cell that the beam never crosses while the
        /// shortest solution is played, but that some other line of moves lights, so collecting it means trying
        /// something off the straight path. Prefers cells two moves away; null when no cell qualifies. Deterministic.
        /// </summary>
        public static (int x, int y)? ChooseSpark(LevelData level)
        {
            var solve = Solver.Solve(level);
            if (!solve.Solvable) return null;
            var reach = Solver.SparkReach(level, LevelValidation.SparkExtraMoves);
            var cells = Board.BuildCellIndex(level);

            // Every cell the beam crosses at any step of the shortest solution.
            var onPath = new bool[reach.Length];
            var board = new Board(level);
            void Mark()
            {
                var beam = board.Simulate();
                for (int c = 0; c < onPath.Length; c++)
                    if (beam.Crosses(c % level.Width, c / level.Width)) onPath[c] = true;
            }
            Mark();
            foreach (var move in solve.Solution)
            {
                board.TryApply(move);
                Mark();
            }

            int best = -1, bestScore = int.MaxValue;
            for (int c = 0; c < reach.Length; c++)
            {
                if (reach[c] <= 0 || onPath[c] || cells[c] >= 0) continue;
                int score = Math.Abs(reach[c] - 2);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }
            return best < 0 ? ((int, int)?)null : (best % level.Width, best / level.Width);
        }

        static readonly Regex SparkField = new Regex("\\s*\"spark\"\\s*:\\s*\\{[^}]*\\},?");

        /// <summary>Writes (or replaces) the "spark" field right after "par", keeping the rest of the file as written.</summary>
        public static string WithSpark(string json, int x, int y)
        {
            json = SparkField.Replace(json, "", 1);
            var m = ParField.Match(json);
            if (!m.Success) throw new InvalidOperationException("Level file has no \"par\" field to put the spark after");
            int end = m.Index + m.Length;
            if (end < json.Length && json[end] == ',') end++;
            string nl = json.Contains("\r\n") ? "\r\n" : "\n";
            return json.Insert(end, $"{nl}  \"spark\": {{ \"x\": {x}, \"y\": {y} }},");
        }

        /// <summary>Replaces the value of the "par" field, keeping the rest of the file as written.</summary>
        public static string WithPar(string json, int par)
        {
            if (!ParField.IsMatch(json)) throw new InvalidOperationException("Level file has no \"par\" field to update");
            return ParField.Replace(json, "\"par\": " + par, 1);
        }

        public static LevelFileResult ValidateFile(string path, bool writePar)
        {
            var json = File.ReadAllText(path);
            LevelData level;
            try
            {
                level = LevelJson.Parse(json);
            }
            catch (LevelFormatException e)
            {
                return new LevelFileResult(path, null, e.Message, false);
            }

            var report = LevelValidation.Validate(level);
            bool wrote = false;

            if (writePar && report.Solve != null && report.Solve.Solvable && level.Par != report.Solve.Par)
            {
                File.WriteAllText(path, WithPar(json, report.Solve.Par));
                level.Par = report.Solve.Par;
                report = LevelValidation.Validate(level);
                wrote = true;
            }

            return new LevelFileResult(path, report, null, wrote);
        }
    }
}
