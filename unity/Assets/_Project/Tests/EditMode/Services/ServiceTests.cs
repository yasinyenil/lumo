using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Lumo.Core;
using Lumo.Services;
using Lumo.Services.Offline;
using NUnit.Framework;

namespace Lumo.Services.Tests
{
    public class FileSaveServiceTests
    {
        string _dir;

        [SetUp]
        public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "lumo-save-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
        }

        static SaveData WithDust(int dust)
        {
            var save = new SaveData { ActiveProfileId = "p" };
            save.Profiles.Add(new ProfileData { Id = "p", Dust = dust });
            return save;
        }

        [Test]
        public void MissingSaveGivesFreshData()
        {
            var save = new FileSaveService(_dir).Load();

            Assert.IsEmpty(save.Profiles);
        }

        [Test]
        public void SaveThenLoad()
        {
            var svc = new FileSaveService(_dir);
            svc.Save(WithDust(42));

            Assert.AreEqual(42, new FileSaveService(_dir).Load().ActiveProfile.Dust);
            Assert.IsFalse(File.Exists(Path.Combine(_dir, FileSaveService.FileName + ".tmp")));
        }

        [Test]
        public void CorruptSaveFallsBackToTheLastGoodOne()
        {
            var svc = new FileSaveService(_dir);
            svc.Save(WithDust(10));
            svc.Save(WithDust(20));
            File.WriteAllText(Path.Combine(_dir, FileSaveService.FileName), "{ broken");

            var save = svc.Load();

            Assert.AreEqual(10, save.ActiveProfile.Dust);
            Assert.IsTrue(svc.RecoveredFromBackup);
        }

