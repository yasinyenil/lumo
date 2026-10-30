using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>What finishing a level changed for the profile.</summary>
    public sealed class LevelOutcome
    {
        /// <summary>Stars for this run in Macera and Usta; 0 in Hikâye (the screen shows 3, docs/04).</summary>
        public int Stars { get; internal set; }

        public bool FirstSolve { get; internal set; }

        /// <summary>A better Master-mode result than any before on this level version.</summary>
        public bool NewBest { get; internal set; }

        public int DustEarned { get; internal set; }

        /// <summary>The level's spark was lit during this attempt (the dust only comes the first time).</summary>
        public bool Spark { get; internal set; }

        /// <summary>A leaderboard submission was queued for the SyncQueue.</summary>
        public bool ScoreQueued { get; internal set; }

        public List<string> NewAchievements { get; } = new List<string>();
    }

    /// <summary>Progress rules: stars, crystal dust, gates and skips (docs/04 "Ekonomi", "İlerleme ve kilitler").</summary>
    public static class Progression
    {
        public const int IslandCount = 7;
        public const int LevelsPerIsland = 15;
        public const int FreeIslands = 2;
        public const int SkipsPerIsland = 2;
        public const int MasterLevelsPerIsland = 5;

        /// <summary>Gece Bulmacaları: on Sisli's island, after the finale, for every mode (docs/04).</summary>
        public const int NightLevels = 8;
        public const int NightIsland = 6;

        public const int DustFirstSolve = 10;
        public const int DustThreeStars = 5;
        public const int DustDaily = 20;
        public const int DustWeekly = 50;
        public const int DustHint = 15;

        /// <summary>A level's spark, the first time it is collected (docs/04 "Kıvılcım").</summary>
        public const int DustSpark = 5;

        public const string AchFirstLight = "ACH_FIRST_LIGHT";
        public const string AchMirrorMaster = "ACH_MIRROR_MASTER";
        public const string AchFinale = "ACH_FINALE";

        public static string LevelId(int island, int number) => $"{island:00}-{number:00}";

        /// <summary>Island and number of a story level id ("03-07"); false for Master levels ("03-M2") and others.</summary>
        public static bool TryParseLevelId(string id, out int island, out int number)
        {
            island = number = 0;
            if (id == null || id.Length != 5 || id[2] != '-') return false;
            return int.TryParse(id.Substring(0, 2), out island) && int.TryParse(id.Substring(3, 2), out number) &&
                island >= 1 && island <= IslandCount && number >= 1 && number <= LevelsPerIsland;
        }

        public static string MasterLevelId(int island, int number) => $"{island:00}-M{number}";

        public static string NightLevelId(int number) => $"{NightIsland:00}-N{number}";

        /// <summary>The number of a night level id ("06-N3").</summary>
        public static bool TryParseNightId(string id, out int number)
        {
            number = 0;
            return id != null && id.Length == 5 && id.StartsWith($"{NightIsland:00}-N", StringComparison.Ordinal) &&
                int.TryParse(id.Substring(4, 1), out number) && number >= 1 && number <= NightLevels;
        }

        /// <summary>The night opens once the finale is solved (the new twilight balance, docs/02).</summary>
        public static bool NightOpen(ProfileData profile) => IsSolved(profile, LevelId(IslandCount, LevelsPerIsland));

        /// <summary>Island and number of a Master level id ("03-M2").</summary>
        public static bool TryParseMasterId(string id, out int island, out int number)
        {
            island = number = 0;
            if (id == null || id.Length != 5 || id[2] != '-' || id[3] != 'M') return false;
            return int.TryParse(id.Substring(0, 2), out island) && int.TryParse(id.Substring(4, 1), out number) &&
                island >= 1 && island <= IslandCount && number >= 1 && number <= MasterLevelsPerIsland;
        }

        /// <summary>
        /// A solved Atölye design: stars for the screen, nothing recorded, no dust (a sandbox, docs/04 "Seviye Editörü").
        /// </summary>
        public static LevelOutcome Preview(ProfileData profile, LevelData level, int moves)
        {
            var outcome = new LevelOutcome();
            if (profile.Mode != PlayMode.Explore && level.Par >= 0)
                outcome.Stars = Scoring.Stars(moves, level.Par, level.EffectiveSlack(level.Par));
            return outcome;
        }

        /// <summary>Records a solved level. <paramref name="solution"/> is the move list the player made.</summary>
        /// <param name="hintsUsed">Hints asked for on the way; a solve without any counts towards ACH_NO_HINT.</param>
        /// <param name="sparkSeen">The beam crossed the level's spark at some point of this attempt.</param>
        public static LevelOutcome Complete(ProfileData profile, LevelData level, IReadOnlyList<Move> solution, int timeMs, int hintsUsed = 0,
            bool sparkSeen = false)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (level == null) throw new ArgumentNullException(nameof(level));

            var outcome = new LevelOutcome();
            var record = profile.Record(level.Id);
            int moves = solution.Count;

            if (!record.Solved)
            {
                outcome.FirstSolve = true;
                outcome.DustEarned += DustFirstSolve;
            }
            record.Solved = true;
            record.Skipped = false;
            if (hintsUsed == 0) record.NoHint = true;
            if (sparkSeen && level.HasSpark)
            {
                outcome.Spark = true;
                if (!record.Spark)
                {
                    record.Spark = true;
                    outcome.DustEarned += DustSpark;
                }
            }

            if (profile.Mode != PlayMode.Explore && level.Par >= 0)
            {
                if (record.Version != level.Version)
                {
                    record.Version = level.Version;
                    record.BestMoves = -1;
                    record.BestTimeMs = -1;
                }

                outcome.Stars = Scoring.Stars(moves, level.Par, level.EffectiveSlack(level.Par));
                record.Stars = Math.Max(record.Stars, outcome.Stars);

                if (record.BestMoves < 0 || moves < record.BestMoves || (moves == record.BestMoves && timeMs < record.BestTimeMs))
                {
                    record.BestMoves = moves;
                    record.BestTimeMs = timeMs;
                    outcome.NewBest = true;
                    // Only Usta results of story and Master levels go to the leaderboard (docs/04); night levels have none.
                    if (profile.Mode == PlayMode.Master && !TryParseNightId(level.Id, out _))
                    {
                        profile.PendingScores.Add(new PendingScore
                        {
                            LevelId = level.Id,
                            Version = level.Version,
                            Moves = moves,
                            TimeMs = timeMs,
                            Solution = new List<Move>(solution),
                        });
                        outcome.ScoreQueued = true;
                    }
                }

                if (outcome.Stars == 3 && !record.ThreeStarRewarded)
                {
                    record.ThreeStarRewarded = true;
                    outcome.DustEarned += DustThreeStars;
                }
            }

            profile.Dust += outcome.DustEarned;
            outcome.NewAchievements.AddRange(Achievements.Update(profile));
            return outcome;
        }

        public static int TotalStars(ProfileData profile)
        {
            int stars = 0;
            foreach (var r in profile.Levels.Values) stars += r.Stars;
            return stars;
        }

        public static int IslandStars(ProfileData profile, int island)
        {
            int stars = 0;
            for (int n = 1; n <= LevelsPerIsland; n++)
                if (profile.Levels.TryGetValue(LevelId(island, n), out var r)) stars += r.Stars;
            return stars;
        }

        /// <summary>Stars a Master profile needs to open an island: an average of one star per earlier level.</summary>
        public static int GateStars(int island) => LevelsPerIsland * (island - 1);

        /// <summary>
        /// Island 1 is always open. Later islands need the previous island's last level solved, the purchase for
        /// islands past the free ones, and in Usta mode the star gate. Hikâye and Macera have no star gate (docs/04).
        /// </summary>
        public static bool IsIslandOpen(ProfileData profile, bool allIslands, int island)
        {
            if (island < 1 || island > IslandCount) return false;
            if (island == 1) return true;
            if (island > FreeIslands && !allIslands) return false;
            if (!IsSolved(profile, LevelId(island - 1, LevelsPerIsland))) return false;
            return profile.Mode != PlayMode.Master || TotalStars(profile) >= GateStars(island);
        }

        /// <summary>
        /// Story levels open one after another inside an open island. Master levels ("Usta Adaları") open only in
        /// Master mode after the finale, one after another per island (docs/04 "Zorluk katmanları").
        /// </summary>
        public static bool IsLevelOpen(ProfileData profile, bool allIslands, string levelId)
        {
            if (TryParseNightId(levelId, out int night))
                return NightOpen(profile) && (night == 1 || IsSolved(profile, NightLevelId(night - 1)));

            if (TryParseMasterId(levelId, out int mIsland, out int mNumber))
            {
                if (profile.Mode != PlayMode.Master || !IsSolved(profile, LevelId(IslandCount, LevelsPerIsland))) return false;
                if (!IsIslandOpen(profile, allIslands, mIsland)) return false;
                return mNumber == 1 || IsSolved(profile, MasterLevelId(mIsland, mNumber - 1));
            }

            if (!TryParseLevelId(levelId, out int island, out int number)) return false;
            if (!IsIslandOpen(profile, allIslands, island)) return false;
            if (number == 1) return true;
            return profile.Levels.TryGetValue(LevelId(island, number - 1), out var prev) && (prev.Solved || prev.Skipped);
        }

        public static int SkipsLeft(ProfileData profile, int island)
        {
            int used = 0;
            for (int n = 1; n <= LevelsPerIsland; n++)
                if (profile.Levels.TryGetValue(LevelId(island, n), out var r) && r.Skipped) used++;
            return SkipsPerIsland - used;
        }

        /// <summary>A stuck player may skip an open, unsolved level, except an island's last one (docs/04).</summary>
        public static bool CanSkip(ProfileData profile, bool allIslands, string levelId)
        {
            if (!TryParseLevelId(levelId, out int island, out int number) || number == LevelsPerIsland) return false;
            if (!IsLevelOpen(profile, allIslands, levelId)) return false;
            if (profile.Levels.TryGetValue(levelId, out var r) && (r.Solved || r.Skipped)) return false;
            return SkipsLeft(profile, island) > 0;
        }

        /// <summary>Uses a skip right. Solving the level later gives the right back.</summary>
        public static bool Skip(ProfileData profile, bool allIslands, string levelId)
        {
            if (!CanSkip(profile, allIslands, levelId)) return false;
            profile.Record(levelId).Skipped = true;
            return true;
        }

        static bool IsSolved(ProfileData profile, string levelId) =>
            profile.Levels.TryGetValue(levelId, out var r) && r.Solved;

        /// <summary>Spends dust on a Master-mode hint after the free one. False if the balance is too low.</summary>
        public static bool TrySpendForHint(ProfileData profile)
        {
            if (profile.Dust < DustHint) return false;
            profile.Dust -= DustHint;
            return true;
        }

        /// <summary>A new profile with the defaults its age band calls for.</summary>
        public static ProfileData NewProfile(string id, string nickname, AgeBand band) => new ProfileData
        {
            Id = id,
            Nickname = nickname,
            AgeBand = band,
            Mode = AgeGate.DefaultMode(band),
        };
    }
}
