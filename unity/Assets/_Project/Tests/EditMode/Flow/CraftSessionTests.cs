using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumo.Core.Explore;
using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    /// <summary>The workshop table (docs/v3/01 "Atölye"): choosing, the steps, and that nothing is lost by leaving.</summary>
    public class CraftSessionTests
    {
        const string Json = @"{
          ""id"": ""t"",
          ""zones"": [ { ""id"": ""koy"" } ],
          ""items"": [
            { ""id"": ""s1"", ""item"": ""yosun"", ""zone"": ""koy"" },
            { ""id"": ""s2"", ""item"": ""sicak-su"", ""zone"": ""koy"" },
            { ""id"": ""s3"", ""item"": ""kabuk"", ""zone"": ""koy"" } ],
          ""recipes"": [ { ""id"": ""r"", ""inputs"": [""yosun"", ""sicak-su""], ""steps"": [""heat"", ""pour""], ""output"": ""cay"" } ],
          ""quests"": [ { ""id"": ""QST_T_01"", ""zone"": ""koy"", ""needs"": [""item:cay""] } ]
        }";

        static (IslandData, WorldState, CraftSession) New(params string[] picks)
        {
            var island = IslandJson.Parse(Json);
            var state = new WorldState(island);
            foreach (var spawn in picks) Assert.IsTrue(state.Apply(WorldEvent.Pick(spawn)), spawn);
            return (island, state, new CraftSession(island, state));
        }

        static void Finish(CraftSession session, List<WorldChange> changes = null)
        {
            int taps = session.Steps.Count * CraftSession.TapsPerStep;
            for (int i = 0; i < taps; i++)
                Assert.AreEqual(i == taps - 1, session.Tap(changes), $"tap {i}");
        }

        [Test]
        public void OnlyWhatTheBagHoldsGoesOnTheTable()
        {
            var (_, _, session) = New("s1", "s2");
            Assert.IsTrue(session.Add("yosun"));
            Assert.IsFalse(session.Add("yosun"), "only one in the bag");
            Assert.IsFalse(session.Add("kabuk"), "none in the bag");
            Assert.IsFalse(session.CanStart, "one thing is not a mix");
            Assert.IsTrue(session.Add("sicak-su"));
            Assert.IsTrue(session.CanStart);
            Assert.IsTrue(session.RemoveAt(0));
            Assert.AreEqual(1, session.Left("yosun"));
            CollectionAssert.AreEqual(new[] { "sicak-su" }, session.Slots);
        }

        [Test]
        public void ARecipeIsMadeThroughItsSteps()
        {
            var (_, state, session) = New("s1", "s2");
            session.Add("sicak-su");
            session.Add("yosun");
            Assert.IsTrue(session.Start());
            CollectionAssert.AreEqual(new[] { "heat", "pour" }, session.Steps);
            Assert.AreEqual("heat", session.CurrentStep);

            // Leaving in the middle spends nothing.
            session.Tap();
            Assert.AreEqual(1, state.Count("yosun"));

            session.Again();
            session.Add("yosun");
            session.Add("sicak-su");
            session.Start();
            var changes = new List<WorldChange>();
            Finish(session, changes);
            Assert.AreEqual(CraftPhase.Done, session.Phase);
            Assert.AreEqual("cay", session.Made);
            Assert.AreEqual(1, state.Count("cay"));
            Assert.AreEqual(0, state.Count("yosun"));
            Assert.IsTrue(changes.Any(c => c.Kind == WorldChangeKind.Crafted && c.Id == "r"));
            Assert.IsFalse(session.Tap(), "done is done");
        }

        [Test]
        public void AnythingElseIsAnOddMixWithOneStep()
        {
            var (_, state, session) = New("s1", "s3");
            session.Add("yosun");
            session.Add("kabuk");
            session.Start();
            CollectionAssert.AreEqual(new[] { CraftSession.OddStep }, session.Steps);
            Finish(session);
            Assert.IsTrue(ExploreGuide.IsOddMix(session.Made), session.Made);
            Assert.AreEqual(1, state.OddMixes.Count);
            Assert.AreEqual(0, state.Count("kabuk"));
        }

        [Test]
        public void ACardFillsTheTableWhenTheBagHasItsIngredients()
        {
            var (island, _, session) = New("s1");
            var cards = session.Cards();
            Assert.AreEqual(1, cards.Count, "the islander's wish shows the recipe");
            Assert.IsFalse(session.Fill(cards[0]), "no hot water yet");

            var (_, _, ready) = New("s1", "s2");
            ready.Add("yosun");
            Assert.IsTrue(ready.Fill(island.Recipe("r")));
            CollectionAssert.AreEquivalent(new[] { "yosun", "sicak-su" }, ready.Slots);
        }

        [Test]
        public void EveryStepHasATextInBothLanguages()
        {
            var loc = Repo.Loc();
            Assert.IsTrue(loc.IsComplete(ExploreGuide.StepKey(CraftSession.OddStep)));
            foreach (var file in Directory.GetFiles(Path.Combine(Repo.Assets, "Islands"), "*.json"))
                foreach (var r in IslandJson.Parse(File.ReadAllText(file)).Recipes)
                    foreach (var step in r.Steps)
                        Assert.IsTrue(loc.IsComplete(ExploreGuide.StepKey(step)), $"{Path.GetFileName(file)}: {r.Id} step {step}");
        }
    }
}
