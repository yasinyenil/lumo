using System.IO;
using System.Linq;
using Lumo.Core;
using Lumo.Core.Explore;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    /// <summary>Lantern Rooms in the walking world (docs/v3/01 "Fener Odası"): doors to the grid puzzles.</summary>
    public class ExploreRoomTests
    {
        const string Json = @"{
          ""id"": ""t"",
          ""zones"": [ { ""id"": ""a"" }, { ""id"": ""b"", ""opensWith"": ""room:r1"" } ],
          ""rooms"": [
            { ""id"": ""r1"", ""level"": ""01-01"", ""zone"": ""a"", ""required"": true },
            { ""id"": ""r2"", ""level"": ""01-02"", ""zone"": ""b"" } ]
        }";

        [Test]
        public void SolvingARoomCanOpenAZone()
        {
            var island = IslandJson.Parse(Json);
            var state = new WorldState(island);
            Assert.IsEmpty(WorldSolver.Check(island));
            Assert.IsTrue(state.CanEnter("r1"));
            Assert.IsFalse(state.CanEnter("r2"), "its zone is closed");
            Assert.IsFalse(state.Apply(WorldEvent.Room("r2")));

            var changes = new System.Collections.Generic.List<WorldChange>();
            Assert.IsTrue(state.Apply(WorldEvent.Room("r1"), changes));
            Assert.IsTrue(changes.Any(c => c.Kind == WorldChangeKind.RoomSolved && c.Id == "r1"));
            Assert.IsTrue(changes.Any(c => c.Kind == WorldChangeKind.ZoneOpened && c.Id == "b"));
            Assert.IsTrue(state.CanEnter("r1"), "a solved room can be played again");
            Assert.IsFalse(state.Apply(WorldEvent.Room("r1")), "but it is solved only once");
        }

        [Test]
        public void OnlyRequiredRoomsFinishTheIsland()
        {
            var island = IslandJson.Parse(Json);
            var state = new WorldState(island);
            Assert.IsFalse(state.IsComplete);
            Assert.AreEqual(WorldEvent.Room("r1").ToString(), WorldSolver.NextStep(island, state).ToString());
            state.Apply(WorldEvent.Room("r1"));
            Assert.IsTrue(state.IsComplete, "the optional room is extra");
            Assert.AreEqual(WorldEvent.Room("r2").ToString(), WorldSolver.NextStep(island, state).ToString());
            state.Apply(WorldEvent.Room("r2"));
            Assert.IsNull(WorldSolver.NextStep(island, state));
        }

        [Test]
        public void SolvedRoomsAreSaved()
        {
            var island = IslandJson.Parse(Json);
            var state = new WorldState(island);
            state.Apply(WorldEvent.Room("r1"));
            var save = state.Save();
            save.Rooms.Add("gone");

            var loaded = new WorldState(island);
            loaded.Restore(save);
            Assert.IsTrue(loaded.IsSolved("r1"));
            CollectionAssert.AreEqual(new[] { "r1" }, loaded.SolvedRooms);
            Assert.IsTrue(loaded.IsOpen("b"));
        }

        [Test]
        public void BadRoomsAreReported()
        {
            var twins = IslandJson.Parse(Json.Replace("01-02", "01-01"));
            Assert.IsTrue(WorldSolver.Check(twins).Any(p => p.Contains("same level")));
            var lost = IslandJson.Parse(Json.Replace(@"""zone"": ""a"", ""required""", @"""zone"": ""x"", ""required"""));
            Assert.IsTrue(WorldSolver.Check(lost).Any(p => p.Contains("unknown zone")));
            Assert.Throws<IslandFormatException>(() => IslandJson.Parse(Json.Replace(@"""level"": ""01-01"", ", "")));
        }

        [Test]
        public void EveryRoomOfEveryIslandLeadsToALevel()
        {
            string levels = LevelCorpus.FindLevelsRoot(TestContext.CurrentContext.TestDirectory);
            string islands = Path.Combine(Path.GetDirectoryName(levels), "Islands");
            foreach (var file in Directory.GetFiles(islands, "*.json"))
                foreach (var room in IslandJson.Parse(File.ReadAllText(file)).Rooms)
                    Assert.IsNotEmpty(Directory.GetFiles(levels, room.Level + ".json", SearchOption.AllDirectories), $"{Path.GetFileName(file)}: room {room.Id} → {room.Level}");
        }
    }
}
