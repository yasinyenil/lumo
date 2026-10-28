using System;

namespace Lumo.Core
{
    /// <summary>Stars and leaderboard score. See docs/04-oyun-tasarimi-gdd.md.</summary>
    public static class Scoring
    {
        public static int Stars(int moves, int par, int slack)
        {
            if (moves <= par) return 3;
            if (moves <= par + slack) return 2;
            return 1;
        }

        /// <summary>Lower is better: moves first, then time in centiseconds as a tie-breaker.</summary>
        public static long LeaderboardScore(int moves, int timeMs) =>
            moves * 100_000L + Math.Min(Math.Max(timeMs, 0) / 10, 99_999);
    }
}
