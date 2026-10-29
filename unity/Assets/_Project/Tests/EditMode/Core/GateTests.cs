using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class GateTests
    {
        // A source at the left edge facing east; gate 1 above it, gate 2 below. Turning the source picks one.
        static LevelData TwoGates(int northOrder = 1, int southOrder = 2) => TestLevels.Make(5, 7,
            PieceData.Source(2, 3, Dir.E, isFixed: false),
            PieceData.Gate(2, 6, northOrder),
            PieceData.Gate(2, 0, southOrder),
            PieceData.Lamp(4, 3));

        [Test]
        public void GateLatchesOpenAndStaysOpen()
        {
            var board = new Board(TwoGates());

            board.TryApply(Move.Rotate(0)); // E -> S: gate 2 is lit, but gate 1 is not open yet
            Assert.AreEqual(0, board.GetState(2), "gate 2 waits for gate 1");

            board.TryApply(Move.Rotate(0)); // S -> W
            board.TryApply(Move.Rotate(0)); // W -> N: gate 1
            Assert.AreEqual(1, board.GetState(1));

            board.TryApply(Move.Rotate(0)); // N -> E: gate 1 stays open in the dark
            Assert.AreEqual(1, board.GetState(1));
            Assert.IsFalse(board.IsSolved, "gate 2 is still closed");
        }

        [Test]
        public void OrderMatters()
        {
            var r = Solver.Solve(TwoGates());

            // N (gate 1), then S (gate 2), then E (the lamp): 3 + 2 + 3 turns.
            Assert.IsTrue(r.Solvable);
            Assert.AreEqual(8, r.Par);
        }

        [Test]
        public void SwappingTheNumbersChangesTheSolution()
        {
            // Gate 1 south now: S (1 turn), N (2), E (1).
            Assert.AreEqual(4, Solver.Solve(TwoGates(northOrder: 2, southOrder: 1)).Par);
        }

        [Test]
        public void GatesLitTogetherOpenTogether()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, isFixed: false),
                PieceData.Gate(1, 3, 2),
                PieceData.Gate(2, 3, 1),
                PieceData.Lamp(4, 3),
                PieceData.Mirror(4, 6, 0));
            var board = new Board(level);

            Assert.AreEqual(1, board.GetState(1), "both gates are lit at the start, so both open at once");
            Assert.AreEqual(1, board.GetState(2));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void UndoClosesAGateAgain()
        {
            var board = new Board(TwoGates());
            for (int i = 0; i < 3; i++) board.TryApply(Move.Rotate(0));
            Assert.AreEqual(1, board.GetState(1));

            board.Undo();
            Assert.AreEqual(0, board.GetState(1));
        }

        [Test]
        public void ColoredGateNeedsItsColor()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Glass(0, 6, LightColor.Red),
                PieceData.Gate(3, 3, 1, LightColor.Red),
                PieceData.Lamp(4, 3));
            var board = new Board(level);

            Assert.AreEqual(0, board.GetState(2), "white light does not open a red gate");
            Assert.IsTrue(board.TryApply(Move.Place(1, 3 * 5 + 1)));
            Assert.AreEqual(1, board.GetState(2));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void GateNumbersMustRunFromOne()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, isFixed: false),
                PieceData.Gate(2, 6, 1),
                PieceData.Gate(2, 0, 3),
                PieceData.Lamp(4, 3));

            Assert.Throws<LevelFormatException>(() => new Board(level));
        }

        [Test]
        public void JsonReadsGate()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""07-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""gate"", ""x"": 1, ""y"": 1, ""order"": 2, ""color"": ""blue"", ""needs"": ""soft"" } ] }");

            var p = level.Pieces[0];
            Assert.AreEqual(PieceType.Gate, p.Type);
            Assert.AreEqual(2, p.Order);
            Assert.AreEqual(LightColor.Blue, p.Color);
            Assert.AreEqual(Intensity.Soft, p.MinIntensity);
            Assert.AreEqual(2, p.StateCount);
            Assert.IsTrue(level.HasGates);
        }
    }
}
