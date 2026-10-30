using Lumo.Core;
using Lumo.Game.Flow;
using Lumo.Game.World;

namespace Lumo.Game.Fx
{
    /// <summary>
    /// What the player hears and feels while solving (docs/08 "Haptik", docs/09 "Ses"): a tink and a light tick per
    /// move, the color's note and a firmer tap when light satisfies a target, the island theme gaining layers as lamps
    /// light, and the fanfare, success tap and camera push when the board is solved. Settings decide what is on.
    /// </summary>
    public sealed class PuzzleFeedback
    {
        readonly PuzzleManager _puzzle;
        readonly AudioDirector _audio;
        readonly MobileCameraController _cameras;

        /// <summary>Settings.Haptics, and off while effects are reduced (docs/08 "Efektleri azalt").</summary>
        public bool Haptics { get; set; } = true;

        public PuzzleFeedback(PuzzleManager puzzle, AudioDirector audio, MobileCameraController cameras)
        {
            _puzzle = puzzle;
            _audio = audio;
            _cameras = cameras;
            puzzle.Moved += OnMoved;
            puzzle.Undone += OnUndone;
            puzzle.Lit += OnLit;
            puzzle.Celebrated += OnCelebrated;
            puzzle.SparkLit += OnSparkLit;
            puzzle.Changed += UpdateLayers;
        }

        int Island => _puzzle.Session?.Level.Island ?? 0;

        void Buzz(HapticKind kind)
        {
            if (Haptics) Fx.Haptics.Play(kind);
        }

        void OnMoved(Move move)
        {
            // Waiting (a tick of time) is silent; every other move makes the glass sound.
            if (move.Kind == MoveKind.Wait) return;
            _audio.Tink(Island, move.Kind == MoveKind.Dim ? 0 : 2);
            Buzz(HapticKind.Tick);
        }

        void OnUndone() => _audio.Undo(Island);

        void OnLit(int piece, LightColor color)
        {
            _audio.Lit(Island, color);
            Buzz(HapticKind.Lit);
        }

        void OnSparkLit()
        {
            _audio.Star(2);
            Buzz(HapticKind.Lit);
        }

        void OnCelebrated()
        {
            _audio.Fanfare(Island);
            _audio.SetLayers(Sonify.LayerCount);
            Buzz(HapticKind.Success);
            _cameras.Punch();
        }

        /// <summary>The theme's layers follow how many targets are satisfied right now.</summary>
        public void UpdateLayers()
        {
            var session = _puzzle.Session;
            if (session == null) return;
            var beam = session.Board.Simulate();
            // Solved keeps the current layers until the celebration adds the last one, in step with the fanfare.
            if (beam.IsSolved) return;
            _audio.SetLayers(Sonify.Layers(beam.SatisfiedLampCount, beam.LampCount, false));
        }
    }
}
