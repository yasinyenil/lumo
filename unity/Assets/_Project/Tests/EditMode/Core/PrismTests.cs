using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class PrismTests
    {
        // Source fires north into a prism whose stem points south: light goes up the stem and splits east and west.
        static LevelData SplitLevel(Dir stem, bool isFixed = false) => TestLevels.Make(5, 7,
            PieceData.Source(2, 0, Dir.N),
            PieceData.Prism(2, 3, stem, isFixed),
            PieceData.Lamp(0, 3),
            PieceData.Lamp(4, 3));

        [Test]
        public void LightUpTheStemLightsBothSides()
        {
            var beam = new Board(SplitLevel(Dir.S)).Simulate();

            Assert.IsTrue(beam.IsSolved);
            Assert.AreEqual(BeamEnd.Split, beam.Segments[0].End);
            Assert.AreEqual(3, beam.Segments.Count);
        }

        [TestCase(Dir.N)]
        [TestCase(Dir.E)]
        [TestCase(Dir.W)]
        public void LightFromAnyOtherSideIsBlocked(Dir stem)
        {
            var beam = new Board(SplitLevel(stem)).Simulate();

            Assert.AreEqual(0, beam.SatisfiedLampCount);
            Assert.AreEqual(1, beam.Segments.Count);
            Assert.AreEqual(BeamEnd.Blocked, beam.Segments[0].End);
        }

        [Test]
        public void TapTurnsStemClockwise()
        {
            var board = new Board(SplitLevel(Dir.W));

            Assert.IsTrue(board.TryApply(Move.Rotate(1)));
            Assert.AreEqual((int)Dir.N, board.GetState(1));
            board.TryApply(Move.Rotate(1));
            board.TryApply(Move.Rotate(1));
            Assert.AreEqual((int)Dir.S, board.GetState(1));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void FixedPrismCannotTurn()
        {
            var board = new Board(SplitLevel(Dir.W, isFixed: true));

            Assert.IsFalse(board.TryApply(Move.Rotate(1)));
        }

        [Test]
        public void BranchesKeepTheirFogCount()
        {
            // One fog before the prism: each branch may cross no more fog, so the east branch fades and the west one is clear.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(2, 0, Dir.N),
                PieceData.Fog(2, 1),
                PieceData.Prism(2, 3, Dir.S),
                PieceData.Fog(3, 3),
                PieceData.Lamp(0, 3),
                PieceData.Lamp(4, 3));

            var beam = new Board(level).Simulate();

            Assert.AreEqual(1, beam.SatisfiedLampCount);
            Assert.AreNotEqual(LightColor.None, beam.ReceivedAt(4));
            Assert.AreEqual(LightColor.None, beam.ReceivedAt(5));
        }

        [Test]
        public void SplitBeamsThatMeetDoNotLoopForever()
        {
            // The branches run around a ring of fixed mirrors in opposite directions and come back into the prism's sides.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(2, 0, Dir.N),
                PieceData.Prism(2, 3, Dir.S),
                PieceData.Mirror(0, 3, 1, isFixed: true),
                PieceData.Mirror(0, 6, 0, isFixed: true),
                PieceData.Mirror(4, 3, 0, isFixed: true),
                PieceData.Mirror(4, 6, 1, isFixed: true),
                PieceData.Lamp(2, 6));

            var beam = new Board(level).Simulate();

            Assert.IsTrue(beam.IsSolved);
            Assert.Less(beam.Segments.Count, 20);
        }

        [Test]
        public void SolverCountsPrismTurns()
        {
            var r = Solver.Solve(SplitLevel(Dir.E));

            Assert.AreEqual(1, r.Par);
            r = Solver.Solve(SplitLevel(Dir.W));
            Assert.AreEqual(3, r.Par);
        }

        [Test]
        public void JsonPrismDefaultsToStemSouthAndMovable()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""03-99"", ""island"": 3, ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""prism"", ""x"": 1, ""y"": 1 },
                { ""type"": ""prism"", ""x"": 2, ""y"": 2, ""dir"": ""E"", ""fixed"": true } ] }");

            Assert.AreEqual(PieceType.Prism, level.Pieces[0].Type);
            Assert.AreEqual((int)Dir.S, level.Pieces[0].InitialState);
            Assert.IsTrue(level.Pieces[0].CanTouch);
            Assert.AreEqual((int)Dir.E, level.Pieces[1].InitialState);
            Assert.IsFalse(level.Pieces[1].CanTouch);
        }
    }
}
