using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class DailyPuzzleTests
    {
        static readonly DateTime Start = new DateTime(2026, 11, 1);

        static readonly HashSet<PieceType> IslandOneAndTwo = new HashSet<PieceType>
            { PieceType.Source, PieceType.Lamp, PieceType.Mirror, PieceType.Rotor, PieceType.Wall, PieceType.Fog };

        [Test]
        public void SameDaySamePuzzle()
        {
            var a = DailyPuzzle.Generate(new DateTime(2026, 10, 30, 8, 0, 0));
            var b = DailyPuzzle.Generate(new DateTime(2026, 10, 30, 23, 59, 0));
            Assert.AreEqual("D-2026-10-30", a.Id);
            Assert.AreEqual(a.Par, b.Par);
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count);
            for (int i = 0; i < a.Pieces.Count; i++)
            {
                Assert.AreEqual(a.Pieces[i].Type, b.Pieces[i].Type);
                Assert.AreEqual((a.Pieces[i].X, a.Pieces[i].Y, a.Pieces[i].State), (b.Pieces[i].X, b.Pieces[i].Y, b.Pieces[i].State));
            }
        }

        [Test]
        public void PrngIsSplitMix64()
        {
            // Reference values of SplitMix64 with seed 0, so a port to another language can check itself.
            var rng = new Prng(0);
            Assert.AreEqual(0xE220A8397B1DCDAFUL, rng.NextULong());
            Assert.AreEqual(0x6E789E6AA1B965F4UL, rng.NextULong());
        }

        [Test]
        public void EveryDayOfAYearHasAFairPuzzle()
        {
            var sw = Stopwatch.StartNew();
            long slowest = 0;
            var layouts = new HashSet<string>();
            for (int d = 0; d < 366; d++)
            {
                var date = Start.AddDays(d);
                var t = sw.ElapsedMilliseconds;
                var level = DailyPuzzle.Generate(date);
                slowest = Math.Max(slowest, sw.ElapsedMilliseconds - t);

                Assert.IsTrue(DailyPuzzle.TryParseId(level.Id, out var parsed) && parsed == date, level.Id);
                Assert.IsFalse(new Board(level).IsSolved, $"{level.Id} starts solved");
                var r = Solver.Solve(level);
                Assert.IsTrue(r.Solvable, $"{level.Id} unsolvable");
                Assert.AreEqual(r.Par, level.Par, level.Id);
                Assert.That(level.Par, Is.InRange(2, 11), level.Id);
                foreach (var p in level.Pieces)
                    Assert.IsTrue(IslandOneAndTwo.Contains(p.Type), $"{level.Id}: only island 1–2 mechanics, found {p.Type}");
                layouts.Add(string.Join(";", level.Pieces.ConvertAll(p => $"{p.Type}{p.X},{p.Y}")));
            }
            Assert.Greater(layouts.Count, 360, "days do not repeat");
            TestContext.WriteLine($"366 days in {sw.ElapsedMilliseconds} ms, slowest {slowest} ms");
            Assert.Less(slowest, 1000, "a day's puzzle is made quickly, so a slow phone still has it in well under a few seconds");
        }

        [Test]
        public void WeekGetsHarderTowardsSunday()
        {
            // 2026-11-02 is a Monday.
            var monday = new DateTime(2026, 11, 2);
            Assert.AreEqual(DayOfWeek.Monday, monday.DayOfWeek);
            Assert.AreEqual(0, DailyPuzzle.Difficulty(monday));
            Assert.AreEqual(1, DailyPuzzle.Difficulty(monday.AddDays(2)));
            Assert.AreEqual(2, DailyPuzzle.Difficulty(monday.AddDays(5)));
            Assert.AreEqual(3, DailyPuzzle.Difficulty(monday.AddDays(6)));

            int mondays = 0, sundays = 0;
            for (int w = 0; w < 8; w++)
            {
                mondays += DailyPuzzle.Generate(monday.AddDays(w * 7)).Par;
                sundays += DailyPuzzle.Generate(monday.AddDays(w * 7 + 6)).Par;
            }
            Assert.Greater(sundays, mondays);
        }

        [TestCase("D-2026-10-30", true)]
        [TestCase("D-2026-13-01", false)]
        [TestCase("01-01", false)]
        [TestCase(null, false)]
        public void Ids(string id, bool valid)
        {
            Assert.AreEqual(valid, DailyPuzzle.TryParseId(id, out _));
        }
    }

    public class DailyProgressTests
    {
        static readonly DateTime Today = new DateTime(2026, 11, 4);

        static ProfileData Player(PlayMode mode = PlayMode.Adventure)
        {
            var p = Progression.NewProfile("p1", "NICK_01", AgeBand.ThirteenPlus);
            p.Mode = mode;
            return p;
        }

        static List<Move> Moves(int n)
        {
            var list = new List<Move>();
            for (int i = 0; i < n; i++) list.Add(Move.Rotate(0));
            return list;
        }

        static LevelData Day(DateTime day, int par = 4) => new LevelData { Id = DailyPuzzle.Id(day), Par = par, Width = 7, Height = 5 };

        [Test]
        public void OpensAfterTheUnlockLevel()
        {
            var p = Player();
            Assert.IsFalse(DailyProgress.IsUnlocked(p));
            p.Record(DailyPuzzle.UnlockLevel).Skipped = true;
            Assert.IsTrue(DailyProgress.IsUnlocked(p));
        }

        [Test]
        public void DustOncePerDayAndBestIsKept()
        {
            var p = Player();
            var first = DailyProgress.Complete(p, Day(Today), Moves(6), 9000);
            Assert.IsTrue(first.FirstSolve);
            Assert.AreEqual(Progression.DustDaily, first.DustEarned);
            Assert.AreEqual(2, first.Stars);

            var again = DailyProgress.Complete(p, Day(Today), Moves(4), 12000);
            Assert.AreEqual(0, again.DustEarned);
            Assert.IsTrue(again.NewBest);
            Assert.AreEqual(Progression.DustDaily, p.Dust);
            var record = p.Dailies[DailyPuzzle.Key(Today)];
            Assert.AreEqual(4, record.Moves);
            Assert.AreEqual(3, record.Stars);
            Assert.IsEmpty(p.Levels, "story progress is untouched");
        }

        [Test]
        public void ExploreModeEarnsNoStarsButDust()
        {
            var p = Player(PlayMode.Explore);
            var o = DailyProgress.Complete(p, Day(Today), Moves(2), 1000);
            Assert.AreEqual(0, o.Stars);
            Assert.AreEqual(Progression.DustDaily, o.DustEarned);
        }

        [Test]
        public void StreakCountsDaysInARowAndSurvivesTheMorning()
        {
            var p = Player();
            for (int d = 3; d >= 1; d--) DailyProgress.Complete(p, Day(Today.AddDays(-d)), Moves(4), 1000);
            Assert.AreEqual(3, DailyProgress.Streak(p, Today), "today not played yet: still 3");
            DailyProgress.Complete(p, Day(Today), Moves(4), 1000);
            Assert.AreEqual(4, DailyProgress.Streak(p, Today));
            Assert.AreEqual(0, DailyProgress.Streak(p, Today.AddDays(2)), "a missed day ends it");
            CollectionAssert.AreEqual(new[] { false, false, true, true, true, true, false }, DailyProgress.Week(p, Today.AddDays(1)));
        }

        [Test]
        public void SevenDaysInARowEarnTheAchievementOnce()
        {
            var p = Player();
            LevelOutcome last = null;
            for (int d = 6; d >= 0; d--) last = DailyProgress.Complete(p, Day(Today.AddDays(-d)), Moves(4), 1000);
            CollectionAssert.Contains(last.NewAchievements, DailyProgress.AchDaily7);
            var next = DailyProgress.Complete(p, Day(Today.AddDays(1)), Moves(4), 1000);
            Assert.IsEmpty(next.NewAchievements);
        }

        [Test]
        public void DailiesSurviveTheSaveFile()
        {
            var save = new SaveData { ActiveProfileId = "p1" };
            var p = Player();
            save.Profiles.Add(p);
            DailyProgress.Complete(p, Day(Today), Moves(5), 4321);
            var back = SaveJson.Read(SaveJson.Write(save)).ActiveProfile;
            var r = back.Dailies[DailyPuzzle.Key(Today)];
            Assert.AreEqual((5, 4321, 2), (r.Moves, r.TimeMs, r.Stars), "par 4: five moves are two stars");
        }
    }
}
