using System;
using System.IO;
using System.Linq;
using System.Text;
using Lumo.Core;
using UnityEditor;
using UnityEngine;

namespace Lumo.Editor
{
    /// <summary>
    /// Editor and batchmode front end for Core's level validation. The same checks run in
    /// tools/level-validator and in LevelCorpusTests.
    /// </summary>
    public static class LevelValidator
    {
        [MenuItem("Lumo/Levels/Validate All")]
        static void ValidateMenu() => Run(writePar: false);

        [MenuItem("Lumo/Levels/Validate All and Write Par")]
        static void ValidateAndWriteMenu()
        {
            Run(writePar: true);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// -executeMethod Lumo.Editor.LevelValidator.ValidateAllCli [-writePar]
        /// Exits with 1 when any level has errors.
        /// </summary>
        public static void ValidateAllCli()
        {
            bool write = Environment.GetCommandLineArgs().Contains("-writePar");
            int errors = Run(write);
            EditorApplication.Exit(errors > 0 ? 1 : 0);
        }

        static int Run(bool writePar)
        {
            var root = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "Levels");
            int errors = 0;
            var log = new StringBuilder();

            foreach (var path in LevelCorpus.FindLevelFiles(root))
            {
                var result = LevelCorpus.ValidateFile(path, writePar);
                var name = Path.GetFileNameWithoutExtension(path);

                if (result.ParseError != null)
                {
                    errors++;
                    Debug.LogError($"[Levels] {name}: {result.ParseError}");
                    continue;
                }

                var r = result.Report;
                foreach (var e in r.Errors) Debug.LogError($"[Levels] {name}: {e}");
                foreach (var w in r.Warnings) Debug.LogWarning($"[Levels] {name}: {w}");
                errors += r.Errors.Count;

                log.AppendLine($"{name}  par {r.Solve?.Par ?? -1}  optimal {r.Solve?.OptimalSolvedStates ?? 0}" +
                               (result.WrotePar ? "  (par written)" : ""));
            }

            Debug.Log($"[Levels] {errors} errors\n{log}");
            return errors;
        }
    }
}
