using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class TimedLampTests
    {
        // The beam already reaches the timed lamp; it only counts on tick 2 of every 3.
        static LevelData ClockLevel(int phase = 0) => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.TimedLamp(4, 3, period: 3, from: 2, to: 2, phase: phase),
            PieceData.Mirror(2, 0, 0));

        [Test]
        public void LitButAsleepIsNotSolved()
        {
            var board = new Board(ClockLevel());

            Assert.AreNotEqual(LightColor.None, board.Simulate().ReceivedAt(1));
            Assert.IsFalse(board.IsSolved);
        }

        [Test]
        public void EveryMoveAdvancesTheClock()
        {
            var board = new Board(ClockLevel());

            board.TryApply(Move.Rotate(2));
            Assert.AreEqual(1, board.GetState(1));
            Assert.IsFalse(board.IsSolved);

            board.TryApply(Move.Wait());
            Assert.AreEqual(2, board.GetState(1));
            Assert.IsTrue(board.IsSolved);

            Assert.IsTrue(board.Undo());
            Assert.AreEqual(1, board.GetState(1));
        }

        [Test]
        public void ClockWrapsAround()
        {
            var board = new Board(ClockLevel(phase: 2));
            Assert.IsTrue(board.IsSolved, "phase 2 is inside the window");

            board.TryApply(Move.Wait());
            Assert.AreEqual(0, board.GetState(1));
        }

        [Test]
        public void WaitIsOnlyAllowedWithATimedLamp()
        {
            var board = new Board(TestLevels.DocExample());

            Assert.IsFalse(board.TryApply(Move.Wait()));
            Assert.IsTrue(new Board(ClockLevel()).TryApply(Move.Wait()));
        }

        [Test]
        public void SolverWaitsForTheWindow()
        {
            var r = Solver.Solve(ClockLevel());

            Assert.AreEqual(2, r.Par, "any two moves bring tick 0 to tick 2");
        }

        [Test]
        public void SolverTimesTwoLampsTogether()
        {
            // One lamp counts on tick 1 of 2, the other on tick 2 of 3: both line up first on tick 5.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.TimedLamp(2, 3, period: 2, from: 1, to: 1),
                PieceData.TimedLamp(4, 3, period: 3, from: 2, to: 2));

            var r = Solver.Solve(level);

            Assert.AreEqual(5, r.Par);
            Assert.IsTrue(System.Linq.Enumerable.All(r.Solution, m => m.Kind == MoveKind.Wait));
        }

        [Test]
        public void JsonReadsTimedLamp()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""07-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""timedLamp"", ""x"": 1, ""y"": 1, ""color"": ""purple"", ""period"": 4, ""window"": [1, 2], ""phase"": 3 } ] }");

            var p = level.Pieces[0];
            Assert.AreEqual(PieceType.TimedLamp, p.Type);
            Assert.AreEqual(LightColor.Purple, p.Color);
            Assert.AreEqual(4, p.Period);
            Assert.AreEqual(1, p.WindowFrom);
            Assert.AreEqual(2, p.WindowTo);
            Assert.AreEqual(3, p.InitialState);
            Assert.IsTrue(level.HasClock);
        }
    }
}
