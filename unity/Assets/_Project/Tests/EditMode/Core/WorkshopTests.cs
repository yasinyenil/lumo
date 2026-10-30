using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class WorkshopTests
    {
        static ProfileData Player() => Progression.NewProfile("p1", "NICK_01", AgeBand.Under13);

        /// <summary>Lumo on the left shining east, a mirror that sends the light up to a lamp when flipped.</summary>
        static LevelData Simple()
        {
            var level = Workshop.Empty(1);
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Source, 0, 2));
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Mirror, 3, 2));
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Mirror, 3, 2), "flipped away from the lamp");
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Lamp, 3, 4));
            return level;
        }

        [Test]
        public void TapsPlaceTurnReplaceAndErase()
        {
            var level = Workshop.Empty(1);
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Source, 0, 2));
            Assert.AreEqual(Dir.E, level.Pieces[0].Dir);
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Source, 0, 2), "same tool turns it");
            Assert.AreEqual(Dir.S, level.Pieces[0].Dir);
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Wall, 0, 2), "another tool replaces it");
            Assert.AreEqual(PieceType.Wall, level.Pieces[0].Type);
            Assert.IsFalse(Workshop.Apply(level, WorkshopTool.Wall, 0, 2), "a wall has nothing to turn");
            Assert.IsTrue(Workshop.Apply(level, WorkshopTool.Erase, 0, 2));
            Assert.IsEmpty(level.Pieces);
            Assert.IsFalse(Workshop.Apply(level, WorkshopTool.Lamp, 7, 0), "outside");
        }

        [Test]
        public void ThePieceLimitHolds()
        {
            var level = Workshop.Empty(2);
            int placed = 0;
            for (int y = 0; y < Workshop.Height; y++)
                for (int x = 0; x < Workshop.Width; x++)
                    if (Workshop.Apply(level, WorkshopTool.Wall, x, y)) placed++;
            Assert.AreEqual(Workshop.MaxPieces, placed);
        }

        [Test]
        public void TheCheckExplainsWhatIsMissing()
        {
            var level = Workshop.Empty(1);
            Assert.AreEqual(WorkshopCheck.NoSource, Workshop.Check(level).check);
            Workshop.Apply(level, WorkshopTool.Source, 0, 2);
            Assert.AreEqual(WorkshopCheck.NoLamp, Workshop.Check(level).check);
            Workshop.Apply(level, WorkshopTool.Lamp, 6, 2);
            Assert.AreEqual(WorkshopCheck.NoMovable, Workshop.Check(level).check);
            Workshop.Apply(level, WorkshopTool.Mirror, 0, 0);
            Assert.AreEqual(WorkshopCheck.AlreadySolved, Workshop.Check(level).check, "the lamp is lit straight away");

            var simple = Simple();
            var (check, par) = Workshop.Check(simple);
            Assert.AreEqual(WorkshopCheck.Ok, check);
            Assert.Greater(par, 0);
        }

        [Test]
        public void DesignsSurviveTheSaveFileAndEarnNothing()
        {
            var save = new SaveData { ActiveProfileId = "p1" };
            var p = Player();
            save.Profiles.Add(p);
            var level = Simple();
            Workshop.Store(p, level);
            Workshop.Store(p, Workshop.Empty(2));
            Assert.AreEqual(1, p.Workshop.Count, "an empty board frees its slot");

            var back = SaveJson.Read(SaveJson.Write(save)).ActiveProfile;
            var loaded = Workshop.Load(back, 1);
            Assert.AreEqual(level.Pieces.Count, loaded.Pieces.Count);
            for (int i = 0; i < level.Pieces.Count; i++)
                Assert.AreEqual((level.Pieces[i].Type, level.Pieces[i].X, level.Pieces[i].Y, level.Pieces[i].Dir, level.Pieces[i].State),
                    (loaded.Pieces[i].Type, loaded.Pieces[i].X, loaded.Pieces[i].Y, loaded.Pieces[i].Dir, loaded.Pieces[i].State));

            loaded.Par = Workshop.Check(loaded).par;
            var outcome = Progression.Preview(back, loaded, loaded.Par);
            Assert.AreEqual(0, outcome.DustEarned);
            Assert.IsEmpty(back.Levels);
        }
    }
}
