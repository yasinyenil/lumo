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
