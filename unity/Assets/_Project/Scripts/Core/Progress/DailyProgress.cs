using System;
using System.Collections.Generic;

namespace Lumo.Core
{
    /// <summary>
    /// Rules of "Günlük Işık" for a profile (docs/04 "Günlük Bulmaca", "Ekonomi"): when it opens, recording a solve,
    /// the day streak, crystal dust (once per day) and the seven-day achievement. Dates are the device's calendar days;
    /// the caller passes "today", so nothing here reads the clock.
    /// </summary>
    public static class DailyProgress
    {
        public const string AchDaily7 = "ACH_DAILY_7";
        public const int StreakForAchievement = 7;

        /// <summary>Opens with <see cref="DailyPuzzle.UnlockLevel"/> solved or skipped (the player knows turning mirrors).</summary>
        public static bool IsUnlocked(ProfileData profile) =>
            profile != null && profile.Levels.TryGetValue(DailyPuzzle.UnlockLevel, out var r) && (r.Solved || r.Skipped);

        public static bool IsDone(ProfileData profile, DateTime day) => profile.Dailies.ContainsKey(DailyPuzzle.Key(day));

        /// <summary>
        /// Days in a row up to today. Today not solved yet does not break it: the streak then counts up to yesterday,
        /// so the number on the map never drops in the morning.
        /// </summary>
        public static int Streak(ProfileData profile, DateTime today)
        {
            var day = today.Date;
            if (!IsDone(profile, day)) day = day.AddDays(-1);
            int n = 0;
            while (IsDone(profile, day))
            {
                n++;
                day = day.AddDays(-1);
            }
            return n;
        }

        /// <summary>The last seven days, oldest first, ending today: true where the daily was solved.</summary>
        public static bool[] Week(ProfileData profile, DateTime today)
        {
            var week = new bool[7];
            for (int i = 0; i < 7; i++) week[i] = IsDone(profile, today.Date.AddDays(i - 6));
            return week;
        }

        /// <summary>Records a solved daily (the level's own date, even if the clock passed midnight meanwhile).</summary>
        public static LevelOutcome Complete(ProfileData profile, LevelData level, IReadOnlyList<Move> solution, int timeMs)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (!DailyPuzzle.TryParseId(level?.Id, out var day)) throw new ArgumentException("Not a daily puzzle: " + level?.Id);

            var outcome = new LevelOutcome();
            string key = DailyPuzzle.Key(day);
            int moves = solution.Count;
            if (profile.Mode != PlayMode.Explore && level.Par >= 0)
                outcome.Stars = Scoring.Stars(moves, level.Par, level.EffectiveSlack(level.Par));

            if (!profile.Dailies.TryGetValue(key, out var record))
            {
                profile.Dailies[key] = record = new DailyRecord { Moves = moves, TimeMs = timeMs, Stars = outcome.Stars };
                outcome.FirstSolve = true;
                outcome.NewBest = true;
                outcome.DustEarned = Progression.DustDaily;
            }
            else if (moves < record.Moves || (moves == record.Moves && timeMs < record.TimeMs))
            {
                record.Moves = moves;
                record.TimeMs = timeMs;
                outcome.NewBest = true;
            }
            record.Stars = Math.Max(record.Stars, outcome.Stars);

            profile.Dust += outcome.DustEarned;
            if (Streak(profile, day) >= StreakForAchievement && profile.Achievements.Add(AchDaily7))
                outcome.NewAchievements.Add(AchDaily7);
            return outcome;
        }
    }
}
