using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class IceTests
    {
        // Source fires east along y = 3. An ice block waits at (3,0); pushed north it slides up the column
        // and stops at (3,3), under the wall at (3,4), right on the beam.
        static LevelData IceLevel(int frozen = 0, bool isFixed = false) => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Ice(3, 0, frozen, isFixed),
            PieceData.Wall(3, 4),
            PieceData.Lamp(4, 6),
            PieceData.Mirror(3, 6, 0, isFixed: true));

        [Test]
        public void IceSlidesUntilItMeetsAPiece()
        {
            var board = new Board(IceLevel());

            Assert.IsTrue(board.TryApply(Move.Slide(1, Dir.N)));

            Assert.AreEqual((3, 3), board.PositionOf(1));
            Assert.AreEqual(1, board.PieceAt(3, 3));
            Assert.AreEqual(-1, board.PieceAt(3, 0));
        }

        [Test]
        public void IceSlidesToTheEdge()
        {
            var board = new Board(IceLevel());

            Assert.IsTrue(board.TryApply(Move.Slide(1, Dir.E)));
            Assert.AreEqual((4, 0), board.PositionOf(1));
        }

        [Test]
        public void SlideThatCannotMoveIsRejected()
        {
            var board = new Board(IceLevel());

            Assert.IsFalse(board.TryApply(Move.Slide(1, Dir.S)), "already at the bottom edge");
            Assert.IsFalse(board.TryApply(Move.Rotate(1)), "ice is pushed, not tapped");
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void FrozenMirrorTurnsTheBeam()
        {
            // At (3,3) a "/" sends the eastbound beam north, into the wall at (3,4).
            var board = new Board(IceLevel(frozen: 0));
            board.TryApply(Move.Slide(1, Dir.N));
            var beam = board.Simulate();

            Assert.AreEqual(BeamEnd.Reflected, beam.Segments[0].End);
            Assert.AreEqual(BeamEnd.Blocked, beam.Segments[1].End);
        }

        [Test]
        public void SolidIceStopsLight()
        {
            var board = new Board(IceLevel(frozen: 2));
            board.TryApply(Move.Slide(1, Dir.N));
            var beam = board.Simulate();

            Assert.AreEqual(1, beam.Segments.Count);
            Assert.AreEqual(BeamEnd.Blocked, beam.Segments[0].End);
            Assert.AreEqual(3, beam.Segments[0].EndX);
        }

        [Test]
        public void IceStopsAgainstAnotherIceBlock()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 6, Dir.E),
                PieceData.Ice(0, 0, 2),
                PieceData.Ice(3, 0, 2),
                PieceData.Lamp(4, 6));
            var board = new Board(level);

            board.TryApply(Move.Slide(1, Dir.E));

            Assert.AreEqual((2, 0), board.PositionOf(1));
        }

        [Test]
        public void FixedIceCannotSlide()
        {
            var board = new Board(IceLevel(isFixed: true));

            Assert.IsFalse(board.TryApply(Move.Slide(1, Dir.N)));
        }

        [Test]
        public void SolverPushesIce()
        {
            // A fixed "\" turns the beam east along y = 3 into the ice's frozen "\" at (1,3), which sends it south
            // past the lamp. Pushed east, the ice stops against the wall at (4,3), on (3,3), right above the lamp.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 6, Dir.S),
                PieceData.Ice(1, 3, 1),
                PieceData.Wall(4, 3),
                PieceData.Lamp(3, 0),
                PieceData.Mirror(0, 3, 1, isFixed: true));

            var r = Solver.Solve(level);

            Assert.IsTrue(r.Solvable);
            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(Move.Slide(1, Dir.E), r.Solution[0]);
        }

        [Test]
        public void JsonIceReadsFrozenMirror()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""05-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""ice"", ""x"": 1, ""y"": 1, ""mirror"": ""/"" },
                { ""type"": ""ice"", ""x"": 2, ""y"": 1, ""mirror"": ""\\"" },
                { ""type"": ""ice"", ""x"": 3, ""y"": 1, ""fixed"": true } ] }");

            Assert.AreEqual(0, level.Pieces[0].State);
            Assert.AreEqual(1, level.Pieces[1].State);
            Assert.AreEqual(2, level.Pieces[2].State);
            Assert.IsTrue(level.Pieces[0].CanSlide);
            Assert.IsFalse(level.Pieces[2].CanSlide);

            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""05-99"", ""size"": { ""w"": 5, ""h"": 7 },
                ""pieces"": [ { ""type"": ""ice"", ""x"": 1, ""y"": 1, ""mirror"": ""x"" } ] }"));
        }
    }
}
