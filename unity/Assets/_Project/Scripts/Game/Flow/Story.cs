using System.Collections.Generic;
using Lumo.Core;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// When scenes play (docs/03 "Ada 2–7 sahne iskeleti"): ARRIVE on first entering an island (2–7),
    /// the level's storyTrigger before it (01-01 opens with INTRO), OUTRO after an island's last level.
    /// A scene key is the line prefix, e.g. "DLG_02_ROTOR" for DLG_02_ROTOR_01..04.
    /// </summary>
    public static class StoryCatalog
    {
        public const string Intro = "DLG_01_INTRO";

        public static string Arrival(int island) => island >= 2 && island <= Progression.IslandCount ? $"DLG_{island:00}_ARRIVE" : null;

        public static string Before(LevelData level)
        {
            if (!string.IsNullOrEmpty(level.StoryTrigger)) return level.StoryTrigger;
            return level.Id == Progression.LevelId(1, 1) ? Intro : null;
        }

        /// <summary>Played after the night's last puzzle.</summary>
        public const string NightEnd = "DLG_06_NIGHT_END";

        public static string After(string levelId) =>
            Progression.TryParseLevelId(levelId, out int island, out int number) && number == Progression.LevelsPerIsland
                ? $"DLG_{island:00}_OUTRO"
                : Progression.TryParseNightId(levelId, out int night) && night == Progression.NightLevels ? NightEnd : null;

        /// <summary>Lines of a scene the profile has not seen yet; empty when there is nothing to play.</summary>
        public static List<string> Unseen(LocTable loc, ProfileData profile, string scene)
        {
            if (scene == null || profile.SeenScenes.Contains(scene)) return new List<string>();
            return loc.KeysWithPrefix(scene);
        }

        /// <summary>Tutorial bubbles of an island's first level: (at start, after 5 s idle, on success), or null.</summary>
        public static (string start, string idle, string success)? Tutorial(LocTable loc, string levelId)
        {
            if (!Progression.TryParseLevelId(levelId, out int island, out int number) || number != 1) return null;
            string Key(int n) => $"TUT_{island:00}_{n:00}";
            if (!loc.Has(Key(1))) return null;
            return (Key(1), Key(2), Key(3));
        }

        public const int TutorialIdleMs = 5000;
    }

    /// <summary>Plays a scene line by line; the UI shows Current and calls Next on tap.</summary>
    public sealed class DialogueQueue
    {
        readonly List<string> _lines;
        int _index;

        public DialogueQueue(string scene, List<string> lines)
        {
            Scene = scene;
            _lines = lines ?? new List<string>();
        }

        public string Scene { get; }
        public bool Done => _index >= _lines.Count;
        public string Current => Done ? null : _lines[_index];
        public int Index => _index;
        public int Count => _lines.Count;

        /// <summary>Advances; returns false when the scene is over.</summary>
        public bool Next()
        {
            if (!Done) _index++;
            return !Done;
        }

        public void Skip() => _index = _lines.Count;
    }
}
