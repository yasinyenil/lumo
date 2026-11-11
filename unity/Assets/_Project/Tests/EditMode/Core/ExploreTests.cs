using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumo.Core;
using Lumo.Core.Explore;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class ExploreTests
    {
        // Shore → village. Two lit tracks lead to a sign that is read by hand and opens the village.
        const string Json = @"{
            ""id"": ""t"",
            ""zones"": [ { ""id"": ""shore"" }, { ""id"": ""village"", ""opensWith"": ""clue:c3"" } ],
            ""clues"": [
                { ""id"": ""c1"", ""kind"": ""track"", ""zone"": ""shore"", ""needsLight"": true },
                { ""id"": ""c2"", ""kind"": ""track"", ""zone"": ""shore"", ""needsLight"": true, ""after"": ""c1"" },
                { ""id"": ""c3"", ""kind"": ""sign"", ""zone"": ""shore"", ""after"": ""c2"" },
                { ""id"": ""v1"", ""kind"": ""note"", ""zone"": ""village"" }
            ] }";

        static IslandData Island() => IslandJson.Parse(Json);

        [Test]
        public void StartsInTheOpenZoneWithOnlyTheTrailHeadReady()
        {
            var s = new WorldState(Island());
            Assert.AreEqual("shore", s.Zone);
            Assert.AreEqual(ClueStatus.Ready, s.Status("c1"));
            Assert.AreEqual(ClueStatus.Hidden, s.Status("c2"));
            Assert.AreEqual(ClueStatus.Hidden, s.Status("v1"), "the village is closed");
            Assert.IsFalse(s.IsOpen("village"));
        }

        [Test]
        public void LightFindsAReadyTrackAndReadiesTheNext()
        {
            var s = new WorldState(Island());
            var changes = new List<WorldChange>();
            Assert.IsTrue(s.Apply(WorldEvent.Light("c1"), changes));
            CollectionAssert.AreEqual(new[] { "ClueFound c1", "ClueReady c2" }, changes.Select(c => c.ToString()).ToArray());
            Assert.AreEqual(ClueStatus.Found, s.Status("c1"));
        }

        [Test]
        public void EventsThatDoNotFitChangeNothing()
        {
            var s = new WorldState(Island());
            Assert.IsFalse(s.Apply(WorldEvent.Light("c2")), "its trail has not led here yet");
            Assert.IsFalse(s.Apply(WorldEvent.Interact("c1")), "a track needs light");
            Assert.IsFalse(s.Apply(WorldEvent.Light("nope")));
            Assert.IsFalse(s.Apply(WorldEvent.Enter("village")), "closed");
            Assert.IsFalse(s.Apply(WorldEvent.Enter("shore")), "already there");
            s.Apply(WorldEvent.Light("c1"));
            Assert.IsFalse(s.Apply(WorldEvent.Light("c1")), "found only once");
            Assert.AreEqual(1, s.Found.Count);
        }

        [Test]
        public void TheLastClueOpensTheZoneAndItsClues()
        {
            var s = new WorldState(Island());
            s.Apply(WorldEvent.Light("c1"));
            s.Apply(WorldEvent.Light("c2"));
            Assert.IsFalse(s.Apply(WorldEvent.Light("c3")), "the sign is read by hand");

            var changes = new List<WorldChange>();
            Assert.IsTrue(s.Apply(WorldEvent.Interact("c3"), changes));
            CollectionAssert.AreEqual(new[] { "ClueFound c3", "ZoneOpened village", "ClueReady v1" }, changes.Select(c => c.ToString()).ToArray());

            Assert.IsTrue(s.IsOpen("village"));
            Assert.IsTrue(s.Apply(WorldEvent.Enter("village")));
            Assert.AreEqual("village", s.Zone);
            Assert.IsTrue(s.IsComplete);
        }

        [Test]
        public void NextStepWalksTheWholeIsland()
        {
            var island = Island();
            var s = new WorldState(island);
            var steps = new List<string>();
            for (var e = WorldSolver.NextStep(island, s); e != null; e = WorldSolver.NextStep(island, s))
            {
                steps.Add(e.Value.ToString());
                Assert.IsTrue(s.Apply(e.Value));
            }
            CollectionAssert.AreEqual(new[] { "Light c1", "Light c2", "Interact c3", "Interact v1" }, steps);
        }

        [Test]
        public void RestoreGivesTheSameStateAndDropsUnknownIds()
        {
            var island = Island();
            var a = new WorldState(island);
            foreach (var e in new[] { WorldEvent.Light("c1"), WorldEvent.Light("c2"), WorldEvent.Interact("c3"), WorldEvent.Enter("village") })
                a.Apply(e);

            var save = a.Save();
            save.Clues.AddRange(new[] { "gone", "c1" });
            var b = new WorldState(island);
            b.Restore(save);
            CollectionAssert.AreEqual(a.Found, b.Found);
            Assert.AreEqual("village", b.Zone);

            var c = new WorldState(island);
            c.Restore(new WorldSave { Zone = "village", Clues = { "c1" } });
            Assert.AreEqual("shore", c.Zone, "a closed zone falls back to the start");
        }

        [Test]
        public void CheckAcceptsAGoodIsland() => CollectionAssert.IsEmpty(WorldSolver.Check(Island()));

        [Test]
        public void CheckFindsBrokenContent()
        {
            var loop = Island();
            loop.Clue("c1").After = "c3";
            Has(loop, "can never be found");
            Has(loop, "Zone village can never be opened");

            var locked = Island();
            locked.Clue("c3").Zone = "village";
            Has(locked, "can never be opened");

            var oneKind = Island();
            oneKind.Clue("c3").Kind = ClueKind.Track;
            Has(oneKind, "two kinds of clue");

            var unknown = Island();
            unknown.Zone("village").OpensWith = new Ref(RefKind.Clue, "c9");
            Has(unknown, "unknown clue:c9");

            var twice = Island();
            twice.Clues.Add(new ClueData { Id = "c1", Kind = ClueKind.Note, Zone = "shore" });
            Has(twice, "defined twice");
        }

        static void Has(IslandData island, string text)
        {
            var problems = WorldSolver.Check(island);
            Assert.IsTrue(problems.Any(p => p.Contains(text)), "expected '" + text + "' in: " + string.Join("; ", problems));
        }

        [Test]
        public void BadJsonIsRejected()
        {
            Assert.Throws<IslandFormatException>(() => IslandJson.Parse("[]"));
            Assert.Throws<IslandFormatException>(() => IslandJson.Parse(@"{ ""zones"": [] }"));
            Assert.Throws<IslandFormatException>(() => IslandJson.Parse(@"{ ""id"": ""x"", ""clues"": [ { ""id"": ""a"", ""kind"": ""smell"", ""zone"": ""z"" } ] }"));
        }

        [Test]
        public void EveryIslandFileIsFinishable()
        {
            string dir = Path.Combine(Path.GetDirectoryName(LevelCorpus.FindLevelsRoot(TestContext.CurrentContext.TestDirectory)), "Islands");
            var files = Directory.GetFiles(dir, "*.json");
            Assert.IsNotEmpty(files);
            foreach (var file in files)
                CollectionAssert.IsEmpty(WorldSolver.Check(IslandJson.Parse(File.ReadAllText(file))), Path.GetFileName(file));
        }
    }
}
