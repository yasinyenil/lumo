using System.Collections.Generic;
using System.Linq;
using Lumo.Core.Explore;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class ExploreCraftTests
    {
        // Shore with seaweed and shells, a village with a spring. Tea (seaweed + hot water) is what the grandmother
        // asks for; handing it in gives a recipe card and a shell, and opens the hill.
        const string Json = @"{
            ""id"": ""t"",
            ""zones"": [ { ""id"": ""shore"" }, { ""id"": ""hill"", ""opensWith"": ""quest:tea-for-tula"" } ],
            ""items"": [
                { ""id"": ""weed"", ""item"": ""seaweed"", ""zone"": ""shore"" },
                { ""id"": ""spring"", ""item"": ""hot-water"", ""zone"": ""shore"" },
                { ""id"": ""berry"", ""item"": ""berry"", ""zone"": ""hill"" }
            ],
            ""recipes"": [
                { ""id"": ""tea"", ""inputs"": [""seaweed"", ""hot-water""], ""steps"": [""heat"", ""pour""], ""output"": ""tea"" },
                { ""id"": ""jam"", ""inputs"": [""berry"", ""berry"", ""hot-water""], ""output"": ""jam"" }
            ],
            ""quests"": [
                { ""id"": ""tea-for-tula"", ""zone"": ""shore"", ""needs"": [""item:tea""], ""gives"": [""recipe:jam"", ""item:shell""] }
            ] }";

        static IslandData Island() => IslandJson.Parse(Json);

        static string[] Changes(WorldState s, WorldEvent e)
        {
            var changes = new List<WorldChange>();
            Assert.IsTrue(s.Apply(e, changes), e.ToString());
            return changes.Select(c => c.ToString()).ToArray();
        }

        [Test]
        public void PickingFillsTheBagUpToTheCap()
        {
            var s = new WorldState(Island());
            CollectionAssert.AreEqual(new[] { "ItemGained seaweed" }, Changes(s, WorldEvent.Pick("weed")));
            for (int i = 1; i < WorldState.ItemCap; i++) Assert.IsTrue(s.Apply(WorldEvent.Pick("weed")));
            Assert.AreEqual(WorldState.ItemCap, s.Count("seaweed"));
            Assert.IsFalse(s.Apply(WorldEvent.Pick("weed")), "the bag is full of it");
            Assert.IsFalse(s.Apply(WorldEvent.Pick("berry")), "the hill is closed");
            Assert.IsFalse(s.Apply(WorldEvent.Pick("nope")));
        }

        [Test]
        public void ARecipeUsesItsInputsAndGivesItsOutput()
        {
            var s = new WorldState(Island());
            Assert.IsFalse(s.Apply(WorldEvent.Craft("tea")), "nothing in the bag");
            s.Apply(WorldEvent.Pick("weed"));
            s.Apply(WorldEvent.Pick("spring"));
            CollectionAssert.AreEqual(
                new[] { "ItemSpent seaweed", "ItemSpent hot-water", "Crafted tea", "ItemGained tea" },
                Changes(s, WorldEvent.Craft("tea")));
            Assert.AreEqual(0, s.Count("seaweed"));
            Assert.AreEqual(1, s.Count("tea"));
            Assert.IsTrue(s.HasCrafted("tea"));
        }

        [Test]
        public void InputOrderDoesNotMatterButAmountsDo()
        {
            var island = Island();
            Assert.AreEqual("tea", Crafting.Combine(island.Recipes, new[] { "hot-water", "seaweed" }).Recipe.Id);
            Assert.AreEqual("jam", Crafting.Combine(island.Recipes, new[] { "berry", "hot-water", "berry" }).Recipe.Id);
            Assert.IsNull(Crafting.Combine(island.Recipes, new[] { "berry", "hot-water" }).Recipe, "jam takes two berries");
        }

        [Test]
        public void AWrongMixIsAnOddMixNotAnError()
        {
            var s = new WorldState(Island());
            s.Apply(WorldEvent.Pick("weed"));
            s.Apply(WorldEvent.Pick("weed"));
            var changes = new List<WorldChange>();
            Assert.IsTrue(s.Mix(new[] { "seaweed", "seaweed" }, changes));
            Assert.AreEqual(WorldChangeKind.OddMix, changes.Last().Kind);
            StringAssert.StartsWith("odd-", changes.Last().Id);
            Assert.AreEqual(0, s.Count("seaweed"), "the ingredients are used up");
            Assert.AreEqual(1, s.OddMixes.Count);

            // The same inputs always give the same odd mix, and it is collected once.
            s.Apply(WorldEvent.Pick("weed"));
            s.Apply(WorldEvent.Pick("weed"));
            Assert.IsTrue(s.Mix(new[] { "seaweed", "seaweed" }));
            Assert.AreEqual(1, s.OddMixes.Count);
            Assert.AreEqual(changes.Last().Id, Crafting.Combine(Island().Recipes, new[] { "seaweed", "seaweed" }).OddMix);
        }

        [Test]
        public void MixNeedsTheInputsInTheBagAndASensibleNumberOfThem()
        {
            var s = new WorldState(Island());
            s.Apply(WorldEvent.Pick("weed"));
            Assert.IsFalse(s.Mix(new[] { "seaweed" }), "one thing is not a mix");
            Assert.IsFalse(s.Mix(new[] { "seaweed", "seaweed" }), "only one in the bag");
            Assert.IsFalse(s.Mix(new[] { "seaweed", "hot-water" }));
            Assert.IsFalse(s.Mix(new[] { "seaweed", "seaweed", "seaweed", "seaweed", "seaweed" }));
            Assert.AreEqual(1, s.Count("seaweed"), "a refused mix uses nothing");
        }

        [Test]
        public void AQuestTakesItsItemsGivesItsGiftsAndOpensTheZone()
        {
            var s = new WorldState(Island());
            Assert.IsFalse(s.Apply(WorldEvent.Quest("tea-for-tula")), "no tea yet");
            s.Apply(WorldEvent.Pick("weed"));
            s.Apply(WorldEvent.Pick("spring"));
            s.Apply(WorldEvent.Craft("tea"));

            CollectionAssert.AreEqual(
                new[] { "ItemSpent tea", "QuestDone tea-for-tula", "RecipeLearned jam", "ItemGained shell", "ZoneOpened hill" },
                Changes(s, WorldEvent.Quest("tea-for-tula")));
            Assert.AreEqual(0, s.Count("tea"));
            Assert.AreEqual(1, s.Count("shell"));
            CollectionAssert.AreEqual(new[] { "jam" }, s.KnownRecipes);
            Assert.IsFalse(s.Apply(WorldEvent.Quest("tea-for-tula")), "done only once");
            Assert.IsTrue(s.Apply(WorldEvent.Pick("berry")), "the hill is open now");
        }

        [Test]
        public void TheHelpPlaysTheWholeIsland()
        {
            var island = Island();
            CollectionAssert.IsEmpty(WorldSolver.Check(island));

            var s = new WorldState(island);
            var steps = new List<string>();
            for (var e = WorldSolver.NextStep(island, s); e != null; e = WorldSolver.NextStep(island, s))
            {
                steps.Add(e.Value.ToString());
                Assert.IsTrue(s.Apply(e.Value), e.Value.ToString());
                Assert.Less(steps.Count, 50);
            }
            CollectionAssert.AreEqual(new[]
            {
                "Pick weed", "Pick spring", "Craft tea", "Quest tea-for-tula",
                "Pick spring", "Pick berry", "Pick berry", "Craft jam",
            }, steps);
            Assert.IsTrue(s.IsComplete);
        }

        [Test]
        public void SaveAndRestoreKeepTheBagAndWhatWasMade()
        {
            var island = Island();
            var a = new WorldState(island);
            foreach (var e in new[] { "weed", "weed", "weed", "spring" }) a.Apply(WorldEvent.Pick(e));
            a.Mix(new[] { "seaweed", "seaweed" });
            a.Apply(WorldEvent.Craft("tea"));
            a.Apply(WorldEvent.Quest("tea-for-tula"));
            a.Apply(WorldEvent.Enter("hill"));
            a.Apply(WorldEvent.Pick("berry"));

            var save = a.Save();
            CollectionAssert.AreEqual(new[] { "berry", "shell" }, save.Items);
            save.Quests.Add("deleted-quest");
            save.Items.Add("");

            var b = new WorldState(island);
            b.Restore(save);
            Assert.AreEqual("hill", b.Zone);
            CollectionAssert.AreEqual(a.DoneQuests, b.DoneQuests);
            CollectionAssert.AreEqual(a.Crafted, b.Crafted);
            CollectionAssert.AreEqual(a.OddMixes, b.OddMixes);
            CollectionAssert.AreEqual(a.KnownRecipes, b.KnownRecipes);
            CollectionAssert.AreEqual(a.Bag(), b.Bag());
        }

        [Test]
        public void CheckFindsBrokenRecipesAndQuests()
        {
            Has(i => i.Recipe("tea").Inputs[0] = "moon-dust", "comes from nowhere");
            Has(i => i.Recipe("jam").Inputs.RemoveRange(1, 2), "2 to 4 inputs");
            Has(i => { var r = i.Recipe("jam"); r.Inputs.Clear(); r.Inputs.AddRange(new[] { "hot-water", "seaweed" }); }, "use the same inputs");
            Has(i => i.Quest("tea-for-tula").Needs.Add(new Ref(RefKind.Clue, "c9")), "needs unknown clue:c9");
            Has(i => i.Quest("tea-for-tula").Gives.Add(new Ref(RefKind.Quest, "tea-for-tula")), "cannot give");
            Has(i => i.Item("berry").Zone = "cloud", "unknown zone cloud");
            // The tea needs an ingredient that only grows behind the door the tea opens.
            Has(i => i.Item("spring").Zone = "hill", "Quest tea-for-tula can never be finished");
        }

        static void Has(System.Action<IslandData> breakIt, string text)
        {
            var island = Island();
            breakIt(island);
            var problems = WorldSolver.Check(island);
            Assert.IsTrue(problems.Any(p => p.Contains(text)), "expected '" + text + "' in: " + string.Join("; ", problems));
        }

        [Test]
        public void BadReferencesAreRejectedWhenReading()
        {
            Assert.IsFalse(Ref.TryParse("tea", out _));
            Assert.IsFalse(Ref.TryParse("smell:tea", out _));
            Assert.IsFalse(Ref.TryParse("item:", out _));
            Assert.IsTrue(Ref.TryParse("item:tea", out var r));
            Assert.AreEqual("item:tea", r.ToString());
            Assert.Throws<IslandFormatException>(() => IslandJson.Parse(@"{ ""id"": ""x"", ""zones"": [ { ""id"": ""a"", ""opensWith"": ""c3"" } ] }"));
        }
    }
}
