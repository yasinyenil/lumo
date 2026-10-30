namespace Lumo.Game.Flow
{
    /// <summary>
    /// Adaptive quality (docs/06 "Performans bütçesi"): averages frame times over short windows and steps the quality
    /// level down when the device keeps missing its frame budget (a slow GPU, or a phone getting hot). It only steps
    /// down within a session: with the frame rate capped, frame times cannot show spare headroom, and flickering
    /// between levels looks worse than staying one level lower. Times are integer microseconds; one-off spikes
    /// (loading, coming back from the background) are ignored.
    /// </summary>
    public sealed class FrameBudget
    {
        /// <summary>Length of one averaging window.</summary>
        public const int WindowMicros = 2_000_000;

        /// <summary>A single frame longer than this is a hitch (loading, app switch), not a sign of a slow device.</summary>
        public const int SpikeMicros = 250_000;

        /// <summary>Slow windows in a row before stepping down.</summary>
        public const int SlowWindows = 2;

        readonly int _budgetMicros;
        long _sum;
        int _frames;
        int _slow;
        bool _cooldown;

        public int Level { get; private set; }

        /// <param name="targetFps">Frame rate the game aims for (60 on phones).</param>
        /// <param name="startLevel">Quality level chosen at startup; the highest this ever reports.</param>
        public FrameBudget(int targetFps, int startLevel)
        {
            _budgetMicros = 1_000_000 / (targetFps > 0 ? targetFps : 60);
            Level = startLevel < 0 ? 0 : startLevel;
        }

        /// <summary>Feeds one frame's duration; returns true when <see cref="Level"/> changed.</summary>
        public bool Sample(int frameMicros)
        {
            if (frameMicros <= 0 || frameMicros > SpikeMicros) return false;
            _sum += frameMicros;
            _frames++;
            if (_sum < WindowMicros) return false;

            long average = _sum / _frames;
            _sum = 0;
            _frames = 0;

            // The window right after a change still holds frames from the old level.
            if (_cooldown)
            {
                _cooldown = false;
                return false;
            }

            // Slow: the average frame is over 1.2× the budget (below ~50 fps at a 60 fps target).
            _slow = average * 5 > _budgetMicros * 6L ? _slow + 1 : 0;
            if (_slow < SlowWindows || Level == 0) return false;

            Level--;
            _slow = 0;
            _cooldown = true;
            return true;
        }
    }
}
