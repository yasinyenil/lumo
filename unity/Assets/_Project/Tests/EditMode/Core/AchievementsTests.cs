using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class AchievementsTests
    {
        static ProfileData Player() => Progression.NewProfile("p1", "NICK_01", AgeBand.ThirteenPlus);

        static void SolveIsland(ProfileData p, int island, bool noHint)
        {
            for (int n = 1; n <= Progression.LevelsPerIsland; n++)
            {
                var r = p.Record(Progression.LevelId(island, n));
                r.Solved = true;
                r.NoHint = noHint;
            }
        }

        [Test]
        public void IdsAreUniqueAndGrantedOnce()
        {
            Assert.AreEqual(Achievements.All.Length, Achievements.All.Select(a => a.Id).Distinct().Count());
            var p = Player();
            SolveIsland(p, 1, noHint: false);
            var first = Achievements.Update(p);
            CollectionAssert.IsSubsetOf(new[] { Progression.AchFirstLight, "ACH_ISLAND_1" }, first);
            Assert.IsEmpty(Achievements.Update(p), "nothing twice");
        }

        [Test]
        public void NightPuzzlesOpenAfterTheFinaleInOrderForEveryMode()
        {
            var p = Player();
            p.Mode = PlayMode.Explore;
            Assert.IsTrue(Progression.TryParseNightId("06-N3", out int n) && n == 3);
            Assert.IsFalse(Progression.TryParseNightId("06-M3", out _));
            Assert.IsFalse(Progression.IsLevelOpen(p, true, "06-N1"), "not before the finale");
            p.Record(Progression.LevelId(7, 15)).Solved = true;
            Assert.IsTrue(Progression.IsLevelOpen(p, true, "06-N1"));
            Assert.IsFalse(Progression.IsLevelOpen(p, true, "06-N2"));
            for (int i = 1; i <= Progression.NightLevels; i++) p.Record(Progression.NightLevelId(i)).Solved = true;
            CollectionAssert.Contains(Achievements.Update(p), "ACH_NIGHT");
        }

        [Test]
        public void NightResultsNeverQueueForTheLeaderboard()
        {
            var p = Player();
            p.Mode = PlayMode.Master;
            var level = TestLevels.DocExample();
            level.Id = "06-N2";
            level.Island = 6;
            level.Par = 2;
            Progression.Complete(p, level, new List<Move> { Move.Rotate(1), Move.Rotate(3) }, 1000);
            Assert.IsEmpty(p.PendingScores);
        }

        [Test]
        public void AnIslandWithoutHintsEarnsKendiYolum()
        {
            var p = Player();
            SolveIsland(p, 2, noHint: false);
            Achievements.Update(p);
            Assert.IsFalse(p.Achievements.Contains(Achievements.AchNoHint));
            SolveIsland(p, 3, noHint: true);
            CollectionAssert.Contains(Achievements.Update(p), Achievements.AchNoHint);
        }

        [Test]
        public void ASolveWithoutHintsIsRemembered()
        {
            var p = Player();
            var level = TestLevels.DocExample();
            level.Id = "01-04";
            level.Par = 2;
            var moves = new List<Move> { Move.Rotate(1), Move.Rotate(3) };
            Progression.Complete(p, level, moves, 1000, hintsUsed: 2);
            Assert.IsFalse(p.Levels["01-04"].NoHint);
            Progression.Complete(p, level, moves, 1000, hintsUsed: 0);
            Assert.IsTrue(p.Levels["01-04"].NoHint);
            Progression.Complete(p, level, moves, 1000, hintsUsed: 1);
            Assert.IsTrue(p.Levels["01-04"].NoHint, "a later hinted replay does not take it away");
            var back = SaveJson.Read(SaveJson.Write(new SaveData { ActiveProfileId = "p1", Profiles = { p } })).ActiveProfile;
            Assert.IsTrue(back.Levels["01-04"].NoHint);
        }

        [Test]
        public void TheLongestDailyRunCountsAnyWeek()
        {
            var p = Player();
            var start = new DateTime(2026, 11, 1);
            foreach (int d in new[] { 0, 1, 2, 4, 5, 6, 7, 8, 9, 10 })
                p.Dailies[DailyPuzzle.Key(start.AddDays(d))] = new DailyRecord();
            Assert.AreEqual(7, Achievements.LongestDailyRun(p));
            CollectionAssert.Contains(Achievements.Update(p), DailyProgress.AchDaily7);
        }

        [Test]
        public void CollectionAchievementsFollowTheShoreAndWardrobe()
        {
            var p = Player();
            p.Dust = 2000;
            foreach (var c in Wardrobe.All.Where(c => c.Source == CostumeSource.Dust)) Wardrobe.TryBuy(p, c.Id);
            for (int island = 1; island <= Progression.IslandCount; island++) SolveIsland(p, island, noHint: false);
            var keepsakes = Shore.All.Where(i => i.Source == ShoreSource.Keepsake).Select(i => i.Id).ToList();
            for (int s = 0; s < keepsakes.Count; s++) Shore.Place(p, s, keepsakes[s]);
            var got = Achievements.Update(p);
            CollectionAssert.IsSubsetOf(new[] { "ACH_COSTUME", "ACH_WARDROBE", "ACH_KEEPSAKES", Progression.AchFinale }, got);
            Assert.IsFalse(got.Contains("ACH_SHORE_FULL"), "one spot is still empty");
            Shore.TryBuy(p, "flower");
            Shore.Place(p, 7, "flower");
            CollectionAssert.Contains(Achievements.Update(p), "ACH_SHORE_FULL");
        }
    }
}
