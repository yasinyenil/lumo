using Lumo.Core;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// How the puzzle sounds (docs/09 "Ses"): every light color is a note of a major pentatonic scale, so any set of lit
    /// lamps forms a pleasant chord, and each island plays in its own key. The island theme has three layers that join
    /// as targets light up, and the whole theme plays once the level is solved. Pure rules; Lumo.Game.Fx makes the sound.
    /// </summary>
    public static class Sonify
    {
        /// <summary>Music layers of an island theme: pad, arpeggio, melody.</summary>
        public const int LayerCount = 3;

        // C D E G A, then the octave: the five-note motif of the main theme (docs/09).
        static readonly int[] Pentatonic = { 0, 2, 4, 7, 9, 12, 14, 16 };

        // Key of each island as a MIDI root (0 = map and menus): C, D, F, G, A, E, B♭, C an octave up for the finale.
        static readonly int[] Roots = { 60, 60, 62, 65, 67, 57, 64, 58, 72 };

        /// <summary>MIDI root note of an island's key; anything unknown plays in the map's key.</summary>
        public static int Root(int island) => island >= 0 && island < Roots.Length ? Roots[island] : Roots[0];

        /// <summary>Scale step of a light color: primaries low, mixes in the middle, white on top.</summary>
        public static int Step(LightColor color)
        {
            switch (color)
            {
                case LightColor.Red: return 0;
                case LightColor.Orange: return 1;
                case LightColor.Yellow: return 2;
                case LightColor.Green: return 3;
                case LightColor.Blue: return 4;
                case LightColor.Purple: return 5;
                case LightColor.White: return 7;
                default: return 2;
            }
        }

        /// <summary>MIDI note for a color on an island, an octave above the root.</summary>
        public static int Note(int island, LightColor color) => Root(island) + 12 + Degree(Step(color));

        /// <summary>The n-th note of the island's pentatonic scale counted from the root (wraps into higher octaves).</summary>
        public static int Degree(int step)
        {
            if (step < 0) step = 0;
            int octave = step / 5, inScale = step % 5;
            return octave * 12 + Pentatonic[inScale];
        }

        /// <summary>
        /// How many layers of the theme play: the pad always, the arpeggio once a third of the targets are lit,
        /// the melody from two thirds; all three when solved. Outside a level (targets 0) only the pad and melody's
        /// calm version play, which is two layers.
        /// </summary>
        public static int Layers(int satisfied, int targets, bool solved)
        {
            if (solved) return LayerCount;
            if (targets <= 0) return 2;
            if (satisfied * 3 >= targets * 2) return 3;
            if (satisfied * 3 >= targets) return 2;
            return 1;
        }

        /// <summary>Frequency of a MIDI note in hertz (A4 = 440), for the synthesizer.</summary>
        public static double Hz(int midi) => 440.0 * System.Math.Pow(2.0, (midi - 69) / 12.0);
    }
}
