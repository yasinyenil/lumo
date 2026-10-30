using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class BoardTests
    {
        [Test]
        public void StatesAfterPreviewsWithoutMoving()
        {
            var board = new Board(TestLevels.DocExample());
            var after = board.StatesAfter(Move.Rotate(1));

            Assert.AreEqual(0, after[1], "the mirror would flip");
            Assert.AreEqual(1, board.GetState(1), "but it has not");
            Assert.AreEqual(0, board.MoveCount);
            Assert.IsNull(board.StatesAfter(Move.Rotate(2)), "a wall cannot turn");
        }

        [Test]
        public void RotateFlipsMirrorAndCountsMove()
        {
            var board = new Board(TestLevels.DocExample());

            Assert.IsTrue(board.TryApply(Move.Rotate(1)));
            Assert.AreEqual(0, board.GetState(1));
            Assert.AreEqual(1, board.MoveCount);
        }

        [Test]
        public void SolvingDocExampleTakesTwoMoves()
        {
            var board = new Board(TestLevels.DocExample());
            Assert.IsFalse(board.IsSolved);

            board.TryApply(Move.Rotate(1));
            Assert.IsFalse(board.IsSolved);
            board.TryApply(Move.Rotate(3));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void FixedPiecesCannotMove()
        {
            var board = new Board(TestLevels.DocExample());

            Assert.IsFalse(board.TryApply(Move.Rotate(0)), "fixed source");
            Assert.IsFalse(board.TryApply(Move.Rotate(2)), "wall");
            Assert.IsFalse(board.TryApply(Move.Rotate(99)), "out of range");
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void RotatableSourceTurnsClockwise()
        {
            var board = new Board(TestLevels.Make(5, 7, PieceData.Source(2, 3, Dir.N, isFixed: false), PieceData.Lamp(4, 3)));

            board.TryApply(Move.Rotate(0));
            Assert.AreEqual((int)Dir.E, board.GetState(0));
            Assert.IsTrue(board.IsSolved);

            for (int i = 0; i < 3; i++) board.TryApply(Move.Rotate(0));
            Assert.AreEqual((int)Dir.N, board.GetState(0));
        }

        [Test]
        public void UndoRestoresStateAndMoveCount()
        {
            var board = new Board(TestLevels.Make(5, 7, PieceData.Source(2, 3, Dir.N, isFixed: false), PieceData.Lamp(4, 3)));
            board.TryApply(Move.Rotate(0));
            board.TryApply(Move.Rotate(0));

            Assert.IsTrue(board.Undo());
            Assert.AreEqual((int)Dir.E, board.GetState(0));
            Assert.AreEqual(1, board.MoveCount);
            Assert.IsTrue(board.IsSolved, "beam cache must be invalidated on undo");

            Assert.IsTrue(board.Undo());
            Assert.IsFalse(board.Undo());
        }

        [Test]
        public void ResetRestoresInitialState()
        {
            var board = new Board(TestLevels.DocExample());
            board.TryApply(Move.Rotate(1));
            board.TryApply(Move.Rotate(3));

            board.Reset();

            Assert.AreEqual(1, board.GetState(1));
            Assert.AreEqual(1, board.GetState(3));
            Assert.AreEqual(0, board.MoveCount);
            Assert.IsFalse(board.IsSolved);
        }

        [Test]
        public void PieceAtFindsPiecesAndHandlesOutOfBounds()
        {
            var board = new Board(TestLevels.DocExample());

            Assert.AreEqual(1, board.PieceAt(2, 3));
            Assert.AreEqual(-1, board.PieceAt(1, 1));
            Assert.AreEqual(-1, board.PieceAt(-1, 0));
            Assert.AreEqual(-1, board.PieceAt(5, 0));
        }

        [Test]
        public void OverlappingPiecesAreRejected()
        {
            Assert.Throws<LevelFormatException>(() =>
                new Board(TestLevels.Make(5, 7, PieceData.Source(0, 0, Dir.E), PieceData.Wall(0, 0))));
        }

        [Test]
        public void PiecesOutsideGridAreRejected()
        {
            Assert.Throws<LevelFormatException>(() =>
                new Board(TestLevels.Make(5, 7, PieceData.Source(0, 7, Dir.E))));
        }
    }
}
