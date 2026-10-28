using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class GlassTests
    {
        // Source fires east along y = 3 to a red lamp; a red glass waits off the beam at (2,0).
        static LevelData RedLampLevel(bool glassOnBeam = false, bool isFixed = false) => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Glass(2, glassOnBeam ? 3 : 0, LightColor.Red, isFixed),
            PieceData.Lamp(4, 3, LightColor.Red));

        [Test]
        public void WhiteLightDoesNotSatisfyColoredLamp()
        {
            var beam = new Board(RedLampLevel()).Simulate();

            Assert.AreEqual(LightColor.White, beam.ReceivedAt(2));
            Assert.IsFalse(beam.IsSolved);
        }

        [Test]
        public void GlassPaintsTheBeam()
        {
            var beam = new Board(RedLampLevel(glassOnBeam: true)).Simulate();

            Assert.AreEqual(LightColor.Red, beam.ReceivedAt(2));
            Assert.IsTrue(beam.IsSolved);
            Assert.AreEqual(BeamEnd.Recolored, beam.Segments[0].End);
        }

        [Test]
        public void CarryingGlassOntoTheBeamSolves()
        {
            var board = new Board(RedLampLevel());

            Assert.IsTrue(board.TryApply(Move.Place(1, 3 * 5 + 2)));

            Assert.AreEqual(1, board.MoveCount);
            Assert.AreEqual((2, 3), board.PositionOf(1));
            Assert.AreEqual(1, board.PieceAt(2, 3));
            Assert.AreEqual(-1, board.PieceAt(2, 0));
            Assert.IsTrue(board.IsSolved);
        }

        [Test]
        public void GlassCannotBeCarriedOntoAPieceOrAnotherGlassOrItsOwnCell()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Glass(2, 0, LightColor.Red),
                PieceData.Glass(3, 0, LightColor.Blue),
                PieceData.Lamp(4, 3, LightColor.Red));
            var board = new Board(level);

            Assert.IsFalse(board.TryApply(Move.Place(1, 3 * 5 + 4)), "onto the lamp");
            Assert.IsFalse(board.TryApply(Move.Place(1, 3)), "onto the other glass");
            Assert.IsFalse(board.TryApply(Move.Place(1, 2)), "onto its own cell");
            Assert.IsFalse(board.TryApply(Move.Place(1, 99)), "outside the grid");
            Assert.IsFalse(board.TryApply(Move.Rotate(1)), "a glass is carried, not tapped");
            Assert.AreEqual(0, board.MoveCount);
        }

        [Test]
        public void FixedGlassCannotBeCarried()
        {
            var board = new Board(RedLampLevel(isFixed: true));

            Assert.IsFalse(board.TryApply(Move.Place(1, 3 * 5 + 2)));
        }

        [Test]
        public void UndoPutsGlassBack()
        {
            var board = new Board(RedLampLevel());
            board.TryApply(Move.Place(1, 3 * 5 + 2));

            Assert.IsTrue(board.Undo());

            Assert.AreEqual((2, 0), board.PositionOf(1));
            Assert.IsFalse(board.IsSolved);
        }

        [Test]
        public void CarryingGlassTicksRotors()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Glass(2, 0, LightColor.Red),
                PieceData.Rotor(4, 0, 0, running: true),
                PieceData.Lamp(4, 3, LightColor.Red));
            var board = new Board(level);

            board.TryApply(Move.Place(1, 3 * 5 + 2));

            Assert.AreEqual(RotorState.Encode(1, true), board.GetState(2));
        }

        [Test]
        public void TwoColorsMixAtTheLamp()
        {
            // A prism sends the beam around a ring of fixed mirrors both ways: once through red, once through yellow.
            var level = TestLevels.Make(5, 7,
                PieceData.Source(2, 0, Dir.N),
                PieceData.Prism(2, 3, Dir.S),
                PieceData.Mirror(0, 3, 1, isFixed: true),
                PieceData.Mirror(0, 6, 0, isFixed: true),
                PieceData.Mirror(4, 3, 0, isFixed: true),
                PieceData.Mirror(4, 6, 1, isFixed: true),
                PieceData.Lamp(2, 6, LightColor.Orange),
                PieceData.Glass(1, 3, LightColor.Red, isFixed: true),
                PieceData.Glass(3, 3, LightColor.Yellow, isFixed: true));

            var beam = new Board(level).Simulate();

            Assert.AreEqual(LightColor.Orange, beam.ReceivedAt(6));
            Assert.IsTrue(beam.IsSolved);
        }

        [Test]
        public void SolverCarriesGlass()
        {
            var r = Solver.Solve(RedLampLevel());

            Assert.IsTrue(r.Solvable);
            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(MoveKind.Place, r.Solution[0].Kind);
            Assert.AreEqual(3, r.OptimalSolvedStates, "any of the three empty cells on the beam works");
        }

        [Test]
        public void JsonGlassNeedsAColorThatIsNotWhite()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""04-99"", ""island"": 4, ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""glass"", ""x"": 1, ""y"": 2, ""color"": ""blue"" } ] }");
            Assert.AreEqual(PieceType.Glass, level.Pieces[0].Type);
            Assert.AreEqual(LightColor.Blue, level.Pieces[0].Color);
            Assert.IsTrue(level.Pieces[0].CanCarry);
            Assert.AreEqual(2 * 5 + 1, level.InitialStateOf(0));

            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""04-99"", ""size"": { ""w"": 5, ""h"": 7 },
                ""pieces"": [ { ""type"": ""glass"", ""x"": 1, ""y"": 2 } ] }"));
            Assert.Throws<LevelFormatException>(() => LevelJson.Parse(@"{ ""id"": ""04-99"", ""size"": { ""w"": 5, ""h"": 7 },
                ""pieces"": [ { ""type"": ""glass"", ""x"": 1, ""y"": 2, ""color"": ""white"" } ] }"));
        }

        // Same as RedLampLevel, but glass may only go onto two pedestals: one on the beam, one off it.
        static LevelData SlotLevel() => TestLevels.Make(5, 7,
            PieceData.Source(0, 3, Dir.E),
            PieceData.Slot(2, 0),
            PieceData.Glass(2, 0, LightColor.Red),
            PieceData.Lamp(4, 3, LightColor.Red),
            PieceData.Slot(3, 3),
            PieceData.Slot(0, 6));

        [Test]
        public void WithSlotsGlassGoesOnlyOntoSlots()
        {
            var board = new Board(SlotLevel());

            Assert.IsFalse(board.TryApply(Move.Place(2, 3 * 5 + 2)), "empty cell that is not a slot");
            Assert.IsTrue(board.TryApply(Move.Place(2, 3 * 5 + 3)));
            Assert.IsTrue(board.IsSolved, "light passes over a slot and through the glass on it");
            Assert.AreEqual(2, board.PieceAt(3, 3), "the glass, not the slot under it");
            Assert.AreEqual(1, board.PieceAt(2, 0), "the slot it left");
            Assert.IsTrue(board.TryApply(Move.Place(2, 0 * 5 + 2)), "back to where it started");
        }

        [Test]
        public void TwoGlassesCannotShareASlot()
        {
            var level = SlotLevel();
            level.Pieces.Add(PieceData.Glass(0, 6, LightColor.Blue));
            var board = new Board(level);

            Assert.IsFalse(board.TryApply(Move.Place(2, 6 * 5 + 0)));
        }

        [Test]
        public void SolverOnlyTriesSlots()
        {
            var r = Solver.Solve(SlotLevel());

            Assert.AreEqual(1, r.Par);
            Assert.AreEqual(1, r.OptimalSolvedStates);
            Assert.AreEqual(Move.Place(2, 3 * 5 + 3), r.Solution[0]);
        }

        [Test]
        public void JsonReadsSlot()
        {
            var level = LevelJson.Parse(@"{ ""id"": ""04-99"", ""size"": { ""w"": 5, ""h"": 7 }, ""pieces"": [
                { ""type"": ""slot"", ""x"": 1, ""y"": 2 }, { ""type"": ""glass"", ""x"": 1, ""y"": 2, ""color"": ""red"" } ] }");

            Assert.AreEqual(PieceType.Slot, level.Pieces[0].Type);
            Assert.IsTrue(level.HasSlots);
            Assert.DoesNotThrow(() => new Board(level));
        }

        [Test]
        public void GlassOverlappingAPieceIsRejected()
        {
            Assert.Throws<LevelFormatException>(() =>
                new Board(TestLevels.Make(5, 7, PieceData.Source(0, 3, Dir.E), PieceData.Glass(0, 3, LightColor.Red))));
        }
    }
}
