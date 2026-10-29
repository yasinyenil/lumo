using System.Linq;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class WardrobeTests
    {
        static ProfileData Player(int dust)
        {
            var p = Progression.NewProfile("p1", "NICK_01", AgeBand.ThirteenPlus);
            p.Dust = dust;
            return p;
        }

        [Test]
        public void DefaultIsOwnedAndWorn()
        {
            var p = Player(0);
            Assert.IsTrue(Wardrobe.Owns(p, Wardrobe.Default));
            Assert.AreEqual(Wardrobe.Default, Wardrobe.Worn(p));
        }

        [Test]
        public void DustCostumesCostDustOnce()
        {
            var p = Player(250);
            Assert.AreEqual(BuyResult.NotEnoughDust, Wardrobe.TryBuy(p, "crown"));
            Assert.IsFalse(Wardrobe.Wear(p, "captain"), "not owned yet");
            Assert.AreEqual(BuyResult.Bought, Wardrobe.TryBuy(p, "captain"));
            Assert.AreEqual(150, p.Dust);
            Assert.AreEqual(BuyResult.AlreadyOwned, Wardrobe.TryBuy(p, "captain"));
            Assert.AreEqual(150, p.Dust);
            Assert.IsTrue(Wardrobe.Wear(p, "captain"));
            Assert.AreEqual("captain", Wardrobe.Worn(p));
        }

        [Test]
        public void StoreCostumesAreNeverSoldForDustNorShownUntilOwned()
        {
            var p = Player(10_000);
            Assert.AreEqual(BuyResult.NotForDust, Wardrobe.TryBuy(p, "pirate"));
            Assert.AreEqual(BuyResult.NotForDust, Wardrobe.TryBuy(p, "gold"));
            Assert.AreEqual(10_000, p.Dust);
            var shown = Wardrobe.Shown(p).Select(c => c.Id).ToList();
            CollectionAssert.AreEqual(new[] { "default", "captain", "flowers", "scarf", "crown" }, shown);
            p.Costumes.Add("pirate"); // bought in the store one day
            CollectionAssert.Contains(Wardrobe.Shown(p).Select(c => c.Id).ToList(), "pirate");
        }

        [Test]
        public void FourCostumesForDustBetween100And400()
        {
            var dust = Wardrobe.All.Where(c => c.Source == CostumeSource.Dust).ToList();
            Assert.AreEqual(4, dust.Count, "docs/11: four costumes can be earned without money");
            Assert.IsTrue(dust.All(c => c.Price >= 100 && c.Price <= 400));
            Assert.AreEqual(Wardrobe.All.Length, Wardrobe.All.Select(c => c.Id).Distinct().Count());
        }

        [Test]
        public void AnUnknownWornCostumeFallsBackToTheDefault()
        {
            var p = Player(0);
            p.Costume = "pirate";
            Assert.AreEqual(Wardrobe.Default, Wardrobe.Worn(p));
        }
    }

    public class ShoreTests
    {
        static ProfileData Player(int dust)
        {
            var p = Progression.NewProfile("p1", "NICK_01", AgeBand.Under13);
            p.Dust = dust;
            return p;
        }

        [Test]
        public void KeepsakesComeFromRestoredIslands()
        {
            var p = Player(1000);
            Assert.IsFalse(Shore.Owns(p, "coral"));
            Assert.AreEqual(BuyResult.NotForDust, Shore.TryBuy(p, "coral"));
            p.Record("01-15").Solved = true;
            Assert.IsTrue(Shore.Owns(p, "coral"));
            Assert.IsFalse(Shore.Owns(p, "pumpkin"));
            Assert.AreEqual(1000, p.Dust);
        }

        [Test]
        public void DecorationsAreBoughtOnceAndPlacedAnywhere()
        {
            var p = Player(100);
            Assert.IsFalse(Shore.Place(p, 0, "flower"), "not owned");
            Assert.AreEqual(BuyResult.Bought, Shore.TryBuy(p, "flower"));
            Assert.AreEqual(60, p.Dust);
            Assert.AreEqual(BuyResult.NotEnoughDust, Shore.TryBuy(p, "palm"));
            Assert.IsTrue(Shore.Place(p, 0, "flower"));
            Assert.IsTrue(Shore.Place(p, 7, "flower"), "the same item may stand twice");
            Assert.IsFalse(Shore.Place(p, 8, "flower"));
            var layout = Shore.Layout(p);
            Assert.AreEqual(Shore.Slots, layout.Length);
            Assert.AreEqual(("flower", "", "flower"), (layout[0], layout[1], layout[7]));
            Assert.IsTrue(Shore.Place(p, 0, ""));
            Assert.AreEqual("", Shore.Layout(p)[0]);
        }

        [Test]
        public void EveryIslandHasOneKeepsake()
        {
            for (int island = 1; island <= Progression.IslandCount; island++)
                Assert.AreEqual(1, Shore.All.Count(i => i.Source == ShoreSource.Keepsake && i.Island == island), $"island {island}");
            Assert.AreEqual(Shore.All.Length, Shore.All.Select(i => i.Id).Distinct().Count());
        }

        [Test]
        public void CostumesAndShoreSurviveTheSaveFile()
        {
            var save = new SaveData { ActiveProfileId = "p1" };
            var p = Player(500);
            save.Profiles.Add(p);
            Wardrobe.TryBuy(p, "scarf");
            Wardrobe.Wear(p, "scarf");
            Shore.TryBuy(p, "lamp");
            Shore.Place(p, 3, "lamp");

            var back = SaveJson.Read(SaveJson.Write(save)).ActiveProfile;
            Assert.AreEqual("scarf", Wardrobe.Worn(back));
            Assert.IsTrue(Shore.Owns(back, "lamp"));
            Assert.AreEqual("lamp", Shore.Layout(back)[3]);
            Assert.AreEqual(50, back.Dust);
        }
    }
}
