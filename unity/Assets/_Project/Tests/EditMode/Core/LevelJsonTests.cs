using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    public class LevelJsonTests
    {
        const string Example = @"{
  ""id"": ""01-03"",
  ""version"": 1,
  ""island"": 1,
  ""titleKey"": ""LVL_01_03_TITLE"",
  ""size"": { ""w"": 5, ""h"": 7 },
  ""par"": 2,
  ""slack"": 1,
  ""mechanics"": [""mirror""],
  ""pieces"": [
    { ""type"": ""source"", ""x"": 0, ""y"": 3, ""dir"": ""E"", ""fixed"": true },
    { ""type"": ""mirror"", ""x"": 2, ""y"": 3, ""state"": 1, ""fixed"": false },
    { ""type"": ""wall"", ""x"": 2, ""y"": 0 },
    { ""type"": ""mirror"", ""x"": 2, ""y"": 6, ""state"": 1 },
    { ""type"": ""lamp"", ""x"": 4, ""y"": 6, ""color"": ""white"" }
  ],
  ""hints"": [ { ""pieceIndex"": 1, ""targetState"": 0 } ],
  ""storyTrigger"": ""DLG_01_MIRROR""
}";

        [Test]
        public void ParsesDocExample()
        {
            var level = LevelJson.Parse(Example);

            Assert.AreEqual("01-03", level.Id);
            Assert.AreEqual(1, level.Island);
            Assert.AreEqual(5, level.Width);
            Assert.AreEqual(7, level.Height);
            Assert.AreEqual(2, level.Par);
            Assert.AreEqual(1, level.Slack);
            CollectionAssert.AreEqual(new[] { "mirror" }, level.Mechanics);
            Assert.AreEqual(5, level.Pieces.Count);
            Assert.AreEqual(PieceType.Source, level.Pieces[0].Type);
            Assert.AreEqual(Dir.E, level.Pieces[0].Dir);
            Assert.AreEqual(1, level.Pieces[1].State);
            Assert.IsFalse(level.Pieces[3].Fixed, "mirrors are movable by default");
            Assert.AreEqual(1, level.Hints.Count);
            Assert.AreEqual("DLG_01_MIRROR", level.StoryTrigger);
        }

        [Test]
        public void DefaultsWhenOptionalFieldsAreMissing()
        {
            var level = LevelJson.Parse(@"{""id"":""01-01"",""size"":{""w"":5,""h"":7},""pieces"":[
                {""type"":""source"",""x"":0,""y"":0,""dir"":""N""},{""type"":""lamp"",""x"":0,""y"":4}]}");

            Assert.AreEqual(1, level.Version);
            Assert.AreEqual(-1, level.Par);
            Assert.AreEqual(-1, level.Slack);
            Assert.IsTrue(level.Pieces[0].Fixed, "sources are fixed by default");
            Assert.AreEqual(LightColor.White, level.Pieces[1].Color);
        }

        [TestCase(@"{""id"":""x""", "Invalid JSON")]
        [TestCase(@"[]", "root must be an object")]
        [TestCase(@"{""id"":""01-01"",""pieces"":[]}", "missing 'size'")]
        [TestCase(@"{""id"":""01-01"",""size"":{""w"":5,""h"":7},""pieces"":[{""type"":""laser"",""x"":0,""y"":0}]}", "unknown piece type")]
        [TestCase(@"{""id"":""01-01"",""size"":{""w"":5,""h"":7},""pieces"":[{""type"":""timedLamp"",""x"":0,""y"":0,""period"":4,""window"":[2,1]}]}", "timed lamp needs")]
        [TestCase(@"{""id"":""01-01"",""size"":{""w"":5,""h"":7},""pieces"":[{""type"":""source"",""x"":0,""y"":0,""dir"":""up""}]}", "bad dir")]
        [TestCase(@"{""id"":""01-01"",""size"":{""w"":5,""h"":7},""pieces"":[{""type"":""mirror"",""x"":0,""y"":0,""state"":2}]}", "state must be 0 or 1")]
        [TestCase(@"{""id"":""01-01"",""size"":{""w"":5.5,""h"":7},""pieces"":[]}", "must be an integer")]
        public void RejectsBadInput(string json, string expectedMessagePart)
        {
            var e = Assert.Throws<LevelFormatException>(() => LevelJson.Parse(json));
            StringAssert.Contains(expectedMessagePart.ToLowerInvariant(), e.Message.ToLowerInvariant());
        }

        [Test]
        public void WithParReplacesOnlyTheParValue()
        {
            var updated = LevelCorpus.WithPar(Example, 7);

            StringAssert.Contains("\"par\": 7", updated);
            StringAssert.Contains("\"slack\": 1", updated);
            Assert.AreEqual(7, LevelJson.Parse(updated).Par);
        }
    }

    public class LevelValidationTests
    {
        [Test]
        public void DocExampleIsValid()
        {
            var level = TestLevels.DocExample();
            level.Id = "01-03";
            level.Par = 2;

            var report = LevelValidation.Validate(level);

            Assert.IsTrue(report.IsValid, string.Join("; ", report.Errors));
        }

        [Test]
        public void WrongParIsAnError()
        {
            var level = TestLevels.DocExample();
            level.Par = 5;

            var report = LevelValidation.Validate(level);

            Assert.IsFalse(report.IsValid);
            StringAssert.Contains("solver found 2", report.Errors[0]);
        }

        [Test]
        public void MissingParIsOnlyAWarning()
        {
            var report = LevelValidation.Validate(TestLevels.DocExample());

            Assert.IsTrue(report.IsValid);
            Assert.IsNotEmpty(report.Warnings);
        }

        [Test]
        public void AlreadySolvedStartIsAnError()
        {
            var level = TestLevels.Make(5, 7,
                PieceData.Source(0, 3, Dir.E),
                PieceData.Mirror(4, 0, 0),
                PieceData.Lamp(4, 3));

            StringAssert.Contains("already solved", LevelValidation.Validate(level).Errors[0]);
        }

        [Test]
        public void IslandMustMatchId()
        {
            var level = TestLevels.DocExample();
            level.Id = "02-01";

            Assert.IsFalse(LevelValidation.Validate(level).IsValid);
        }

        [Test]
        public void HintMustPointAtMovablePiece()
        {
            var level = TestLevels.DocExample();
            level.Hints.Add(new LevelHint(2, 0));

            Assert.IsFalse(LevelValidation.Validate(level).IsValid);
        }
    }
}
