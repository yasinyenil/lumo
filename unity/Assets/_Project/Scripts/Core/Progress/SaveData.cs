using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>Age band from the first-launch age gate. The birth year itself is never stored (docs/10).</summary>
    public enum AgeBand
    {
        Unknown,
        Under13,
        ThirteenPlus,
    }

    /// <summary>
    /// The three difficulty modes (docs/04 "Zorluk katmanları"). Saved by name, so the order here is free.
    /// Explore is "Hikâye": hidden counter, unlimited hints that come by themselves, no gates.
    /// Adventure is "Macera": the standard game, stars and a move counter, free hints on request.
    /// Master is "Usta": stars that open islands, paid hints after the first, leaderboard, Usta Adaları.
    /// </summary>
    public enum PlayMode
    {
        Explore,
        Master,
        Adventure,
    }

    /// <summary>One profile's best result on one level.</summary>
    public sealed class LevelRecord
    {
        public bool Solved { get; set; }

        /// <summary>Master-mode stars, 0 when only solved in Explore mode.</summary>
        public int Stars { get; set; }

        /// <summary>Best Master-mode result; -1 when there is none.</summary>
        public int BestMoves { get; set; } = -1;
        public int BestTimeMs { get; set; } = -1;

        /// <summary>Level version the best result belongs to; a new version resets the best (docs/06).</summary>
        public int Version { get; set; }

        /// <summary>Skipped with one of the island's skip rights; opens the next level without solving.</summary>
        public bool Skipped { get; set; }

        public bool ThreeStarRewarded { get; set; }

        /// <summary>Solved at least once without asking for a hint (ACH_NO_HINT).</summary>
        public bool NoHint { get; set; }

        /// <summary>The level's spark has been collected (docs/04 "Kıvılcım").</summary>
        public bool Spark { get; set; }
    }

    /// <summary>One day's "Günlük Işık" result; the key in ProfileData.Dailies is the date ("2026-10-30").</summary>
    public sealed class DailyRecord
    {
        /// <summary>Fewest moves that day.</summary>
        public int Moves { get; set; }
        public int TimeMs { get; set; }

        /// <summary>Stars in Macera and Usta; 0 when solved in Hikâye mode.</summary>
        public int Stars { get; set; }
    }

    /// <summary>A score waiting for the network, sent by the SyncQueue in order.</summary>
    public sealed class PendingScore
    {
        public string LevelId { get; set; } = "";
        public int Version { get; set; }
        public int Moves { get; set; }
        public int TimeMs { get; set; }

        /// <summary>The moves themselves, so the server can replay them (docs/07 anti-cheat).</summary>
        public List<Move> Solution { get; set; } = new List<Move>();

        public int Attempts { get; set; }
    }

    public sealed class ProfileData
    {
        public string Id { get; set; } = "";

        /// <summary>Generated nickname key; players never type a name (docs/10).</summary>
        public string Nickname { get; set; } = "";

        public AgeBand AgeBand { get; set; }
        public PlayMode Mode { get; set; }
        public string Costume { get; set; } = "default";

        /// <summary>Costumes bought (Wardrobe); the default one is always owned.</summary>
        public HashSet<string> Costumes { get; } = new HashSet<string>();

        /// <summary>Shore decorations bought with dust; island keepsakes come from progress (Shore).</summary>
        public HashSet<string> ShoreItems { get; } = new HashSet<string>();

        /// <summary>What stands in each of the shore's spots, "" where empty (Shore.Slots long once used).</summary>
        public List<string> ShoreLayout { get; } = new List<string>();

        /// <summary>Atölye designs (Workshop), at most one per slot, ids "W-1".."W-6".</summary>
        public List<LevelData> Workshop { get; } = new List<LevelData>();

        /// <summary>Crystal dust as last known locally. The server ledger is authoritative once online (docs/06).</summary>
        public int Dust { get; set; }

        public Dictionary<string, LevelRecord> Levels { get; } = new Dictionary<string, LevelRecord>();

        /// <summary>Daily puzzles solved, by date (DailyPuzzle.Key).</summary>
        public Dictionary<string, DailyRecord> Dailies { get; } = new Dictionary<string, DailyRecord>();
        public HashSet<string> Achievements { get; } = new HashSet<string>();

        /// <summary>Story scenes already shown (by line prefix, e.g. "DLG_02_ROTOR"); each plays once per profile.</summary>
        public HashSet<string> SeenScenes { get; } = new HashSet<string>();
        public List<PendingScore> PendingScores { get; } = new List<PendingScore>();

        public LevelRecord Record(string levelId)
        {
            if (!Levels.TryGetValue(levelId, out var r)) Levels[levelId] = r = new LevelRecord();
            return r;
        }
    }

    public sealed class Settings
    {
        public bool Sound { get; set; } = true;
        public bool Music { get; set; } = true;
        public bool ReducedMotion { get; set; }
        public bool Haptics { get; set; } = true;

        /// <summary>Color correction (docs/08): 0 none, 1 protan, 2 deutan, 3 tritan.</summary>
        public int ColorVision { get; set; }

        /// <summary>Text size step: 0 normal, 1 large, 2 extra large (docs/08).</summary>
        public int TextScale { get; set; }

        public string Language { get; set; } = "tr";
    }

    /// <summary>Everything one device keeps between launches. See docs/06 "Kayıt ve senkronizasyon".</summary>
    public sealed class SaveData
    {
        public const int CurrentSchemaVersion = 1;

        public int SchemaVersion { get; set; } = CurrentSchemaVersion;
        public List<ProfileData> Profiles { get; } = new List<ProfileData>();
        public string ActiveProfileId { get; set; } = "";
        public Settings Settings { get; set; } = new Settings();

        /// <summary>The "Tüm Adalar" purchase, as last confirmed by the store (docs/11).</summary>
        public bool AllIslands { get; set; }

        public ProfileData ActiveProfile
        {
            get
            {
                foreach (var p in Profiles)
                    if (p.Id == ActiveProfileId) return p;
                return Profiles.Count > 0 ? Profiles[0] : null;
            }
        }
    }
}
