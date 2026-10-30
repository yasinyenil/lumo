using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Lumo.Core;

namespace Lumo.Services
{
    /// <summary>Local save; the Firebase implementation also merges the cloud copy (docs/06).</summary>
    public interface ISaveService
    {
        SaveData Load();
        void Save(SaveData data);
        event Action<SaveData> RemoteMerged;
    }

    public interface IConnectivity
    {
        bool IsOnline { get; }
        event Action<bool> Changed;
    }

    public interface IAnalytics
    {
        void Log(string evt, params (string key, object value)[] parameters);
    }

    public interface IRemoteConfig
    {
        T Get<T>(string key, T fallback);
    }

    public enum SubmitStatus
    {
        /// <summary>The server replayed the moves and stored the score.</summary>
        Accepted,
        /// <summary>The server refused it for good (bad replay, old level version); do not send it again.</summary>
        Rejected,
        /// <summary>Could not reach the server; keep it and try later.</summary>
        RetryLater,
    }

    public readonly struct SubmitResult
    {
        public readonly SubmitStatus Status;

        /// <summary>World rank after an accepted submit, 0 when unknown.</summary>
        public readonly int Rank;

        public SubmitResult(SubmitStatus status, int rank = 0)
        {
            Status = status;
            Rank = rank;
        }
    }

    public readonly struct LeaderboardEntry
    {
        public readonly string Nickname;
        public readonly long Score;
        public readonly int Rank;

        public LeaderboardEntry(string nickname, long score, int rank)
        {
            Nickname = nickname;
            Score = score;
            Rank = rank;
        }
    }

    public interface ILeaderboardService
    {
        Task<SubmitResult> Submit(string playerId, PendingScore score);
        Task<IReadOnlyList<LeaderboardEntry>> Top(string boardId, int count);
    }

    public interface IAuthService
    {
        string PlayerId { get; }
        bool IsLinked { get; }
        Task SignInAnonymously();
    }

    /// <summary>Remote Config keys with their offline defaults (docs/07).</summary>
    public static class ConfigKeys
    {
        /// <summary>Age at which a player stops counting as a child; some EU countries use up to 16 (docs/10).</summary>
        public const string ConsentAge = "consent_age";
        public const int ConsentAgeDefault = AgeGate.DefaultConsentAge;

        /// <summary>Seconds before the Explore mode hint pops up by itself (docs/04).</summary>
        public const string AutoHintSeconds = "auto_hint_seconds";
        public const int AutoHintSecondsDefault = 20;

        /// <summary>
        /// Master switch for the online features (daily puzzle, weekly, duel, leaderboard, cloud save). Off in v2:
        /// the first release is fully offline and the code waits behind this flag (docs/07, decision 2026-10-28).
        /// </summary>
        public const string OnlineEnabled = "online_enabled";
        public const bool OnlineEnabledDefault = false;

        /// <summary>
        /// The store (docs/11) is built and sells "Tüm Adalar". Off in v2: there is no store yet, so islands 3–7 are
        /// open to everyone rather than locked behind a purchase nobody can make (decision 2026-10-30).
        /// </summary>
        public const string StoreEnabled = "store_enabled";
        public const bool StoreEnabledDefault = false;
    }

    /// <summary>
    /// Plain registry set up by the Bootstrap scene (docs/06). Tests and the offline build register their own.
    /// </summary>
    public static class ServiceLocator
    {
        static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class =>
            Services[typeof(T)] = service ?? throw new ArgumentNullException(nameof(service));

        public static T Get<T>() where T : class =>
            Services.TryGetValue(typeof(T), out var s) ? (T)s : throw new InvalidOperationException($"{typeof(T).Name} is not registered");

        public static bool TryGet<T>(out T service) where T : class
        {
            service = Services.TryGetValue(typeof(T), out var s) ? (T)s : null;
            return service != null;
        }

        public static void Clear() => Services.Clear();
    }
}
