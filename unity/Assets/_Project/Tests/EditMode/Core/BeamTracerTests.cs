using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class BeamTracerTests
    {
        static BeamResult Trace(LevelData level) => new Board(level).Simulate();

        [TestCase(Dir.N, 0, 1)]
        [TestCase(Dir.E, 1, 0)]
        [TestCase(Dir.S, 0, -1)]
        [TestCase(Dir.W, -1, 0)]
        public void DirDeltas(Dir d, int dx, int dy)
        {
            Assert.AreEqual(dx, d.Dx());
            Assert.AreEqual(dy, d.Dy());
        }

        [Test]
        public void RotateCwCyclesThroughAllDirections()
        {
            Assert.AreEqual(Dir.E, Dir.N.RotateCw());
            Assert.AreEqual(Dir.S, Dir.E.RotateCw());
            Assert.AreEqual(Dir.W, Dir.S.RotateCw());
            Assert.AreEqual(Dir.N, Dir.W.RotateCw());
        }

        [TestCase(Dir.N, 0, Dir.E)]
        [TestCase(Dir.E, 0, Dir.N)]
        [TestCase(Dir.S, 0, Dir.W)]
        [TestCase(Dir.W, 0, Dir.S)]
        [TestCase(Dir.N, 1, Dir.W)]
        [TestCase(Dir.W, 1, Dir.N)]
        [TestCase(Dir.S, 1, Dir.E)]
        [TestCase(Dir.E, 1, Dir.S)]
        public void MirrorReflects(Dir incoming, int state, Dir expected)
        {
            Assert.AreEqual(expected, Mirror.Reflect(incoming, state));
        }

        [Test]
        public void StraightBeamLightsLampAndExitsGrid()
        {
            var r = Trace(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E), PieceData.Lamp(4, 3)));

            Assert.IsTrue(r.IsSolved);
            Assert.AreEqual(1, r.Segments.Count);
            Assert.AreEqual(BeamEnd.Exited, r.Segments[0].End);
            Assert.AreEqual(5, r.Segments[0].EndX);
        }

        [Test]
        public void WallBlocksBeam()
        {
            var r = Trace(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E), PieceData.Wall(2, 3), PieceData.Lamp(4, 3)));

            Assert.IsFalse(r.IsSolved);
            Assert.AreEqual(BeamEnd.Blocked, r.Segments[0].End);
            Assert.AreEqual(2, r.Segments[0].EndX);
        }

        [Test]
        public void SourceBlocksAnotherBeam()
        {
            var r = Trace(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Source(2, 3, Dir.N),
                PieceData.Lamp(4, 3)));

            Assert.AreEqual(LightColor.None, r.ReceivedAt(2));
        }

        [Test]
        public void BeamPassesThroughLamps()
        {
            var r = Trace(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Lamp(2, 3),
                PieceData.Lamp(4, 3)));

            Assert.IsTrue(r.IsSolved);
            Assert.AreEqual(2, r.SatisfiedLampCount);
        }

        [Test]
        public void MirrorTurnsBeamAndStartsNewSegment()
        {
            var r = Trace(TestLevels.Make(5, 7,
                PieceData.Source(0, 0, Dir.E),
                PieceData.Mirror(3, 0, 0),
                PieceData.Lamp(3, 5)));

            Assert.IsTrue(r.IsSolved);
            Assert.AreEqual(2, r.Segments.Count);
            Assert.AreEqual(BeamEnd.Reflected, r.Segments[0].End);
            Assert.AreEqual(Dir.N, r.Segments[1].Dir);
            Assert.AreEqual(3, r.Segments[1].StartX);
        }

        [Test]
        public void OneFogCellLetsBeamThrough()
        {
            var r = Trace(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E), PieceData.Fog(2, 3), PieceData.Lamp(4, 3)));

            Assert.IsTrue(r.IsSolved);
        }

        [Test]
        public void BeamFadesInSecondFogCell()
        {
            var r = Trace(TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Fog(1, 3),
                PieceData.Fog(2, 3),
                PieceData.Lamp(4, 3)));

            Assert.IsFalse(r.IsSolved);
            Assert.AreEqual(BeamEnd.Faded, r.Segments[0].End);
            Assert.AreEqual(2, r.Segments[0].EndX);
        }

        [Test]
        public void FogCountCarriesAcrossMirrors()
        {
            var r = Trace(TestLevels.Make(5, 7,
                PieceData.Source(0, 0, Dir.E),
                PieceData.Fog(1, 0),
                PieceData.Mirror(3, 0, 0),
                PieceData.Fog(3, 2),
                PieceData.Lamp(3, 5)));

            Assert.IsFalse(r.IsSolved);
            Assert.AreEqual(BeamEnd.Faded, r.Segments[r.Segments.Count - 1].End);
        }

        [Test]
        public void ColoredLampNeedsMatchingColor()
        {
            var r = Trace(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E), PieceData.Lamp(4, 3, LightColor.Red)));

            Assert.IsFalse(r.IsSolved, "a white beam must not satisfy a red lamp");
        }

        [Test]
        public void ColorsMixAsBitmask()
        {
            Assert.AreEqual(LightColor.Orange, LightColors.Mix(LightColor.Red, LightColor.Yellow));
            Assert.AreEqual(LightColor.Green, LightColors.Mix(LightColor.Yellow, LightColor.Blue));
            Assert.AreEqual(LightColor.Purple, LightColors.Mix(LightColor.Red, LightColor.Blue));
            Assert.AreEqual(LightColor.White, LightColors.Mix(LightColor.Orange, LightColor.Blue));
            Assert.IsTrue(LightColors.Satisfies(LightColor.White, LightColor.Red));
            Assert.IsFalse(LightColors.Satisfies(LightColor.White, LightColor.None));
        }

        [Test]
        public void LevelWithoutLampsIsNeverSolved()
        {
            Assert.IsFalse(Trace(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E))).IsSolved);
        }
    }
}
