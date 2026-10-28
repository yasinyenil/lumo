namespace Lumo.Core
{
    /// <summary>How strong a beam is. Each source has one; a dimmable source can change it (docs/04 "Işık yoğunluğu").</summary>
    public enum Intensity
    {
        /// <summary>Kısık: barely a glow. Wakes nothing that needs strong light, disturbs nobody.</summary>
        Dim = 0,
        /// <summary>Yumuşak: enough for lamps, gentle enough for Sisli.</summary>
        Soft = 1,
        /// <summary>Parlak: the default. Wakes sleeping plants; too much for Sisli and shaded corners.</summary>
        Bright = 2,
    }

    public static class Intensities
    {
        public static bool TryParse(string s, out Intensity i)
        {
            switch (s)
            {
                case "bright": i = Intensity.Bright; return true;
                case "soft": i = Intensity.Soft; return true;
                case "dim": i = Intensity.Dim; return true;
                default: i = Intensity.Bright; return false;
            }
        }
    }

    /// <summary>
    /// A source's state packs its facing (bits 0-1) and how far it is dimmed (bits 2-3: 0 bright, 1 soft, 2 dim),
    /// so a bright source's state is just its Dir, as before intensity existed.
    /// </summary>
    public static class SourceState
    {
        /// <summary>State count of a dimmable source: 4 facings × 3 intensities.</summary>
        public const int DimmableCount = 12;

        public static int Encode(Dir dir, Core.Intensity intensity) => (int)dir | ((int)Core.Intensity.Bright - (int)intensity) << 2;

        public static Dir Facing(int state) => (Dir)(state & 3);

        public static Core.Intensity Intensity(int state) => (Core.Intensity)((int)Core.Intensity.Bright - (state >> 2));

        /// <summary>Turns the source clockwise, keeping its intensity.</summary>
        public static int Turn(int state) => (state & ~3) | ((state + 1) & 3);

        /// <summary>Bright → soft → dim → bright, keeping the facing.</summary>
        public static int Dim(int state) => (state & 3) | (((state >> 2) + 1) % 3) << 2;
    }
}
