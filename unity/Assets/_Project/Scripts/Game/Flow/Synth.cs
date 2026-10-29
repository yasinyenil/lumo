using System;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// Makes the game's placeholder sounds in code, so there are no audio files to license or download: a glassy "tink",
    /// a warm bell, a soft pop, a breath of wind and the three layers of each island theme (docs/09). Every output is
    /// mono float samples peaking at or below −6 dBFS (docs/09 "Ses seviyesi kısıtları"). Pure C# with a seeded random,
    /// so it can run off the main thread and sounds the same on every device. The composer's real tracks replace these
    /// through AudioDirector's clip slots.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 22050;

        /// <summary>Peak of a single sound effect: −6 dBFS.</summary>
        public const float SfxPeak = 0.5f;

        /// <summary>Peak of one music layer; three together stay under −6 dBFS.</summary>
        public const float LayerPeak = 0.16f;

        const double Tau = Math.PI * 2.0;

        /// <summary>Middle C, the pitch every one-shot is made at; AudioSource.pitch moves it to any note.</summary>
        public const int BaseMidi = 72;

        // ------------------------------------------------------------------------------------------- One-shots

        /// <summary>A short glass tap: a sine with an inharmonic partial, gone in a quarter second.</summary>
        public static float[] Tink() => Normalize(Render(0.3, (t, f) =>
            (Math.Sin(Tau * f * t) + 0.35 * Math.Sin(Tau * f * 2.76 * t) * Math.Exp(-t * 30.0)) * Math.Exp(-t * 14.0)
            * Attack(t, 0.002), Sonify.Hz(BaseMidi)), SfxPeak);

        /// <summary>A warm bell for a lit lamp and the fanfare.</summary>
        public static float[] Bell() => Normalize(Render(1.4, (t, f) =>
            (Math.Sin(Tau * f * t) + 0.5 * Math.Sin(Tau * f * 2.0 * t) * Math.Exp(-t * 2.5)
             + 0.25 * Math.Sin(Tau * f * 3.01 * t) * Math.Exp(-t * 5.0)) * Math.Exp(-t * 2.8) * Attack(t, 0.004), Sonify.Hz(BaseMidi)), SfxPeak);

        /// <summary>A soft pop for UI buttons: a quick falling sine.</summary>
        public static float[] Pop() => Normalize(Render(0.09, (t, _) =>
            Math.Sin(Tau * (520.0 * t - 1500.0 * t * t)) * Math.Exp(-t * 40.0) * Attack(t, 0.002), 0), SfxPeak * 0.7f);

        /// <summary>A breath of wind: smoothed noise swelling in and out (screens, island restored).</summary>
        public static float[] Whoosh(int seed = 7)
        {
            var rng = new Random(seed);
            int n = (int)(0.6 * Rate);
            var s = new float[n];
            double lp = 0.0, lp2 = 0.0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                // The filter opens and closes with the swell, like air moving past.
                double cutoff = 0.02 + 0.12 * Math.Sin(Math.PI * t);
                lp += (rng.NextDouble() * 2.0 - 1.0 - lp) * cutoff;
                lp2 += (lp - lp2) * cutoff;
                s[i] = (float)(lp2 * Math.Sin(Math.PI * t));
            }
            return Normalize(s, SfxPeak * 0.6f);
        }

        // ---------------------------------------------------------------------------------------------- Music

        /// <summary>Tempo of the island themes (calm, docs/09).</summary>
        public const double Bpm = 84.0;

        /// <summary>Bars in one loop: I – vi – IV – V, two bars each.</summary>
        public const int Bars = 8;

        static readonly int[] Progression = { 0, 9, 5, 7 };

        /// <summary>Length of one theme loop in samples; all three layers share it so they stay in step.</summary>
        public static int LoopSamples => (int)Math.Round(Bars * 4 * 60.0 / Bpm * Rate);

        /// <summary>The three layers of an island theme: 0 pad, 1 arpeggio, 2 melody (Sonify.LayerCount).</summary>
        public static float[] ThemeLayer(int island, int layer)
        {
            int root = Sonify.Root(island) - 12;
            int n = LoopSamples;
            var s = new float[n];
            double beat = 60.0 / Bpm;
            switch (layer)
            {
                case 0:
                    // Pad: the chord of each two-bar section, slow swell, slightly detuned for warmth.
                    for (int c = 0; c < 4; c++)
                    {
                        double start = c * 8 * beat, length = 8 * beat;
                        int chord = root + Progression[c];
                        foreach (int tone in Triad(chord, c))
                            Add(s, start, length + 1.0, (t, f) =>
                                (Math.Sin(Tau * f * t) + 0.6 * Math.Sin(Tau * f * 1.003 * t) + 0.2 * Math.Sin(Tau * f * 2.0 * t))
                                * Swell(t, length, 1.2), Sonify.Hz(tone));
                    }
                    break;
                case 1:
                    // Arpeggio: kalimba-like plucks on eighth notes over the chord, an octave up.
                    for (int c = 0; c < 4; c++)
                    {
                        var triad = Triad(root + 12 + Progression[c], c);
                        for (int e = 0; e < 16; e++)
                        {
                            int tone = triad[e % 4 == 3 ? 1 : e % 4] + (e % 8 >= 4 ? 12 : 0);
                            Add(s, (c * 8 + e * 0.5) * beat, 0.6, (t, f) =>
                                (Math.Sin(Tau * f * t) + 0.3 * Math.Sin(Tau * f * 3.0 * t) * Math.Exp(-t * 12.0))
                                * Math.Exp(-t * 6.0) * Attack(t, 0.003), Sonify.Hz(tone));
                        }
                    }
                    break;
                default:
                    // Melody: the five-note motif, bell-like, answered in the second half.
                    int[] steps = { 0, 1, 2, 4, 3, -1, 2, -1, 4, 3, 2, 1, 2, -1, 0, -1 };
                    for (int k = 0; k < steps.Length; k++)
                    {
                        if (steps[k] < 0) continue;
                        int tone = root + 24 + Sonify.Degree(steps[k]);
                        Add(s, k * 2 * beat, 2.2, (t, f) =>
                            (Math.Sin(Tau * f * t) + 0.4 * Math.Sin(Tau * f * 2.0 * t) * Math.Exp(-t * 3.0))
                            * Math.Exp(-t * 1.6) * Attack(t, 0.01), Sonify.Hz(tone));
                    }
                    break;
            }
            return Normalize(s, LayerPeak);
        }

        /// <summary>
        /// Chord tones of section <paramref name="section"/>: major for I, IV and V, minor for vi; the 4th entry
        /// repeats the root an octave up for the arpeggio.
        /// </summary>
        static int[] Triad(int root, int section) =>
            section == 1 ? new[] { root, root + 3, root + 7, root + 12 } : new[] { root, root + 4, root + 7, root + 12 };

        // ------------------------------------------------------------------------------------------- Helpers

        static double Attack(double t, double seconds) => t >= seconds ? 1.0 : t / seconds;

        static double Swell(double t, double length, double fade)
        {
            double a = Math.Min(1.0, t / fade);
            double r = t <= length ? 1.0 : Math.Max(0.0, 1.0 - (t - length) / fade);
            return a * r;
        }

        static float[] Render(double seconds, Func<double, double, double> wave, double freq)
        {
            var s = new float[(int)(seconds * Rate)];
            for (int i = 0; i < s.Length; i++) s[i] = (float)wave((double)i / Rate, freq);
            return s;
        }

        /// <summary>Mixes a note into a loop; whatever runs past the end wraps to the start, so the loop is seamless.</summary>
        static void Add(float[] loop, double start, double seconds, Func<double, double, double> wave, double freq)
        {
            int from = (int)(start * Rate), count = (int)(seconds * Rate);
            for (int i = 0; i < count; i++)
                loop[(from + i) % loop.Length] += (float)wave((double)i / Rate, freq);
        }

        static float[] Normalize(float[] s, float peak)
        {
            float max = 0f;
            foreach (float v in s) max = Math.Max(max, Math.Abs(v));
            if (max <= 0f) return s;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
            return s;
        }
    }
}
