using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Lumo.Core;
using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    /// <summary>Paths to the shipped tables and code, found from the level folder like the corpus tests.</summary>
    static class Repo
    {
        public static string Assets => Directory.GetParent(LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory())).FullName;
        public static string Root => Directory.GetParent(Directory.GetParent(Assets).FullName).FullName;
        public static string Table(string name) => File.ReadAllText(Path.Combine(Assets, "Localization", "Tables", name + ".txt"));
        public static LocTable Loc() => LocTable.Parse(Table("UI"), Table("Dialogue"), Table("Levels"));

        /// <summary>The docs/05 example (two "\\" mirrors to flip, par 2).</summary>
        public static LevelData DocExample()
        {
            var level = new LevelData { Id = "01-99", Island = 1, Width = 5, Height = 7 };
            level.Pieces.Add(PieceData.Source(0, 3, Dir.E));
            level.Pieces.Add(PieceData.Mirror(2, 3, 1));
            level.Pieces.Add(PieceData.Wall(2, 0));
            level.Pieces.Add(PieceData.Mirror(2, 6, 1));
            level.Pieces.Add(PieceData.Lamp(4, 6));
            return level;
        }

        public static IEnumerable<LevelData> Levels() =>
            LevelCorpus.FindLevelFiles(LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory())).Select(p => LevelJson.Parse(File.ReadAllText(p)));
    }

    public class LocTableTests
    {
        [Test]
        public void ParsesBothShapesAndPlaceholders()
        {
            var loc = LocTable.Parse("# comment\nUI_A\tMerhaba {name}\tHello {name}\n", "DLG_01_X_01\tUI_SPEAKER\tSelam\tHi\n");

            Assert.AreEqual("Merhaba Lumo", loc.Get("UI_A", ("name", "Lumo")));
            loc.Language = LocTable.English;
            Assert.AreEqual("Hello Lumo", loc.Get("UI_A", ("name", "Lumo")));
            Assert.AreEqual("Hi", loc.Get("DLG_01_X_01"));
            Assert.AreEqual("UI_SPEAKER", loc.SpeakerOf("DLG_01_X_01"));
            Assert.AreEqual("[UI_MISSING]", loc.Get("UI_MISSING"));
            CollectionAssert.AreEqual(new[] { "DLG_01_X_01" }, loc.KeysWithPrefix("DLG_01_X"));
        }

        [Test]
        public void BadTablesAreRejected()
        {
            Assert.Throws<FormatException>(() => LocTable.Parse("UI_A\tonly two"));
            Assert.Throws<FormatException>(() => LocTable.Parse("UI_A\ta\tb\nUI_A\tc\td"));
        }

        [Test]
        public void EveryKeyHasTurkishAndEnglishWithTheSamePlaceholders()
        {
            var loc = Repo.Loc();
            var placeholder = new Regex(@"\{[a-z]+\}");
            foreach (var key in loc.Keys)
            {
                Assert.IsTrue(loc.IsComplete(key), key);
                Assert.IsTrue(Regex.IsMatch(key, "^[A-Z0-9_]+$"), $"{key}: keys are ASCII upper case");
                loc.Language = LocTable.Turkish;
                var tr = placeholder.Matches(loc.Get(key)).Cast<Match>().Select(m => m.Value).OrderBy(s => s).ToList();
                loc.Language = LocTable.English;
                var en = placeholder.Matches(loc.Get(key)).Cast<Match>().Select(m => m.Value).OrderBy(s => s).ToList();
                CollectionAssert.AreEqual(tr, en, key);
            }
        }

        [Test]
        public void EverySpeakerHasAName()
        {
            var loc = Repo.Loc();
            foreach (var key in loc.KeysWithPrefix("DLG").Concat(loc.KeysWithPrefix("TUT")))
                Assert.IsTrue(loc.Has(loc.SpeakerOf(key)), $"{key}: speaker {loc.SpeakerOf(key)}");
        }

        [Test]
        public void EveryKeyTheCodeUsesExists()
        {
            // Rule 6: player-facing text comes from the tables. The dev gray-box player is the only exception.
            var loc = Repo.Loc();
            var scripts = Path.Combine(Repo.Assets, "_Project", "Scripts");
            var used = new Regex("\"((?:UI|NAME)_[A-Z0-9_]+)\"");
            int found = 0;
            foreach (var file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Replace('\\', '/').Contains("/Game/Dev/")) continue;
                foreach (Match m in used.Matches(File.ReadAllText(file)))
                {
                    found++;
                    Assert.IsTrue(loc.Has(m.Groups[1].Value), $"{Path.GetFileName(file)} uses {m.Groups[1].Value}");
                }
            }
            Assert.Greater(found, 0);
        }

        [Test]
        public void DocsAndDialogueTableAgree()
        {
            var loc = Repo.Loc();
            var docs = File.ReadAllLines(Path.Combine(Repo.Root, "docs", "03-diyalog-senaryosu.md"));
            int rows = 0;
            foreach (var line in docs)
            {
                var m = Regex.Match(line, @"^\| ((?:DLG|TUT)_[A-Z0-9_]+) \|");
                if (!m.Success) continue;
                rows++;
                var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                loc.Language = LocTable.Turkish;
                var tr = loc.Get(m.Groups[1].Value);
                loc.Language = LocTable.English;
                var en = loc.Get(m.Groups[1].Value);
                Assert.AreEqual(tr, cells[cells.Length - 2], m.Groups[1].Value + " (tr)");
                Assert.AreEqual(en, cells[cells.Length - 1], m.Groups[1].Value + " (en)");
            }
            Assert.AreEqual(loc.KeysWithPrefix("DLG").Count + loc.KeysWithPrefix("TUT").Count, rows);
        }

        [Test]
        public void EveryStorySceneHasLines()
        {
            var loc = Repo.Loc();
            foreach (var level in Repo.Levels())
            {
                var before = StoryCatalog.Before(level);
                if (before != null) Assert.IsNotEmpty(loc.KeysWithPrefix(before), $"{level.Id}: {before}");
                var after = StoryCatalog.After(level.Id);
                if (after != null) Assert.IsNotEmpty(loc.KeysWithPrefix(after), $"{level.Id}: {after}");
            }
            for (int island = 2; island <= Progression.IslandCount; island++)
                Assert.IsNotEmpty(loc.KeysWithPrefix(StoryCatalog.Arrival(island)), $"island {island}");
            for (int island = 1; island <= Progression.IslandCount; island++)
            {
                Assert.IsNotNull(StoryCatalog.Tutorial(loc, Progression.LevelId(island, 1)), $"island {island} tutorial");
                Assert.IsTrue(loc.Has($"UI_ISLAND_{island}"));
            }
        }

        [Test]
        public void EveryLevelHasATitle()
        {
            var loc = Repo.Loc();
            int n = 0;
            foreach (var level in Repo.Levels())
            {
                Assert.IsFalse(string.IsNullOrEmpty(level.TitleKey), level.Id);
                Assert.IsTrue(loc.IsComplete(level.TitleKey), $"{level.Id}: {level.TitleKey}");
                n++;
            }
            Assert.AreEqual(n, loc.Keys.Count(k => k.StartsWith("LVL_")), "no orphan titles");
        }

        [Test]
        public void NicknameWordsAllExist()
        {
            var loc = Repo.Loc();
            for (int i = 1; i <= Nicknames.Adjectives; i++) Assert.IsTrue(loc.Has($"NAME_ADJ_{i:00}"));
            for (int i = 1; i <= Nicknames.Animals; i++) Assert.IsTrue(loc.Has($"NAME_ANIMAL_{i:00}"));
            for (int n = 3; n <= 9; n++) Assert.IsTrue(loc.Has($"UI_NUM_{n}"));
        }
    }

    public class StoryTests
    {
        static readonly LocTable Loc = LocTable.Parse(
            "DLG_01_INTRO_01\tS\ta\tb\nDLG_01_INTRO_02\tS\tc\td\nTUT_02_01\tS\te\tf\nTUT_02_02\tS\te\tf\nTUT_02_03\tS\te\tf\n");

        [Test]
        public void ScenesAroundLevels()
        {
            var first = Repo.DocExample();
            first.Id = "01-01";
            Assert.AreEqual(StoryCatalog.Intro, StoryCatalog.Before(first));

            first.Id = "01-03";
            first.StoryTrigger = "DLG_01_MIRROR";
            Assert.AreEqual("DLG_01_MIRROR", StoryCatalog.Before(first));

            Assert.AreEqual("DLG_04_OUTRO", StoryCatalog.After("04-15"));
            Assert.IsNull(StoryCatalog.After("04-14"));
            Assert.IsNull(StoryCatalog.After("04-M5"));
            Assert.AreEqual("DLG_05_ARRIVE", StoryCatalog.Arrival(5));
            Assert.IsNull(StoryCatalog.Arrival(1));
        }

        [Test]
        public void SeenScenesDoNotReplay()
        {
            var p = new ProfileData();

            Assert.AreEqual(2, StoryCatalog.Unseen(Loc, p, StoryCatalog.Intro).Count);
            p.SeenScenes.Add(StoryCatalog.Intro);
            Assert.IsEmpty(StoryCatalog.Unseen(Loc, p, StoryCatalog.Intro));
            Assert.IsEmpty(StoryCatalog.Unseen(Loc, p, null));
        }

        [Test]
        public void TutorialOnlyOnTheFirstLevelOfAnIsland()
        {
            Assert.AreEqual(("TUT_02_01", "TUT_02_02", "TUT_02_03"), StoryCatalog.Tutorial(Loc, "02-01"));
            Assert.IsNull(StoryCatalog.Tutorial(Loc, "02-02"));
            Assert.IsNull(StoryCatalog.Tutorial(Loc, "03-01"), "no table rows, no bubbles");
        }

        [Test]
        public void DialogueQueueWalksTheLines()
        {
            var q = new DialogueQueue("S", new List<string> { "A", "B" });

            Assert.AreEqual("A", q.Current);
            Assert.IsTrue(q.Next());
            Assert.AreEqual("B", q.Current);
            Assert.IsFalse(q.Next());
            Assert.IsTrue(q.Done);
            Assert.IsNull(q.Current);
        }
    }

    public class MapModelTests
    {
        static bool All(string id) => true;

        [Test]
        public void FreshProfile()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            var map = MapModel.Build(p, false, All);

            Assert.AreEqual(7, map.Count);
            Assert.IsTrue(map[0].Open);
            Assert.AreEqual(NodeState.Open, map[0].Levels[0].State);
            Assert.AreEqual(NodeState.Locked, map[0].Levels[1].State);
            Assert.AreEqual(IslandLock.PreviousIsland, map[1].Lock);
            Assert.AreEqual(IslandLock.Purchase, map[2].Lock);
            Assert.AreEqual("01-01", MapModel.NextLevel(map));
            Assert.AreEqual(5, map[0].Master.Count);
            Assert.AreEqual(NodeState.Locked, map[0].Master[0].State);
        }

        [Test]
        public void WithoutAStoreIslandThreeOpensAfterIslandTwo()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            for (int n = 1; n <= Progression.LevelsPerIsland; n++)
            {
                p.Record(Progression.LevelId(1, n)).Solved = true;
                p.Record(Progression.LevelId(2, n)).Solved = true;
            }
            Assert.IsTrue(MapModel.AllIslandsOpen(purchased: false, storeEnabled: false), "no store: nothing to buy, so open");
            Assert.IsFalse(MapModel.AllIslandsOpen(purchased: false, storeEnabled: true));
            Assert.IsTrue(MapModel.AllIslandsOpen(purchased: true, storeEnabled: true));

            var open = MapModel.Build(p, MapModel.AllIslandsOpen(false, false), All);
            Assert.IsTrue(open[2].Open);
            var locked = MapModel.Build(p, MapModel.AllIslandsOpen(false, true), All);
            Assert.AreEqual(IslandLock.Purchase, locked[2].Lock);
        }

        [Test]
        public void StarGateShowsAsStars()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            p.Mode = PlayMode.Master;
            for (int n = 1; n <= 15; n++)
            {
                var r = p.Record(Progression.LevelId(1, n));
                r.Solved = true;
                r.Stars = n == 1 ? 0 : 1;
            }

            Assert.AreEqual(IslandLock.Stars, MapModel.LockOf(p, true, 2));
            p.Levels["01-01"].Stars = 1;
            Assert.AreEqual(IslandLock.None, MapModel.LockOf(p, true, 2));
        }

        [Test]
        public void DeveloperSwitchOpensEverything()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.Under13);
            var map = MapModel.Build(p, false, All, openAll: true);

            Assert.IsTrue(map.TrueForAll(i => i.Open));
            Assert.IsTrue(map.TrueForAll(i => i.Levels.TrueForAll(n => n.State == NodeState.Open)));
            Assert.AreEqual(NodeState.Open, map[6].Master[4].State);
        }

        [Test]
        public void MissingFilesAreLeftOut()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.Under13);
            var map = MapModel.Build(p, false, id => id.EndsWith("01") || id.EndsWith("02"));

            Assert.AreEqual(2, map[0].Levels.Count);
            Assert.IsEmpty(map[0].Master);
        }
    }

    public class LevelSessionTests
    {
        static LevelData Doc()
        {
            var level = Repo.DocExample();
            level.Id = "01-03";
            level.Par = 2;
            return level;
        }

        [Test]
        public void TheSessionNoticesTheSparkAndPassesItOn()
        {
            var level = Doc();
            var start = new Board(level).Simulate();
            var moved = new Board(level);
            moved.TryApply(Move.Rotate(1));
            var lit = moved.Simulate();
            var cells = Enumerable.Range(0, level.Width * level.Height)
                .First(c => level.Pieces.All(pc => pc.Y * level.Width + pc.X != c) &&
                            lit.Crosses(c % level.Width, c / level.Width) && !start.Crosses(c % level.Width, c / level.Width));
            level.SparkX = cells % level.Width;
            level.SparkY = cells / level.Width;

            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            var s = new LevelSession(level, p, 20);
            Assert.IsFalse(s.SparkSeen);
            s.TryMove(Move.Rotate(1));
            Assert.IsTrue(s.SparkSeen && s.SparkLit);
            s.Undo();
            Assert.IsTrue(s.SparkSeen, "once seen, it counts even after undo");
            Assert.IsFalse(s.SparkLit);
            s.TryMove(Move.Rotate(1));
            s.TryMove(Move.Rotate(3));
            Assert.IsTrue(s.Solved && s.Outcome.Spark);
        }

        [Test]
        public void HintsGoFurtherWhenAskedAgainAndStartOverAfterAMove()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            p.Mode = PlayMode.Adventure;
            var s = new LevelSession(Doc(), p, 20);
            s.RequestHint();
            Assert.AreEqual(1, s.HintTier);
            s.RequestHint();
            s.RequestHint();
            Assert.AreEqual(2, s.HintTier, "Macera stops at the ghost");
            s.TryMove(Move.Rotate(1));
            Assert.AreEqual(0, s.HintTier, "the player's own move starts over");
        }

        [Test]
        public void HikayePlaysTheStepAtTheThirdTierAndKeepsPlaying()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.Under13);
            p.Mode = PlayMode.Explore;
            var s = new LevelSession(Doc(), p, 20);
            for (int i = 0; i < 3; i++) s.RequestHint();
            Assert.AreEqual(3, s.HintTier);
            Assert.IsTrue(s.TryMove(Move.Rotate(1), fromHint: true));
            Assert.AreEqual(3, s.HintTier, "the next hint plays the next step");
            s.Undo();
            Assert.AreEqual(0, s.HintTier);
        }

        [Test]
        public void SolvingRecordsTheResult()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            var s = new LevelSession(Doc(), p, 20);

            s.Tick(1500);
            Assert.IsTrue(s.TryMove(Move.Rotate(1)));
            s.Tick(1500);
            Assert.IsTrue(s.TryMove(Move.Rotate(3)));

            Assert.IsTrue(s.Solved);
            Assert.AreEqual(3, s.Outcome.Stars);
            Assert.AreEqual(3000, p.Levels["01-03"].BestTimeMs);
            Assert.IsFalse(s.TryMove(Move.Rotate(1)), "no moves after solving");
            s.Tick(1000);
            Assert.AreEqual(3000, s.ElapsedMs, "clock stops");
        }

        [Test]
        public void ResetKeepsTheClockAndUndoUnwindsMoves()
        {
            var s = new LevelSession(Doc(), Progression.NewProfile("p", "n", AgeBand.Under13), 20);
            s.TryMove(Move.Rotate(1));
            s.Tick(4000);

            s.Reset();
            Assert.AreEqual(0, s.MoveCount);
            Assert.AreEqual(4000, s.ElapsedMs);

            s.TryMove(Move.Rotate(1));
            Assert.IsTrue(s.Undo());
            Assert.AreEqual(0, s.MoveCount);
            Assert.IsFalse(s.Undo());
        }

        [Test]
        public void MasterGetsOneFreeHintThenPaysDust()
        {
            var p = Progression.NewProfile("p", "n", AgeBand.ThirteenPlus);
            p.Mode = PlayMode.Master;
            p.Dust = 20;
            var s = new LevelSession(Doc(), p, 20);

            Assert.AreEqual(HintAccess.Free, s.RequestHint());
            Assert.IsFalse(s.FreeHintLeft);
            Assert.AreEqual(HintAccess.Paid, s.RequestHint());
            Assert.AreEqual(5, p.Dust);
            Assert.AreEqual(HintAccess.NotEnoughDust, s.RequestHint());
            Assert.AreEqual(2, s.HintsUsed);
        }

        [Test]
        public void ExploreHintsAreFreeAndComeByThemselves()
        {
            var s = new LevelSession(Doc(), Progression.NewProfile("p", "n", AgeBand.Under13), 20);

            Assert.AreEqual(HintAccess.Free, s.RequestHint());
            Assert.AreEqual(HintAccess.Free, s.RequestHint());
            Assert.IsFalse(s.AutoHintDue);
            s.Tick(20000);
            Assert.IsTrue(s.AutoHintDue);
            s.AutoHintShown();
            Assert.IsFalse(s.AutoHintDue, "once per pause");
            s.TryMove(Move.Rotate(1));
            s.Tick(20000);
            Assert.IsTrue(s.AutoHintDue);
        }

        [Test]
        public void ComputedHintIsAMoveTowardsTheSolution()
        {
            var s = new LevelSession(Doc(), Progression.NewProfile("p", "n", AgeBand.Under13), 20);

            var hint = s.ComputeHint().GetAwaiter().GetResult();

            Assert.IsTrue(hint.HasValue);
            Assert.IsTrue(hint.Value.PieceIndex == 1 || hint.Value.PieceIndex == 3);
        }
    }

    public class ProfileFlowTests
    {
        [TestCase(1f, 0)]
        [TestCase(1.1f, 0)]
        [TestCase(1.15f, 1)]
        [TestCase(1.3f, 1)]
        [TestCase(1.5f, 2)]
        [TestCase(2f, 2)]
        public void ThePhonesTextSizeBecomesATextStep(float scale, int step)
        {
            Assert.AreEqual(step, TextSize.StepFor(scale));
        }

        [Test]
        public void AtMostFourPlayersOnADevice()
        {
            var save = new SaveData();
            var rng = new Random(3);
            for (int i = 0; i < Profiles.Max; i++) Assert.IsNotNull(Profiles.Create(save, AgeBand.Under13, rng));
            Assert.IsFalse(Profiles.CanAdd(save));
            var active = save.ActiveProfileId;
            Assert.IsNull(Profiles.Create(save, AgeBand.ThirteenPlus, rng));
            Assert.AreEqual(Profiles.Max, save.Profiles.Count);
            Assert.AreEqual(active, save.ActiveProfileId, "a refused profile does not change the active player");
        }

        [Test]
        public void NicknameIsBuiltFromWords()
        {
            var loc = LocTable.Parse("NAME_ADJ_03\tMeraklı\tCurious\nNAME_ANIMAL_07\tSincap\tSquirrel\n");

            Assert.AreEqual("Meraklı Sincap 42", Nicknames.Display(loc, "NAME_ADJ_03:NAME_ANIMAL_07:42"));
            var generated = Nicknames.Generate(new Random(1));
            StringAssert.IsMatch(@"^NAME_ADJ_\d\d:NAME_ANIMAL_\d\d:\d\d$", generated);
        }

        [Test]
        public void ParentalGateUsesAShuffledKeypad()
        {
            var gate = new ParentalGate(new Random(7));

            CollectionAssert.AreEquivalent(Enumerable.Range(0, 10), gate.Keypad);
            foreach (char c in (gate.A * gate.B).ToString()) gate.Press(c - '0');
            Assert.IsTrue(gate.IsCorrect);
            gate.Clear();
            gate.Press(0);
            Assert.IsFalse(gate.IsCorrect);
        }

        [Test]
        public void NewProfileBecomesActiveWithItsBandDefaults()
        {
            var save = new SaveData();
            var child = Profiles.Create(save, AgeBand.Under13, new Random(3));

            Assert.AreEqual(child.Id, save.ActiveProfileId);
            Assert.AreEqual(PlayMode.Explore, child.Mode);
            Assert.AreSame(child, save.ActiveProfile);
        }

        [Test]
        public void SeenScenesAreSaved()
        {
            var save = new SaveData();
            var p = Profiles.Create(save, AgeBand.Under13, new Random(3));
            p.SeenScenes.Add("DLG_02_ROTOR");

            var back = SaveJson.Read(SaveJson.Write(save));

            CollectionAssert.Contains(back.ActiveProfile.SeenScenes, "DLG_02_ROTOR");
        }
    }
}
