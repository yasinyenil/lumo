using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class IntensityTests
    {
        [Test]
        public void BrightSourceStateIsItsFacing()
        {
            // Levels written before intensity existed keep the same states and hints.
            var p = PieceData.Source(0, 0, Dir.W, isFixed: false);
            Assert.AreEqual((int)Dir.W, p.InitialState);
            Assert.AreEqual(4, p.StateCount);
        }

        [Test]
        public void DimCyclesBrightSoftDimAndKeepsFacing()
        {
            int s = SourceState.Encode(Dir.E, Intensity.Bright);
            s = SourceState.Dim(s);
            Assert.AreEqual(Intensity.Soft, SourceState.Intensity(s));
            s = SourceState.Dim(s);
            Assert.AreEqual(Intensity.Dim, SourceState.Intensity(s));
            s = SourceState.Dim(s);
            Assert.AreEqual(Intensity.Bright, SourceState.Intensity(s));
            Assert.AreEqual(Dir.E, SourceState.Facing(s));
        }

        [Test]
        public void TurnKeepsIntensity()
        {
            int s = SourceState.Turn(SourceState.Encode(Dir.W, Intensity.Soft));
            Assert.AreEqual(Dir.N, SourceState.Facing(s));
            Assert.AreEqual(Intensity.Soft, SourceState.Intensity(s));
        }

        [Test]
        public void DimIsOnlyAllowedOnADimmableSource()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, intensity: Intensity.Bright, dimmable: true),
                PieceData.Source(0, 5, Dir.E, isFixed: false),
                PieceData.Lamp(4, 3));
            var board = new Board(level);

            Assert.IsFalse(board.IsLegal(Move.Dim(1)));
            Assert.IsFalse(board.IsLegal(Move.Rotate(0)), "a fixed dimmable source does not turn");
            Assert.IsTrue(board.TryApply(Move.Dim(0)));
            Assert.AreEqual(Intensity.Soft, board.Simulate().Segments[0].Intensity);
            Assert.AreEqual(1, board.MoveCount);
        }

        [Test]
        public void ARayKeepsItsIntensityThroughMirrorsAndPrisms()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, intensity: Intensity.Soft),
                PieceData.Mirror(2, 3, 0, isFixed: true),
                PieceData.Prism(2, 5, Dir.S, isFixed: true),
                PieceData.Lamp(0, 5));
            var beam = new Board(level).Simulate();

            foreach (var seg in beam.Segments) Assert.AreEqual(Intensity.Soft, seg.Intensity);
            Assert.AreEqual(Intensity.Soft, beam.IntensityAt(3));
        }

        [Test]
        public void SleepingPlantNeedsBrightLight()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, intensity: Intensity.Soft, dimmable: true),
                PieceData.Lamp(4, 3, needs: Intensity.Bright));
            var board = new Board(level);

            Assert.IsFalse(board.IsSolved, "soft light reaches the plant but does not wake it");
            board.TryApply(Move.Dim(0)); // soft -> dim
            board.TryApply(Move.Dim(0)); // dim -> bright
            Assert.IsTrue(board.IsSolved);
            Assert.AreEqual(2, Solver.Solve(level).Par);
        }

        [Test]
        public void SisliNeedsSoftLightAndStopsTheBeam()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, dimmable: true),
                PieceData.Sisli(2, 3),
                PieceData.Lamp(4, 3));
            var board = new Board(level);

            var beam = board.Simulate();
            Assert.IsFalse(beam.IsSatisfied(1), "bright light makes Sisli pull back");
            Assert.AreEqual(BeamEnd.Blocked, beam.Segments[0].End);
            Assert.AreEqual(2, beam.Segments[0].EndX);
            Assert.AreEqual(LightColor.None, beam.ReceivedAt(2), "light does not go past Sisli");

            board.TryApply(Move.Dim(0));
            Assert.IsTrue(board.Simulate().IsSatisfied(1));
            board.TryApply(Move.Dim(0));
            Assert.IsTrue(board.Simulate().IsSatisfied(1), "dim light is gentle enough too");
        }

        [Test]
        public void SisliInTheDarkIsNotSatisfied()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.N),
                PieceData.Sisli(2, 3),
                PieceData.Lamp(0, 6));

            Assert.IsFalse(new Board(level).IsSolved, "Sisli wants company: soft light, not none");
        }

        [Test]
        public void ShadeAllowsDarknessOrDimLightOnly()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, isFixed: false, dimmable: true),
                PieceData.Shade(2, 3),
                PieceData.Lamp(4, 3));
            var board = new Board(level);

            var beam = board.Simulate();
            Assert.IsFalse(beam.IsSatisfied(1), "bright light wakes the sleeper");
            Assert.IsTrue(beam.IsSatisfied(2), "light passes over the shade");

            board.TryApply(Move.Dim(0));
            Assert.IsFalse(board.Simulate().IsSatisfied(1), "soft is still too much");
            board.TryApply(Move.Dim(0));
            Assert.IsTrue(board.Simulate().IsSatisfied(1));

            var r = Solver.Solve(level);
            Assert.AreEqual(2, r.Par, "dimming twice calms the sleeper and still lights the lamp");
        }

        [Test]
        public void ShadeDoesNotCountAsTheOnlyGoal()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E, isFixed: false),
                PieceData.Shade(2, 3));

            Assert.IsTrue(LevelValidation.Validate(level).Errors.Contains("no lamp"));
        }

        [Test]
        public void JsonReadsIntensityPieces()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""06-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""source"", ""x"": 0, ""y"": 0, ""dir"": ""E"", ""intensity"": ""soft"", ""dimmable"": true },
                { ""type"": ""lamp"", ""x"": 4, ""y"": 0, ""needs"": ""bright"" },
                { ""type"": ""sisli"", ""x"": 2, ""y"": 2 },
                { ""type"": ""shade"", ""x"": 3, ""y"": 3 } ] }");

            Assert.AreEqual(Intensity.Soft, level.Pieces[0].Intensity);
            Assert.IsTrue(level.Pieces[0].CanDim);
            Assert.AreEqual(SourceState.Encode(Dir.E, Intensity.Soft), level.Pieces[0].InitialState);
            Assert.AreEqual(Intensity.Bright, level.Pieces[1].MinIntensity);
            Assert.AreEqual(PieceType.Sisli, level.Pieces[2].Type);
            Assert.AreEqual(PieceType.Shade, level.Pieces[3].Type);
            Assert.IsTrue(level.HasDimmer);
        }

        [Test]
        public void JsonRejectsUnknownIntensity()
        {
            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""06-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""source"", ""x"": 0, ""y"": 0, ""dir"": ""E"", ""intensity"": ""blinding"" } ] }"));
        }
    }
}
