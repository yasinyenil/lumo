using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class PortalTests
    {
        // A wall cuts row 3; the beam enters portal A at (1,3) and leaves its partner at (2,5), still heading east.
        static LevelData PortalLevel(bool isFixed = true) => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Portal(1, 3, "A"),
            PieceData.Wall(3, 3),
            PieceData.Portal(2, 5, "A", isFixed),
            PieceData.Lamp(4, 5));

        [Test]
        public void LightLeavesThePartnerInTheSameDirection()
        {
            var beam = new Board(PortalLevel()).Simulate();

            Assert.IsTrue(beam.IsSolved);
            Assert.AreEqual(BeamEnd.Teleported, beam.Segments[0].End);
            Assert.AreEqual(2, beam.Segments[1].StartX);
            Assert.AreEqual(5, beam.Segments[1].StartY);
            Assert.AreEqual(Dir.E, beam.Segments[1].Dir);
        }

        [Test]
        public void LightWorksBothWays()
        {
            // From the west into (2,5), out of (1,3) heading west, back into the source's row.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(4, 5, Dir.W),
                PieceData.Portal(1, 3, "A"),
                PieceData.Portal(2, 5, "A"),
                PieceData.Lamp(0, 3));

            Assert.IsTrue(new Board(level).IsSolved);
        }

        [Test]
        public void MovablePortalIsCarriedLikeGlass()
        {
            var board = new Board(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Portal(1, 3, "A"),
                PieceData.Wall(3, 3),
                PieceData.Portal(2, 0, "A", isFixed: false),
                PieceData.Lamp(4, 5)));
            Assert.IsFalse(board.IsSolved);

            Assert.IsTrue(board.TryApply(Move.Place(3, 5 * 5 + 1)));

            Assert.IsTrue(board.IsSolved);
            Assert.IsFalse(board.TryApply(Move.Place(1, 0)), "the fixed partner stays put");
        }

        [Test]
        public void PortalLoopsDoNotHang()
        {
            // Two fixed mirrors bounce the beam back into the portal it came out of.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 0, Dir.N),
                PieceData.Portal(0, 3, "A"),
                PieceData.Portal(4, 3, "A"),
                PieceData.Mirror(4, 6, 1, isFixed: true),
                PieceData.Mirror(0, 6, 0, isFixed: true),
                PieceData.Lamp(2, 6));

            var beam = new Board(level).Simulate();

            Assert.IsTrue(beam.IsSolved);
            Assert.Less(beam.Segments.Count, 30);
        }

        [Test]
        public void UnpairedPortalIsRejected()
        {
            Assert.Throws<LevelFormatException>(() => new Board(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E), PieceData.Portal(1, 3, "A"))));
            Assert.Throws<LevelFormatException>(() => new Board(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E), PieceData.Portal(1, 3, "A"), PieceData.Portal(2, 3, "A"),
                PieceData.Portal(3, 3, "A"))));
        }

        [Test]
        public void SolverCarriesAPortal()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Portal(1, 3, "A"),
                PieceData.Wall(3, 3),
                PieceData.Portal(2, 0, "A", isFixed: false),
                PieceData.Slot(2, 0),
                PieceData.Slot(1, 5),
                PieceData.Slot(1, 1),
                PieceData.Lamp(4, 5));

            var r = Solver.Solve(level);

            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(Move.Place(3, 5 * 5 + 1), r.Solution[0]);
        }

        [Test]
        public void JsonPortalNeedsAPairAndIsFixedByDefault()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""06-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""portal"", ""x"": 1, ""y"": 1, ""pair"": ""A"" },
                { ""type"": ""portal"", ""x"": 3, ""y"": 1, ""pair"": ""A"", ""fixed"": false } ] }");

            Assert.AreEqual("A", level.Pieces[0].Pair);
            Assert.IsFalse(level.Pieces[0].CanCarry);
            Assert.IsTrue(level.Pieces[1].CanCarry);

            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""06-99"", ""size"": { ""w"": 5, ""h"": 7 },
                ""pieces"": [ { ""type"": ""portal"", ""x"": 1, ""y"": 1 } ] }"));
        }
    }
}
