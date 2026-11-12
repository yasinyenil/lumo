using System.IO;
using Lumo.Core.Explore;
using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    /// <summary>What the walking HUD tells the player (docs/v3/03) and that every island id it names has a text.</summary>
    public class ExploreGuideTests
    {
        const string Json = @"{
          ""id"": ""t"",
          ""zones"": [ { ""id"": ""kiyi"" }, { ""id"": ""koy"", ""opensWith"": ""clue:c2"" } ],
          ""clues"": [
            { ""id"": ""c1"", ""kind"": ""track"", ""zone"": ""kiyi"", ""needsLight"": true },
            { ""id"": ""c2"", ""kind"": ""sign"", ""zone"": ""kiyi"", ""needsLight"": true, ""after"": ""c1"" } ],
          ""items"": [
            { ""id"": ""s1"", ""item"": ""yosun"", ""zone"": ""kiyi"" },
            { ""id"": ""s2"", ""item"": ""sicak-su"", ""zone"": ""koy"" } ],
          ""recipes"": [ { ""id"": ""r"", ""inputs"": [""yosun"", ""sicak-su""], ""steps"": [""heat""], ""output"": ""cay"" } ],
          ""quests"": [ { ""id"": ""QST_T_01"", ""zone"": ""koy"", ""needs"": [""item:cay""] } ]
        }";

        static (IslandData, WorldState) New()
        {
            var island = IslandJson.Parse(Json);
            return (island, new WorldState(island));
        }

        [Test]
        public void TheGoalFollowsTheNextStep()
        {
            var (island, state) = New();
            var goal = ExploreGuide.Goal(island, state);
            Assert.AreEqual(ExploreGoalKind.Trail, goal.Kind);
            Assert.IsNull(goal.Quest, "the village quest is not known behind a closed gate");

            state.Apply(WorldEvent.Light("c1"));
            state.Apply(WorldEvent.Light("c2"));
            goal = ExploreGuide.Goal(island, state);
            Assert.AreEqual(ExploreGoalKind.Pick, goal.Kind);
            Assert.AreEqual("QST_T_01", goal.Quest);

            // Whatever is picked first, the card names a thing to pick until both are carried.
            while (goal.Kind == ExploreGoalKind.Pick)
            {
                Assert.That(goal.Item, Is.EqualTo("yosun").Or.EqualTo("sicak-su"));
                Assert.IsTrue(state.Apply(WorldSolver.NextStep(island, state).Value));
                goal = ExploreGuide.Goal(island, state);
            }
            Assert.AreEqual(ExploreGoalKind.Craft, goal.Kind);
            Assert.AreEqual("cay", goal.Item);

            state.Apply(WorldEvent.Craft("r"));
            goal = ExploreGuide.Goal(island, state);
            Assert.AreEqual(ExploreGoalKind.Give, goal.Kind);
            Assert.AreEqual("cay", goal.Item);
            Assert.AreEqual("QST_T_01", goal.Quest);

            state.Apply(WorldEvent.Quest("QST_T_01"));
            Assert.AreEqual(ExploreGoalKind.Done, ExploreGuide.Goal(island, state).Kind);
        }

        [Test]
        public void ARequiredRoomIsATaskAndAnOptionalOneIsNot()
        {
            var island = IslandJson.Parse(@"{ ""id"": ""t"", ""zones"": [ { ""id"": ""a"" } ], ""rooms"": [
                { ""id"": ""r1"", ""level"": ""01-01"", ""zone"": ""a"", ""required"": true },
                { ""id"": ""r2"", ""level"": ""01-02"", ""zone"": ""a"" } ] }");
            var state = new WorldState(island);
            Assert.AreEqual(ExploreGoalKind.Room, ExploreGuide.Goal(island, state).Kind);
            state.Apply(WorldEvent.Room("r1"));
            Assert.AreEqual(ExploreGoalKind.Done, ExploreGuide.Goal(island, state).Kind, "only an extra room is left");
        }

        [Test]
        public void AClueAnIslanderWaitsForIsTheirTask()
        {
            var island = IslandJson.Parse(@"{ ""id"": ""t"", ""zones"": [ { ""id"": ""a"" } ],
                ""clues"": [ { ""id"": ""k"", ""kind"": ""creature"", ""zone"": ""a"", ""needsLight"": true } ],
                ""quests"": [ { ""id"": ""QST_T_01"", ""zone"": ""a"", ""needs"": [""clue:k""] } ] }");
            var state = new WorldState(island);
            var goal = ExploreGuide.Goal(island, state);
            Assert.AreEqual(ExploreGoalKind.Trail, goal.Kind);
            Assert.AreEqual("QST_T_01", goal.Quest);

            state.Apply(WorldEvent.Light("k"));
            goal = ExploreGuide.Goal(island, state);
            Assert.AreEqual(ExploreGoalKind.Give, goal.Kind);
            Assert.IsNull(goal.Item, "nothing to hand over: only to tell");
        }

        [Test]
        public void IdsBecomeLocKeys()
        {
            Assert.AreEqual("UI_ITEM_SICAK_SU", ExploreGuide.ItemKey("sicak-su"));
            Assert.AreEqual("UI_ITEM_ODD", ExploreGuide.ItemKey("odd-3"));
            Assert.AreEqual("UI_ZONE_KOY", ExploreGuide.ZoneKey("koy"));
            Assert.AreEqual("UI_QUEST_GB_01", ExploreGuide.QuestKey("QST_GB_01"));
            Assert.AreEqual("UI_QUEST_GB_01_ASK", ExploreGuide.QuestKey("QST_GB_01", "ASK"));
        }

        [Test]
        public void EveryIslandIdHasATextInBothLanguages()
        {
            var loc = Repo.Loc();
            string dir = Path.Combine(Repo.Assets, "Islands");
            var files = Directory.GetFiles(dir, "*.json");
            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                var island = IslandJson.Parse(File.ReadAllText(file));
                string name = Path.GetFileName(file);
                foreach (var z in island.Zones) Complete(loc, ExploreGuide.ZoneKey(z.Id), name);
                foreach (var s in island.Items) Complete(loc, ExploreGuide.ItemKey(s.Item), name);
                foreach (var r in island.Recipes)
                {
                    Complete(loc, ExploreGuide.ItemKey(r.Output), name);
                    foreach (var input in r.Inputs) Complete(loc, ExploreGuide.ItemKey(input), name);
                }
                foreach (var q in island.Quests)
                {
                    Complete(loc, ExploreGuide.QuestKey(q.Id), name);
                    foreach (var part in new[] { "WHO", "ASK", "DONE" }) Complete(loc, ExploreGuide.QuestKey(q.Id, part), name);
                }
            }
            Complete(loc, ExploreGuide.ItemKey("odd-0"), "odd mix");
        }

        static void Complete(LocTable loc, string key, string where) => Assert.IsTrue(loc.IsComplete(key), $"{where}: {key}");
    }
}
