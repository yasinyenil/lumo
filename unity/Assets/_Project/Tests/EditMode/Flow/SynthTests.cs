using System;
using Lumo.Game.Flow;
using NUnit.Framework;

namespace Lumo.Game.Flow.Tests
{
    public class SynthTests
    {
        static float Peak(float[] s)
        {
            float max = 0f;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            return max;
        }

        [Test]
        public void EffectsStayAtOrBelowMinusSixDb()
        {
            foreach (var s in new[] { Synth.Tink(), Synth.Bell(), Synth.Pop(), Synth.Whoosh() })
            {
                Assert.Greater(s.Length, 0);
                Assert.LessOrEqual(Peak(s), Synth.SfxPeak + 1e-6f);
                Assert.Greater(Peak(s), 0.05f, "audible");
            }
        }

        [Test]
        public void ThemeLayersLoopTogetherAndStayQuietWhenMixed()
        {
            for (int island = 0; island <= 7; island++)
            {
                var layers = new float[Sonify.LayerCount][];
                for (int l = 0; l < layers.Length; l++)
                {
                    layers[l] = Synth.ThemeLayer(island, l);
                    Assert.AreEqual(Synth.LoopSamples, layers[l].Length, $"island {island} layer {l}");
                }
                float mixPeak = 0f;
                for (int i = 0; i < Synth.LoopSamples; i++)
                {
                    float sum = 0f;
                    foreach (var layer in layers) sum += layer[i];
                    mixPeak = Math.Max(mixPeak, Math.Abs(sum));
                }
                Assert.LessOrEqual(mixPeak, 0.5f, $"island {island}: all layers together stay under −6 dBFS");
            }
        }

        [Test]
        public void SameSoundEveryTime()
        {
            CollectionAssert.AreEqual(Synth.Whoosh(), Synth.Whoosh());
            CollectionAssert.AreEqual(Synth.ThemeLayer(3, 1), Synth.ThemeLayer(3, 1));
        }
    }
}
