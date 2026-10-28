using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class RotorTests
    {
        // Source fires east into a rotor; a "/" rotor sends the beam north to the lamp.
        static LevelData RotorLevel(int state, bool running, bool isFixed = false) => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Rotor(2, 3, state, running, isFixed),
            PieceData.Lamp(2, 6),
            PieceData.Mirror(4, 0, 0));

        [Test]
        public void RunningRotorTurnsOnEveryMove()
        {
            var board = new Board(RotorLevel(1, running: true));

            board.TryApply(Move.Rotate(3));
            Assert.AreEqual(RotorState.Encode(0, true), board.GetState(1));
            board.TryApply(Move.Rotate(3));
            Assert.AreEqual(RotorState.Encode(1, true), board.GetState(1));
        }

        [Test]
        public void TappingRunningRotorStopsItWhereItIs()
        {
            var board = new Board(RotorLevel(1, running: true));

            board.TryApply(Move.Rotate(1));
            Assert.AreEqual(RotorState.Encode(1, false), board.GetState(1));

            board.TryApply(Move.Rotate(3));
            Assert.AreEqual(RotorState.Encode(1, false), board.GetState(1), "a stopped rotor ignores the tick");
        }

        [Test]
        public void TappingStoppedRotorRestartsAndTurnsAtOnce()
        {
            var board = new Board(RotorLevel(1, running: false));
            Assert.IsFalse(board.IsSolved);

            board.TryApply(Move.Rotate(1));

            Assert.AreEqual(RotorState.Encode(0, true), board.GetState(1));
            Assert.IsTrue(board.IsSolved, "\"/\" sends the beam north to the lamp");
        }

        [Test]
        public void FixedRotorCannotBeTappedButStillTurns()
        {
            var board = new Board(RotorLevel(1, running: true, isFixed: true));

            Assert.IsFalse(board.TryApply(Move.Rotate(1)));
            Assert.AreEqual(0, board.MoveCount);

            board.TryApply(Move.Rotate(3));
            Assert.AreEqual(RotorState.Encode(0, true), board.GetState(1));
        }

        [Test]
        public void UndoRestoresRotorsTurnedByTheTick()
        {
            var board = new Board(RotorLevel(1, running: true));
            int start = board.GetState(1);

            board.TryApply(Move.Rotate(3));
            board.TryApply(Move.Rotate(1));
            Assert.IsTrue(board.Undo());
            Assert.IsTrue(board.Undo());

            Assert.AreEqual(start, board.GetState(1));
            Assert.AreEqual(0, board.GetState(3));
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void SolverAccountsForTheTick()
        {
            // Only the rotor can be tapped: stop it ("\"), then restart it, which turns it to "/".
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Rotor(2, 3, 1, running: true),
                PieceData.Lamp(2, 6));

            var r = Solver.Solve(level);

            Assert.IsTrue(r.Solvable);
            Assert.AreEqual(2, r.Par);
            var board = new Board(level);
            foreach (var m in r.Solution) Assert.IsTrue(board.TryApply(m));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void SolverUsesOtherMovesToWaitForARotor()
        {
            // The lamp needs the rotor at "/" and the mirror at "\". Flipping the mirror also turns the rotor.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Rotor(2, 3, 1, running: true),
                PieceData.Mirror(2, 5, 0),
                PieceData.Lamp(0, 5));

            var r = Solver.Solve(level);

            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(2, r.Solution[0].PieceIndex);
        }

        [Test]
        public void JsonRotorDefaultsToRunningAndTouchable()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""02-99"", ""island"": 2, ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""rotor"", ""x"": 1, ""y"": 1, ""state"": 1 },
                { ""type"": ""rotor"", ""x"": 2, ""y"": 2, ""running"": false, ""fixed"": true } ] }");

            var a = level.Pieces[0];
            Assert.AreEqual(PieceType.Rotor, a.Type);
            Assert.IsTrue(a.Running);
            Assert.IsTrue(a.CanTouch);
            Assert.AreEqual(RotorState.Encode(1, true), a.InitialState);

            var b = level.Pieces[1];
            Assert.IsFalse(b.CanTouch);
            Assert.AreEqual(1, b.StateCount, "a fixed, stopped rotor is just a mirror");
        }

        [Test]
        public void JsonRejectsBadRotorState()
        {
            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""02-99"", ""size"": { ""w"": 5, ""h"": 7 },
                ""pieces"": [ { ""type"": ""rotor"", ""x"": 1, ""y"": 1, ""state"": 2 } ] }"));
        }
    }
}