        [Test]
        public void BothBrokenGivesFreshDataInsteadOfThrowing()
        {
            var svc = new FileSaveService(_dir);
            File.WriteAllText(Path.Combine(_dir, FileSaveService.FileName), "x");
            File.WriteAllText(Path.Combine(_dir, FileSaveService.BackupName), "y");

            Assert.IsEmpty(svc.Load().Profiles);
        }
    }

    public class SyncQueueTests
    {
        sealed class FakeNet : IConnectivity
        {
            public bool IsOnline { get; set; }
            public event Action<bool> Changed;
            public void Set(bool online)
            {
                IsOnline = online;
                Changed?.Invoke(online);
            }
        }

        sealed class FakeBoard : ILeaderboardService
        {
            public readonly Queue<SubmitStatus> Answers = new Queue<SubmitStatus>();
            public readonly List<string> Sent = new List<string>();
            public bool Throw;

            public Task<SubmitResult> Submit(string playerId, PendingScore score)
            {
                if (Throw) throw new IOException("no route");
                Sent.Add(playerId + ":" + score.LevelId);
                return Task.FromResult(new SubmitResult(Answers.Count > 0 ? Answers.Dequeue() : SubmitStatus.Accepted));
            }

            public Task<IReadOnlyList<LeaderboardEntry>> Top(string boardId, int count) =>
                Task.FromResult<IReadOnlyList<LeaderboardEntry>>(Array.Empty<LeaderboardEntry>());
        }

        static MemorySaveService SaveWithScores(params string[] levels)
        {
            var save = new SaveData { ActiveProfileId = "p" };
            var p = new ProfileData { Id = "p" };
            foreach (var id in levels) p.PendingScores.Add(new PendingScore { LevelId = id, Moves = 3 });
            save.Profiles.Add(p);
            var svc = new MemorySaveService();
            svc.Save(save);
            return svc;
        }

        [Test]
        public void OfflineSendsNothing()
        {
            var save = SaveWithScores("01-01");
            var board = new FakeBoard();
            var q = new SyncQueue(save, board, new FakeNet(), p => "uid");

            Assert.AreEqual(0, q.Flush().GetAwaiter().GetResult());
            Assert.IsEmpty(board.Sent);
        }

        [Test]
        public void SendsInOrderAndClearsAcceptedAndRejected()
        {
            var save = SaveWithScores("01-01", "01-02", "01-03");
            var board = new FakeBoard();
            board.Answers.Enqueue(SubmitStatus.Accepted);
            board.Answers.Enqueue(SubmitStatus.Rejected);
            var q = new SyncQueue(save, board, new FakeNet { IsOnline = true }, p => "uid-" + p.Id);

            Assert.AreEqual(3, q.Flush().GetAwaiter().GetResult());

            CollectionAssert.AreEqual(new[] { "uid-p:01-01", "uid-p:01-02", "uid-p:01-03" }, board.Sent);
            Assert.IsEmpty(save.Load().ActiveProfile.PendingScores);
        }

        [Test]
        public void NetworkFailureKeepsTheScoreAndCountsTheAttempt()
        {
            var save = SaveWithScores("01-01", "01-02");
            var board = new FakeBoard { Throw = true };
            var q = new SyncQueue(save, board, new FakeNet { IsOnline = true }, p => "uid");

            Assert.AreEqual(0, q.Flush().GetAwaiter().GetResult());

            var pending = save.Load().ActiveProfile.PendingScores;
            Assert.AreEqual(2, pending.Count);
            Assert.AreEqual(1, pending[0].Attempts);
        }

        [Test]
        public void RetryLaterStopsTheRun()
        {
            var save = SaveWithScores("01-01", "01-02");
            var board = new FakeBoard();
            board.Answers.Enqueue(SubmitStatus.RetryLater);
            var q = new SyncQueue(save, board, new FakeNet { IsOnline = true }, p => "uid");

            q.Flush().GetAwaiter().GetResult();

            Assert.AreEqual(1, board.Sent.Count);
            Assert.AreEqual(2, save.Load().ActiveProfile.PendingScores.Count);
        }

        [Test]
        public void ComingOnlineFlushes()
        {
            var save = SaveWithScores("01-01");
            var board = new FakeBoard();
            var net = new FakeNet();
            var q = new SyncQueue(save, board, net, p => "uid");

            net.Set(true);

            Assert.AreEqual(1, board.Sent.Count);
            Assert.IsEmpty(save.Load().ActiveProfile.PendingScores);
            GC.KeepAlive(q);
        }

        [TestCase(0, 0)]
        [TestCase(1, 2)]
        [TestCase(3, 8)]
        [TestCase(8, 256)]
        [TestCase(9, 300)]
        [TestCase(100, 300)]
        public void Backoff(int attempts, int seconds)
        {
            Assert.AreEqual(seconds, SyncQueue.BackoffSeconds(attempts));
        }

        [Test]
        public void OfflineLeaderboardAlwaysAsksToRetry()
        {
            var r = new OfflineLeaderboardService().Submit("uid", new PendingScore()).GetAwaiter().GetResult();

            Assert.AreEqual(SubmitStatus.RetryLater, r.Status);
        }
    }

    public class GatedAnalyticsTests
    {
        sealed class Recorder : IAnalytics
        {
            public readonly List<string> Events = new List<string>();
            public void Log(string evt, params (string key, object value)[] parameters) => Events.Add(evt);
        }

        [TestCase(AgeBand.Under13, true, false)]
        [TestCase(AgeBand.Unknown, true, false)]
        [TestCase(AgeBand.ThirteenPlus, false, false)]
        [TestCase(AgeBand.ThirteenPlus, true, true)]
        public void OnlyAdultsWithConsentAreMeasured(AgeBand band, bool consent, bool sent)
        {
            var rec = new Recorder();
            var analytics = new GatedAnalytics(rec, () => new ProfileData { AgeBand = band }, () => consent);

            analytics.Log("level_complete", ("level", "01-01"));

            Assert.AreEqual(sent ? 1 : 0, rec.Events.Count);
        }

        [Test]
        public void NoProfileMeansNoEvents()
        {
            var rec = new Recorder();
            new GatedAnalytics(rec, () => null, () => true).Log("app_open");

            Assert.IsEmpty(rec.Events);
        }
    }

    public class ServiceLocatorTests
    {
        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void RegisterAndGet()
        {
            var net = new OfflineConnectivity();
            ServiceLocator.Register<IConnectivity>(net);

            Assert.AreSame(net, ServiceLocator.Get<IConnectivity>());
            Assert.IsFalse(ServiceLocator.TryGet<IAnalytics>(out _));
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.Get<IAnalytics>());
        }

        [Test]
        public void RemoteConfigDefaults()
        {
            var rc = new DefaultRemoteConfig();

            Assert.AreEqual(13, rc.Get(ConfigKeys.ConsentAge, 0));
            Assert.AreEqual(20, rc.Get(ConfigKeys.AutoHintSeconds, 0));
            rc.Set(ConfigKeys.ConsentAge, 16);
            Assert.AreEqual(16, rc.Get(ConfigKeys.ConsentAge, 0));
            Assert.AreEqual("x", rc.Get("missing", "x"));
        }
    }
}
