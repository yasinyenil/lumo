using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Marks a piece the player can turn (mirror, turning mirror, prism, Lumo) and carries its piece index.
    /// PuzzleManager finds it under the finger: a tap turns the piece one step, and so does a sideways drag
    /// (docs/04 "Mobil kontrol"). No rules here; the move goes through Lumo.Core like every other.
    /// </summary>
    public sealed class MirrorController : MonoBehaviour
    {
        /// <summary>Screen distance (in panel-independent pixels, scaled by DPI) that counts as a drag rather than a tap.</summary>
        public const float DragThresholdInches = 0.18f;

        public int PieceIndex { get; private set; } = -1;

        public void Init(int pieceIndex) => PieceIndex = pieceIndex;

        public static float DragThresholdPixels => (Screen.dpi > 0f ? Screen.dpi : 160f) * DragThresholdInches;

        /// <summary>A short bounce when the piece turns, so the change reads even with effects reduced.</summary>
        public void Nudge() => _nudge = 1f;

        float _nudge;

        void Update()
        {
            if (_nudge <= 0f) return;
            _nudge = Mathf.Max(0f, _nudge - Time.deltaTime * 5f);
            float s = 1f + Mathf.Sin(_nudge * Mathf.PI) * 0.08f;
            transform.localScale = new Vector3(s, 1f / s, s);
        }
    }
}
