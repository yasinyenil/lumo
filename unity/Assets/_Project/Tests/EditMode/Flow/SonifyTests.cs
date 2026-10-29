using System.Collections.Generic;
using Lumo.Core;
using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    public class SonifyTests
    {
        static readonly LightColor[] Colors =
            { LightColor.Red, LightColor.Orange, LightColor.Yellow, LightColor.Green, LightColor.Blue, LightColor.Purple, LightColor.White };

        [Test]
        public void EveryColorIsADifferentNoteOfThePentatonicScale()
        {
            var pentatonic = new HashSet<int> { 0, 2, 4, 7, 9 };
            for (int island = 0; island <= 8; island++)
            {
                var seen = new HashSet<int>();
                foreach (var c in Colors)
                {
                    int note = Sonify.Note(island, c);
                    Assert.IsTrue(seen.Add(note), $"island {island}: {c} repeats a note");
                    Assert.IsTrue(pentatonic.Contains(((note - Sonify.Root(island)) % 12 + 12) % 12), $"island {island}: {c} is off the scale");
                }
            }
        }

        [Test]
        public void IslandsPlayInTheirOwnKey()
        {
            Assert.AreNotEqual(Sonify.Root(1), Sonify.Root(2));
            Assert.AreEqual(Sonify.Root(0), Sonify.Root(99), "unknown islands use the map's key");
        }

        [TestCase(0, 3, false, 1)]
        [TestCase(1, 3, false, 2)]
        [TestCase(2, 3, false, 3)]
        [TestCase(1, 4, false, 1)]
        [TestCase(2, 4, false, 2)]
        [TestCase(0, 1, false, 1)]
        [TestCase(0, 5, true, 3)]
        [TestCase(0, 0, false, 2)]
        public void LayersJoinAsTargetsLight(int satisfied, int targets, bool solved, int layers)
        {
            Assert.AreEqual(layers, Sonify.Layers(satisfied, targets, solved));
        }

        [Test]
        public void ConcertPitch()
        {
            Assert.AreEqual(440.0, Sonify.Hz(69), 1e-9);
            Assert.AreEqual(261.6256, Sonify.Hz(60), 1e-3);
        }
    }
}
