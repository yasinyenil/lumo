using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class SparkTests
    {
        /// <summary>A cell the beam does not cross at the start but does after <paramref name="move"/>.</summary>
        static (int x, int y) LitOnlyAfter(LevelData level, Move move)
        {
            var before = new Board(level).Simulate();
            var board = new Board(level);
            Assert.IsTrue(board.TryApply(move));
            var after = board.Simulate();
            for (int y = 0; y < level.Height; y++)
                for (int x = 0; x < level.Width; x++)
                    if (!level.Pieces.Any(p => p.X == x && p.Y == y) && after.Crosses(x, y) && !before.Crosses(x, y)) return (x, y);
            Assert.Fail("the move lights no new empty cell");
            return (-1, -1);
        }

        [Test]
        public void ReachAgreesWithTheBeam()
        {
            var level = TestLevels.DocExample();
            var reach = Solver.SparkReach(level, 4);
            var start = new Board(level).Simulate();
            for (int c = 0; c < reach.Length; c++)
                Assert.AreEqual(start.Crosses(c % level.Width, c / level.Width), reach[c] == 0, $"cell {c}");
            Assert.IsTrue(start.Crosses(1, 3), "between the source and the first mirror");
            var (x, y) = LitOnlyAfter(level, Move.Rotate(1));
            Assert.AreEqual(1, reach[y * level.Width + x]);
        }

        [Test]
        public void ValidationChecksTheSpark()
        {
            var level = TestLevels.DocExample();
            level.Par = Solver.Solve(level).Par;
            level.SparkX = 2;
            level.SparkY = 3; // the mirror's cell
            StringAssert.Contains("on a piece", string.Join(";", LevelValidation.Validate(level).Errors));
            level.SparkX = 1; // lit from the start
            StringAssert.Contains("before the first move", string.Join(";", LevelValidation.Validate(level).Errors));
            (level.SparkX, level.SparkY) = LitOnlyAfter(level, Move.Rotate(1));
            Assert.IsEmpty(LevelValidation.Validate(level).Errors);
        }

        [Test]
        public void JsonReadsTheSparkAndTheToolWritesItAfterPar()
        {
            const string json = "{\n  \"id\": \"01-99\",\n  \"island\": 1,\n  \"size\": { \"w\": 5, \"h\": 7 },\n  \"par\": 2,\n  \"pieces\": [\n" +
                                "    { \"type\": \"source\", \"x\": 0, \"y\": 3, \"dir\": \"E\", \"fixed\": true },\n" +
                                "    { \"type\": \"lamp\", \"x\": 4, \"y\": 3 }\n  ]\n}\n";
            var written = LevelCorpus.WithSpark(json, 2, 5);
            StringAssert.Contains("\"par\": 2,\n  \"spark\": { \"x\": 2, \"y\": 5 },\n  \"pieces\"", written);
            var level = LevelJson.Parse(written);
            Assert.AreEqual((2, 5), (level.SparkX, level.SparkY));
            Assert.AreEqual(written, LevelCorpus.WithSpark(written, 2, 5), "writing again replaces, never duplicates");
            Assert.IsFalse(LevelJson.Parse(json).HasSpark);
        }

        [Test]
        public void ShippedSparksAreTheToolsChoice()
        {
            // Every spark in the level files is where the tool would put it now: no hand-placed or stale sparks.
            int n = 0;
            foreach (var path in LevelCorpus.FindLevelFiles(LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory())).Take(60))
            {
                var level = LevelJson.Parse(File.ReadAllText(path));
                if (!level.HasSpark) continue;
                n++;
                Assert.AreEqual((level.SparkX, level.SparkY), LevelCorpus.ChooseSpark(level), level.Id);
            }
            Assert.Greater(n, 0);
        }

        [Test]
        public void TheSparkPaysDustOnce()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            var level = TestLevels.DocExample();
            level.Id = "01-06";
            level.Par = 2;
            level.SparkX = 0;
            level.SparkY = 0;
            var moves = new List<Move> { Move.Rotate(1), Move.Rotate(3) };

            var none = Progression.Complete(p, level, moves, 1000, sparkSeen: false);
            Assert.IsFalse(none.Spark);
            var first = Progression.Complete(p, level, moves, 1000, sparkSeen: true);
            Assert.IsTrue(first.Spark);
            Assert.AreEqual(Progression.DustSpark, first.DustEarned);
            var again = Progression.Complete(p, level, moves, 1000, sparkSeen: true);
            Assert.IsTrue(again.Spark);
            Assert.AreEqual(0, again.DustEarned);
            Assert.IsTrue(p.Levels["01-06"].Spark);
            CollectionAssert.Contains(p.Achievements, "ACH_SPARK_FIRST");
        }
    }
}
