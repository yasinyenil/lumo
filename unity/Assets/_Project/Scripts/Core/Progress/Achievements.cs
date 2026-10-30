using System;
using System.Collections.Generic;
using System.Globalization;

namespace Lumo.Core
{
    public enum AchievementGroup { Story, Stars, Master, Daily, Collection }

    public sealed class AchievementInfo
    {
        public string Id { get; }
        public AchievementGroup Group { get; }
        internal Func<ProfileData, bool> Earned { get; }

        internal AchievementInfo(string id, AchievementGroup group, Func<ProfileData, bool> earned)
        {
            Id = id;
            Group = group;
            Earned = earned;
        }

        public string NameKey => $"UI_{Id}";
        public string DescriptionKey => $"UI_{Id}_DESC";
    }

    /// <summary>
    /// The sticker album (docs/04 "Başarımlar"): every achievement is a condition on the profile, checked after
    /// anything that can change it (a level, a daily, a purchase, a shore change). Because they read the saved state
    /// rather than single events, nothing is missed if a check runs late, and an old save earns what it already deserves.
    /// Online-only ones (the duel) wait until online opens.
    /// </summary>
    public static class Achievements
    {
        public static readonly AchievementInfo[] All = Build();

        static AchievementInfo[] Build()
        {
            var list = new List<AchievementInfo>
            {
                new AchievementInfo(Progression.AchFirstLight, AchievementGroup.Story, p => Solved(p, Progression.LevelId(1, 1))),
            };
            for (int i = 1; i <= Progression.IslandCount; i++)
            {
                int island = i;
                list.Add(new AchievementInfo($"ACH_ISLAND_{island}", AchievementGroup.Story, p => Shore.IslandRestored(p, island)));
            }
            list.Add(new AchievementInfo(Progression.AchFinale, AchievementGroup.Story,
                p => Solved(p, Progression.LevelId(Progression.IslandCount, Progression.LevelsPerIsland))));
            list.Add(new AchievementInfo(AchNoHint, AchievementGroup.Story, IslandWithoutHints));

            list.Add(new AchievementInfo(Progression.AchMirrorMaster, AchievementGroup.Stars,
                p => Progression.IslandStars(p, 1) >= Progression.LevelsPerIsland * 3));
            list.Add(new AchievementInfo("ACH_STARS_100", AchievementGroup.Stars, p => Progression.TotalStars(p) >= 100));
            list.Add(new AchievementInfo("ACH_STARS_300", AchievementGroup.Stars, p => Progression.TotalStars(p) >= 300));

            list.Add(new AchievementInfo("ACH_MASTER_FIRST", AchievementGroup.Master, p => MasterSolved(p) >= 1));
            list.Add(new AchievementInfo("ACH_MASTER_ALL", AchievementGroup.Master,
                p => MasterSolved(p) >= Progression.IslandCount * Progression.MasterLevelsPerIsland));

            list.Add(new AchievementInfo("ACH_NIGHT", AchievementGroup.Master, NightDone));
            list.Add(new AchievementInfo("ACH_SPARK_FIRST", AchievementGroup.Stars, p => Sparks(p) >= 1));
            list.Add(new AchievementInfo("ACH_SPARKS_20", AchievementGroup.Stars, p => Sparks(p) >= 20));

            list.Add(new AchievementInfo("ACH_DAILY_1", AchievementGroup.Daily, p => p.Dailies.Count >= 1));
            list.Add(new AchievementInfo(DailyProgress.AchDaily7, AchievementGroup.Daily, p => LongestDailyRun(p) >= DailyProgress.StreakForAchievement));
            list.Add(new AchievementInfo("ACH_DAILY_30", AchievementGroup.Daily, p => p.Dailies.Count >= 30));

            list.Add(new AchievementInfo("ACH_DUST_500", AchievementGroup.Collection, p => p.Dust >= 500));
            list.Add(new AchievementInfo("ACH_COSTUME", AchievementGroup.Collection, p => p.Costumes.Count >= 1));
            list.Add(new AchievementInfo("ACH_WARDROBE", AchievementGroup.Collection, AllDustCostumes));
            list.Add(new AchievementInfo("ACH_SHORE_FULL", AchievementGroup.Collection, ShoreFull));
            list.Add(new AchievementInfo("ACH_KEEPSAKES", AchievementGroup.Collection, AllKeepsakesOnShore));
            return list.ToArray();
        }

        public const string AchNoHint = "ACH_NO_HINT";

        public static AchievementInfo Find(string id)
        {
            foreach (var a in All)
                if (a.Id == id) return a;
            return null;
        }

        /// <summary>Grants every achievement the profile now deserves and returns the new ones (empty when none).</summary>
        public static List<string> Update(ProfileData profile)
        {
            var granted = new List<string>();
            foreach (var a in All)
                if (!profile.Achievements.Contains(a.Id) && a.Earned(profile))
                {
                    profile.Achievements.Add(a.Id);
                    granted.Add(a.Id);
                }
            return granted;
        }

        public static int EarnedCount(ProfileData profile)
        {
            int n = 0;
            foreach (var a in All)
                if (profile.Achievements.Contains(a.Id)) n++;
            return n;
        }

        static bool Solved(ProfileData p, string id) => p.Levels.TryGetValue(id, out var r) && r.Solved;

        static bool NightDone(ProfileData p)
        {
            for (int n = 1; n <= Progression.NightLevels; n++)
                if (!Solved(p, Progression.NightLevelId(n))) return false;
            return true;
        }

        static int Sparks(ProfileData p)
        {
            int n = 0;
            foreach (var r in p.Levels.Values)
                if (r.Spark) n++;
            return n;
        }

        static int MasterSolved(ProfileData p)
        {
            int n = 0;
            foreach (var kv in p.Levels)
                if (kv.Value.Solved && Progression.TryParseMasterId(kv.Key, out _, out _)) n++;
            return n;
        }

        /// <summary>A whole island, all fifteen levels, solved at least once without a hint.</summary>
        static bool IslandWithoutHints(ProfileData p)
        {
            for (int island = 1; island <= Progression.IslandCount; island++)
            {
                bool all = true;
                for (int n = 1; n <= Progression.LevelsPerIsland && all; n++)
                    all = p.Levels.TryGetValue(Progression.LevelId(island, n), out var r) && r.Solved && r.NoHint;
                if (all) return true;
            }
            return false;
        }

        /// <summary>The longest run of consecutive days with a daily solved (any time, not only up to today).</summary>
        public static int LongestDailyRun(ProfileData p)
        {
            var days = new List<DateTime>();
            foreach (var key in p.Dailies.Keys)
                if (DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) days.Add(d);
            days.Sort();
            int best = 0, run = 0;
            for (int i = 0; i < days.Count; i++)
            {
                run = i > 0 && (days[i] - days[i - 1]).Days == 1 ? run + 1 : 1;
                best = Math.Max(best, run);
            }
            return best;
        }

        static bool AllDustCostumes(ProfileData p)
        {
            foreach (var c in Wardrobe.All)
                if (c.Source == CostumeSource.Dust && !p.Costumes.Contains(c.Id)) return false;
            return true;
        }

        static bool ShoreFull(ProfileData p)
        {
            foreach (var id in Shore.Layout(p))
                if (string.IsNullOrEmpty(id)) return false;
            return true;
        }

        static bool AllKeepsakesOnShore(ProfileData p)
        {
            var placed = new HashSet<string>(Shore.Layout(p));
            foreach (var item in Shore.All)
                if (item.Source == ShoreSource.Keepsake && !placed.Contains(item.Id)) return false;
            return true;
        }
    }
}
