using System.Collections.Generic;
using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class ProgressionTests
    {
        static LevelData Level(string id, int par = 2, int version = 1)
        {
            var level = TestLevels.DocExample();
            level.Id = id;
            level.Par = par;
            level.Version = version;
            return level;
        }

        static List<Move> Moves(int n)
        {
            var list = new List<Move>();
            for (int i = 0; i < n; i++) list.Add(Move.Rotate(1));
            return list;
        }

        static ProfileData Master()
        {
            var p = Progression.NewProfile("p1", "NICK_01", AgeBand.ThirteenPlus);
            p.Mode = PlayMode.Master;
            return p;
        }

        static ProfileData Adventure() => Progression.NewProfile("p3", "NICK_03", AgeBand.ThirteenPlus);
        static ProfileData Child() => Progression.NewProfile("p2", "NICK_02", AgeBand.Under13);

        [Test]
        public void NewProfileModeFollowsAgeBand()
        {
            Assert.AreEqual(PlayMode.Adventure, Adventure().Mode, "grown-ups start in Macera");
            Assert.AreEqual(PlayMode.Explore, Child().Mode);
        }

        [Test]
        public void AdventureGivesStarsButSendsNoScore()
        {
            var p = Adventure();

            var outcome = Progression.Complete(p, Level("01-02"), Moves(4), 9000);

            Assert.Greater(outcome.Stars, 0);
            Assert.IsFalse(outcome.ScoreQueued);
            Assert.AreEqual(0, p.PendingScores.Count);
        }

        [Test]
        public void AdventureHasNoStarGate()
        {
            var p = Adventure();
            Progression.Complete(p, Level("01-15"), Moves(40), 9000);

            Assert.IsTrue(Progression.IsIslandOpen(p, false, 2));
        }

        [Test]
        public void ModesCycleStoryAdventureMaster()
        {
            Assert.AreEqual(PlayMode.Adventure, AgeGate.NextMode(PlayMode.Explore));
            Assert.AreEqual(PlayMode.Master, AgeGate.NextMode(PlayMode.Adventure));
            Assert.AreEqual(PlayMode.Explore, AgeGate.NextMode(PlayMode.Master));
        }

        [Test]
        public void FirstSolveGivesDustOnce()
        {
            var p = Master();

            var first = Progression.Complete(p, Level("01-02"), Moves(4), 9000);
            var again = Progression.Complete(p, Level("01-02"), Moves(4), 8000);

            Assert.IsTrue(first.FirstSolve);
            Assert.AreEqual(Progression.DustFirstSolve, first.DustEarned);
            Assert.IsFalse(again.FirstSolve);
            Assert.AreEqual(0, again.DustEarned);
            Assert.AreEqual(Progression.DustFirstSolve, p.Dust);
        }

        [Test]
        public void ThreeStarsAddBonusOnce()
        {
            var p = Master();

            var outcome = Progression.Complete(p, Level("01-02"), Moves(2), 5000);
            var again = Progression.Complete(p, Level("01-02"), Moves(2), 4000);

            Assert.AreEqual(3, outcome.Stars);
            Assert.AreEqual(Progression.DustFirstSolve + Progression.DustThreeStars, outcome.DustEarned);
            Assert.AreEqual(0, again.DustEarned);
        }

        [Test]
        public void BestKeepsFewerMovesThenFasterTime()
        {
            var p = Master();
            Progression.Complete(p, Level("01-02"), Moves(4), 9000);

            var slower = Progression.Complete(p, Level("01-02"), Moves(4), 9500);
            var faster = Progression.Complete(p, Level("01-02"), Moves(4), 7000);
            var fewer = Progression.Complete(p, Level("01-02"), Moves(3), 20000);

            Assert.IsFalse(slower.NewBest);
            Assert.IsTrue(faster.NewBest);
            Assert.IsTrue(fewer.NewBest);
            Assert.AreEqual(3, p.Levels["01-02"].BestMoves);
            Assert.AreEqual(20000, p.Levels["01-02"].BestTimeMs);
            Assert.AreEqual(3, p.PendingScores.Count, "first, faster and fewer were all queued");
            Assert.AreEqual(3, p.PendingScores[2].Solution.Count);
        }

        [Test]
        public void NewLevelVersionResetsBestButKeepsStars()
        {
            var p = Master();
            Progression.Complete(p, Level("01-02"), Moves(2), 5000);

            var outcome = Progression.Complete(p, Level("01-02", version: 2), Moves(5), 9000);

            Assert.IsTrue(outcome.NewBest);
            Assert.AreEqual(5, p.Levels["01-02"].BestMoves);
            Assert.AreEqual(2, p.Levels["01-02"].Version);
            Assert.AreEqual(3, p.Levels["01-02"].Stars);
        }

        [Test]
        public void ExploreModeRecordsSolveWithoutStarsOrScores()
        {
            var p = Child();

            var outcome = Progression.Complete(p, Level("01-02"), Moves(9), 60000);

            Assert.AreEqual(0, outcome.Stars);
            Assert.IsTrue(p.Levels["01-02"].Solved);
            Assert.AreEqual(0, p.Levels["01-02"].Stars);
            Assert.IsEmpty(p.PendingScores);
            Assert.AreEqual(Progression.DustFirstSolve, p.Dust);
        }

        [Test]
        public void LevelsOpenOneAfterAnother()
        {
            var p = Master();

            Assert.IsTrue(Progression.IsLevelOpen(p, false, "01-01"));
            Assert.IsFalse(Progression.IsLevelOpen(p, false, "01-02"));
            Progression.Complete(p, Level("01-01"), Moves(1), 1000);
            Assert.IsTrue(Progression.IsLevelOpen(p, false, "01-02"));
            Assert.IsFalse(Progression.IsLevelOpen(p, false, "01-M1"), "Master levels are not story levels");
        }

        [Test]
        public void TwoSkipsPerIslandAndNotTheLastLevel()
        {
            var p = Child();
            Progression.Complete(p, Level("01-01"), Moves(1), 1000);

            Assert.IsTrue(Progression.Skip(p, false, "01-02"));
            Assert.IsTrue(Progression.IsLevelOpen(p, false, "01-03"));
            Assert.IsTrue(Progression.Skip(p, false, "01-03"));
            Assert.AreEqual(0, Progression.SkipsLeft(p, 1));
            Assert.IsFalse(Progression.CanSkip(p, false, "01-04"));

            Progression.Complete(p, Level("01-02"), Moves(3), 1000);
            Assert.AreEqual(1, Progression.SkipsLeft(p, 1), "solving a skipped level gives the right back");

            for (int n = 4; n <= 14; n++) Progression.Complete(p, Level(Progression.LevelId(1, n)), Moves(3), 1000);
            Assert.IsFalse(Progression.CanSkip(p, false, "01-15"));
        }

        static ProfileData WithIslandSolved(ProfileData p, int island, int movesEach)
        {
            for (int n = 1; n <= Progression.LevelsPerIsland; n++)
                Progression.Complete(p, Level(Progression.LevelId(island, n)), Moves(movesEach), 1000);
            return p;
        }

        [Test]
        public void IslandGates()
        {
            var master = Master();
            Assert.IsTrue(Progression.IsIslandOpen(master, false, 1));
            Assert.IsFalse(Progression.IsIslandOpen(master, false, 2), "island 1 not finished");

            // Par 2, slack 1: three moves is 2 stars, so 30 stars after island 1; island 2 needs 15.
            WithIslandSolved(master, 1, 3);
            Assert.IsTrue(Progression.IsIslandOpen(master, false, 2));

            WithIslandSolved(master, 2, 9);
            Assert.AreEqual(45, Progression.TotalStars(master));
            Assert.IsFalse(Progression.IsIslandOpen(master, false, 3), "island 3 needs the purchase");
            Assert.IsTrue(Progression.IsIslandOpen(master, true, 3), "45 stars >= 30");
        }

        [Test]
        public void MasterStarGateCanHoldAnIslandBack()
        {
            // Every level solved at 1 star: 15 stars, island 3 needs 30 even with the purchase.
            var p = Master();
            WithIslandSolved(p, 1, 9);
            WithIslandSolved(p, 2, 9);

            Assert.AreEqual(30, Progression.TotalStars(p));
            p.Levels["01-01"].Stars = 0;
            Assert.IsFalse(Progression.IsIslandOpen(p, true, 3));

            p.Mode = PlayMode.Explore;
            Assert.IsTrue(Progression.IsIslandOpen(p, true, 3), "Explore mode has no star gate");
        }

        [Test]
        public void Achievements()
        {
            var p = Master();

            var first = Progression.Complete(p, Level("01-01"), Moves(1), 1000);
            CollectionAssert.Contains(first.NewAchievements, Progression.AchFirstLight);

            WithIslandSolved(p, 1, 2);
            CollectionAssert.Contains(p.Achievements, Progression.AchMirrorMaster);

            var finale = Progression.Complete(p, Level("07-15"), Moves(2), 1000);
            CollectionAssert.Contains(finale.NewAchievements, Progression.AchFinale);
            var again = Progression.Complete(p, Level("07-15"), Moves(2), 1000);
            Assert.IsEmpty(again.NewAchievements);
        }

        [Test]
        public void MasterLevelsOpenAfterTheFinaleInMasterMode()
        {
            var p = Master();
            for (int island = 1; island <= Progression.IslandCount; island++) WithIslandSolved(p, island, 2);

            Assert.IsTrue(Progression.IsLevelOpen(p, true, "03-M1"));
            Assert.IsFalse(Progression.IsLevelOpen(p, true, "03-M2"), "one after another");
            Progression.Complete(p, Level("03-M1", par: 9), Moves(9), 30000);
            Assert.IsTrue(Progression.IsLevelOpen(p, true, "03-M2"));
            Assert.IsFalse(Progression.IsLevelOpen(p, true, "03-M6"));
            Assert.IsFalse(Progression.CanSkip(p, true, "03-M2"), "no skips on Master levels");

            p.Mode = PlayMode.Explore;
            Assert.IsFalse(Progression.IsLevelOpen(p, true, "03-M1"), "Master islands are closed in Explore mode");
        }

        [Test]
        public void MasterLevelsWaitForTheFinale()
        {
            var p = Master();
            WithIslandSolved(p, 1, 2);

            Assert.IsFalse(Progression.IsLevelOpen(p, true, "01-M1"));
        }

        [Test]
        public void HintCostsDustInMasterMode()
        {
            var p = Master();
            Assert.IsFalse(Progression.TrySpendForHint(p));

            p.Dust = 20;
            Assert.IsTrue(Progression.TrySpendForHint(p));
            Assert.AreEqual(5, p.Dust);
        }
    }

    public class AgeGateTests
    {
        [TestCase(2010, 2026, AgeBand.ThirteenPlus)]
        [TestCase(2013, 2026, AgeBand.Under13)]
        [TestCase(2012, 2026, AgeBand.ThirteenPlus)]
        [TestCase(2020, 2026, AgeBand.Under13)]
        [TestCase(1950, 2026, AgeBand.ThirteenPlus)]
        [TestCase(2030, 2026, AgeBand.Unknown)]
        public void BirthYearGivesBand(int birthYear, int now, AgeBand expected)
        {
            Assert.AreEqual(expected, AgeGate.FromBirthYear(birthYear, now));
        }

        [Test]
        public void HigherConsentAgeFromRemoteConfig()
        {
            Assert.AreEqual(AgeBand.Under13, AgeGate.FromBirthYear(2010, 2026, consentAge: 16));
            Assert.AreEqual(AgeBand.ThirteenPlus, AgeGate.FromBirthYear(2009, 2026, consentAge: 16));
        }

        [Test]
        public void ChildRules()
        {
            Assert.IsFalse(AgeGate.AnalyticsAllowed(AgeBand.Under13, consentGiven: true));
            Assert.IsFalse(AgeGate.AnalyticsAllowed(AgeBand.Unknown, consentGiven: true));
            Assert.IsFalse(AgeGate.AnalyticsAllowed(AgeBand.ThirteenPlus, consentGiven: false));
            Assert.IsTrue(AgeGate.AnalyticsAllowed(AgeBand.ThirteenPlus, consentGiven: true));

            Assert.IsTrue(AgeGate.NeedsParentGate(AgeBand.Under13, GatedFeature.Store));
            Assert.IsTrue(AgeGate.NeedsParentGate(AgeBand.Unknown, GatedFeature.Duel));
            Assert.IsFalse(AgeGate.NeedsParentGate(AgeBand.ThirteenPlus, GatedFeature.Store));
        }
    }

    public class SaveJsonTests
    {
        static SaveData Sample()
        {
            var save = new SaveData { ActiveProfileId = "p1", AllIslands = true };
            save.Settings.ReducedMotion = true;
            save.Settings.Haptics = false;
            save.Settings.ColorVision = 2;
            save.Settings.Language = "en";
            var p = Progression.NewProfile("p1", "NICK_07", AgeBand.ThirteenPlus);
            p.Mode = PlayMode.Master;
            save.Profiles.Add(p);
            var level = TestLevels.DocExample();
            level.Id = "01-01";
            level.Par = 2;
            Progression.Complete(p, level, new List<Move> { Move.Rotate(1), Move.Place(2, 17), Move.Slide(3, Dir.W) }, 4321);
            Progression.Skip(p, false, "01-02");
            return save;
        }

        [Test]
        public void RoundTrip()
        {
            var save = Sample();

            var text = SaveJson.Write(save);
            var back = SaveJson.Read(text);

            Assert.AreEqual(text, SaveJson.Write(back), "same data, same text");
            var p = back.ActiveProfile;
            Assert.AreEqual("NICK_07", p.Nickname);
            Assert.AreEqual(AgeBand.ThirteenPlus, p.AgeBand);
            Assert.AreEqual(PlayMode.Master, p.Mode);
            Assert.AreEqual(save.Profiles[0].Dust, p.Dust);
            Assert.IsTrue(p.Levels["01-01"].Solved);
            Assert.IsTrue(p.Levels["01-02"].Skipped);
            Assert.AreEqual(4321, p.Levels["01-01"].BestTimeMs);
            CollectionAssert.Contains(p.Achievements, Progression.AchFirstLight);
            Assert.AreEqual(Move.Slide(3, Dir.W), p.PendingScores[0].Solution[2]);
            Assert.IsTrue(back.AllIslands);
            Assert.IsTrue(back.Settings.ReducedMotion);
            Assert.IsFalse(back.Settings.Haptics);
            Assert.AreEqual(2, back.Settings.ColorVision);
            Assert.AreEqual("en", back.Settings.Language);
        }

        [Test]
        public void TamperedSaveIsRejected()
        {
            var text = SaveJson.Write(Sample());
            var tampered = text.Replace("\"dust\":", "\"dust\":9");

            Assert.AreNotEqual(text, tampered);
            Assert.Throws<SaveFormatException>(() => SaveJson.Read(tampered));
        }

        [TestCase("not json")]
        [TestCase("[]")]
        [TestCase("{\"data\":{}}")]
        [TestCase("{\"schemaVersion\":99,\"checksum\":\"x\",\"data\":{}}")]
        public void BrokenSaveIsRejected(string text)
        {
            Assert.Throws<SaveFormatException>(() => SaveJson.Read(text));
        }

        [Test]
        public void StringsWithQuotesAndNewlinesSurvive()
        {
            var save = new SaveData();
            save.Profiles.Add(new ProfileData { Id = "a\"b\\c\nd" });

            Assert.AreEqual("a\"b\\c\nd", SaveJson.Read(SaveJson.Write(save)).Profiles[0].Id);
        }
    }
}
