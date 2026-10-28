using System;
using System.Threading.Tasks;
using Lumo.Core;

namespace Lumo.Services
{
    /// <summary>
    /// Sends each profile's pending scores in order when the device is online (docs/06). A score leaves the queue
    /// once the server accepts or rejects it; a network failure stops the run and backs off exponentially.
    /// </summary>
    public sealed class SyncQueue
    {
        public const int MaxBackoffSeconds = 300;

        readonly ISaveService _save;
        readonly ILeaderboardService _board;
        readonly IConnectivity _net;
        readonly Func<ProfileData, string> _playerId;
        bool _running;

        public SyncQueue(ISaveService save, ILeaderboardService board, IConnectivity net, Func<ProfileData, string> playerId)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _board = board ?? throw new ArgumentNullException(nameof(board));
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _playerId = playerId ?? throw new ArgumentNullException(nameof(playerId));
            _net.Changed += online =>
            {
                if (online) _ = Flush();
            };
        }

        /// <summary>Seconds to wait before the next try after <paramref name="attempts"/> failures: 2, 4, 8 … 300.</summary>
        public static int BackoffSeconds(int attempts) =>
            attempts <= 0 ? 0 : (int)Math.Min(MaxBackoffSeconds, 1L << Math.Min(attempts, 20));

        /// <summary>Sends what it can. Returns how many scores left the queue.</summary>
        public async Task<int> Flush()
        {
            if (_running || !_net.IsOnline) return 0;
            _running = true;
            int done = 0;
            try
            {
                var save = _save.Load();
                foreach (var profile in save.Profiles)
                {
                    while (profile.PendingScores.Count > 0)
                    {
                        var score = profile.PendingScores[0];
                        SubmitResult result;
                        try
                        {
                            result = await _board.Submit(_playerId(profile), score);
                        }
                        catch (Exception)
                        {
                            result = new SubmitResult(SubmitStatus.RetryLater);
                        }

                        if (result.Status == SubmitStatus.RetryLater)
                        {
                            score.Attempts++;
                            _save.Save(save);
                            return done;
                        }

                        profile.PendingScores.RemoveAt(0);
                        done++;
                        _save.Save(save);
                    }
                }
                return done;
            }
            finally
            {
                _running = false;
            }
        }
    }

    /// <summary>
    /// Forwards events only while the active profile may be measured: 13+ with consent (docs/10).
    /// A child profile sends nothing at all, not even an "opted out" event.
    /// </summary>
    public sealed class GatedAnalytics : IAnalytics
    {
        readonly IAnalytics _inner;
        readonly Func<ProfileData> _profile;
        readonly Func<bool> _consent;

        public GatedAnalytics(IAnalytics inner, Func<ProfileData> profile, Func<bool> consent)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            _consent = consent ?? throw new ArgumentNullException(nameof(consent));
        }

        public bool Enabled
        {
            get
            {
                var p = _profile();
                return p != null && AgeGate.AnalyticsAllowed(p.AgeBand, _consent());
            }
        }

        public void Log(string evt, params (string key, object value)[] parameters)
        {
            if (Enabled) _inner.Log(evt, parameters);
        }
    }
}
