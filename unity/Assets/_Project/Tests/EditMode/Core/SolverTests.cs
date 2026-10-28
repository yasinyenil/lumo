using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class SolverTests
    {
        [Test]
        public void DocExampleHasParTwo()
        {
            var level = TestLevels.DocExample();
            var r = Solver.Solve(level);

            Assert.IsTrue(r.Solvable);
            Assert.AreEqual(2, r.Par);
            Assert.AreEqual(1, r.OptimalSolvedStates);

            var board = new Board(level);
            foreach (var m in r.Solution) Assert.IsTrue(board.TryApply(m));
            Assert.IsTrue(board.IsSolved, "returned solution must actually solve the level");
        }

        [Test]
        public void AlreadySolvedLevelHasParZero()
        {
            var r = Solver.Solve(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Mirror(4, 0, 0),
                PieceData.Lamp(4, 3)));

            Assert.AreEqual(0, r.Par);
            Assert.AreEqual(0, r.Solution.Count);
        }

        [Test]
        public void SourceThatMustTurnCounterClockwiseCostsThreeMoves()
        {
            var r = Solver.Solve(TestLevels.Make(5, 7, PieceData.Source(2, 3, Dir.E, isFixed: false), PieceData.Lamp(2, 6)));

            Assert.AreEqual(3, r.Par);
        }

        [Test]
        public void UnsolvableLevelIsReported()
        {
            var r = Solver.Solve(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Wall(1, 3),
                PieceData.Mirror(0, 0, 0),
                PieceData.Lamp(4, 3)));

            Assert.IsFalse(r.Solvable);
            Assert.IsFalse(r.HitStateLimit);
            Assert.AreEqual(-1, r.Par);
        }

        [Test]
        public void StateLimitIsReportedAsGivingUp()
        {
            var r = Solver.Solve(TestLevels.DocExample(), maxStates: 1);

            Assert.IsFalse(r.Solvable);
            Assert.IsTrue(r.HitStateLimit);
        }

        [Test]
        public void SolvesFromGivenStartState()
        {
            var level = TestLevels.DocExample();
            var board = new Board(level);
            board.TryApply(Move.Rotate(1));

            var r = Solver.Solve(level, board.CopyStates());

            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(Move.Rotate(3), r.Solution[0]);
        }

        [Test]
        public void HintIsFirstMoveOfAShortestSolution()
        {
            var board = new Board(TestLevels.DocExample());
            board.TryApply(Move.Rotate(3));

            Assert.AreEqual(Move.Rotate(1), Solver.NextHint(board));

            board.TryApply(Move.Rotate(1));
            Assert.IsNull(Solver.NextHint(board), "no hint once solved");
        }

        [Test]
        public void HintRecoversFromAWrongMove()
        {
            var board = new Board(TestLevels.Make(5, 7, PieceData.Source(2, 3, Dir.N, isFixed: false), PieceData.Lamp(4, 3)));
            board.TryApply(Move.Rotate(0));
            board.TryApply(Move.Rotate(0));

            Assert.AreEqual(Move.Rotate(0), Solver.NextHint(board));
        }
    }

    public class ScoringTests
    {
        [TestCase(2, 2, 1, 3)]
        [TestCase(1, 2, 1, 3)]
        [TestCase(3, 2, 1, 2)]
        [TestCase(4, 2, 1, 1)]
        public void Stars(int moves, int par, int slack, int expected)
        {
            Assert.AreEqual(expected, Scoring.Stars(moves, par, slack));
        }

        [Test]
        public void FewerMovesAlwaysBeatsFasterTime()
        {
            Assert.Less(Scoring.LeaderboardScore(3, 999_999_999), Scoring.LeaderboardScore(4, 0));
        }

        [Test]
        public void TimeBreaksTiesAndIsClamped()
        {
            Assert.Less(Scoring.LeaderboardScore(3, 1_000), Scoring.LeaderboardScore(3, 2_000));
            Assert.AreEqual(300_000L + 99_999, Scoring.LeaderboardScore(3, int.MaxValue));
            Assert.AreEqual(300_000L, Scoring.LeaderboardScore(3, -5));
        }

        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        public void DefaultSlackIsHalfParRoundedUp(int par, int expected)
        {
            Assert.AreEqual(expected, new LevelData().EffectiveSlack(par));
        }
    }
}
