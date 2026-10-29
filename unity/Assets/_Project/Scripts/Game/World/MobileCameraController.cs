using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lumo.Game.World
{
    /// <summary>
    /// Simple camera control for phones (docs/06 "Kamera"): three Cinemachine cameras — the whole archipelago, one
    /// island, the puzzle board — and the brain blends between them. Each is placed so its subject fills the part of
    /// the screen the HUD leaves free. On the board a two-finger pinch (or the mouse wheel) zooms a little and a
    /// two-finger drag tilts the view a little; one finger is always for the puzzle.
    /// </summary>
    public sealed class MobileCameraController : MonoBehaviour
    {
        public enum Shot { Overview, Island, Puzzle }

        [SerializeField] Camera cam;
        [SerializeField] CinemachineCamera overview;
        [SerializeField] CinemachineCamera island;
        [SerializeField] CinemachineCamera puzzle;

        Shot _shot;
        Bounds _subject;
        Rect _free;
        float _pitch, _yaw;
        float _zoom = 1f, _orbit;
        bool _drift;
        Vector2 _lastMid;
        float _lastSpan;
        float _punch;

        public Camera Camera => cam;
        public bool ReducedMotion { get; set; }

        public void Setup(Camera camera, CinemachineCamera overviewCam, CinemachineCamera islandCam, CinemachineCamera puzzleCam)
        {
            cam = camera;
            overview = overviewCam;
            island = islandCam;
            puzzle = puzzleCam;
        }

        /// <param name="free">Screen rectangle in pixels (origin bottom left) the subject should fill.</param>
        /// <param name="drift">The title screen slowly sways the view.</param>
        public void ShowOverview(Bounds world, Rect free, bool drift = false)
        {
            _drift = drift;
            Go(Shot.Overview, world, free, 48f, 0f);
        }

        public void ShowIsland(Vector3 center, Rect free) => Go(Shot.Island, new Bounds(center + Vector3.up * 1.5f, new Vector3(24f, 4f, 22f)), free, 40f, 0f);

        public void ShowPuzzle(Bounds board, Rect free)
        {
            _zoom = 1f;
            _orbit = 0f;
            Go(Shot.Puzzle, board, free, 56f, 0f);
        }

        /// <summary>Re-frames after the free rectangle changed (rotation, safe area, HUD layout).</summary>
        public void Reframe(Rect free)
        {
            _free = free;
            Place();
        }

        void Go(Shot shot, Bounds subject, Rect free, float pitch, float yaw)
        {
            _shot = shot;
            _subject = subject;
            _free = free;
            _pitch = pitch;
            _yaw = yaw;
            Place();
            Prioritize(overview, shot == Shot.Overview);
            Prioritize(island, shot == Shot.Island);
            Prioritize(puzzle, shot == Shot.Puzzle);
        }

        static void Prioritize(CinemachineCamera c, bool on)
        {
            if (c == null) return;
            c.Priority.Enabled = true;
            c.Priority.Value = on ? 20 : 0;
        }

        CinemachineCamera Current => _shot == Shot.Overview ? overview : _shot == Shot.Island ? island : puzzle;

        /// <summary>
        /// Puts the current camera where the subject's box fits the free rectangle, then shifts it sideways so the
        /// subject sits in that rectangle's middle rather than the screen's.
        /// </summary>
        void Place()
        {
            var c = Current;
            if (c == null || cam == null) return;
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            var free = _free.width > 1f ? _free : new Rect(0, 0, sw, sh);
            float vfov = c.Lens.FieldOfView * Mathf.Deg2Rad;
            float tanV = Mathf.Tan(vfov * 0.5f), tanH = tanV * sw / sh;
            float fw = free.width / sw, fh = free.height / sh;

            float pitch = _pitch + (_shot == Shot.Puzzle ? _orbit * 0.25f : 0f);
            float yaw = _yaw + (_shot == Shot.Puzzle ? _orbit : 0f) + (_drift && !ReducedMotion ? Mathf.Sin(Time.time * 0.12f) * 6f : 0f);
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var size = _subject.size;
            float sinP = Mathf.Sin(pitch * Mathf.Deg2Rad), cosP = Mathf.Cos(pitch * Mathf.Deg2Rad);
            float halfW = size.x * 0.5f;
            float halfH = (size.z * sinP + size.y * cosP) * 0.5f;
            float dist = Mathf.Max(halfW / (tanH * fw), halfH / (tanV * fh)) * (_shot == Shot.Overview ? 1.22f : _shot == Shot.Island ? 1.12f : 1.04f);
            if (_shot == Shot.Puzzle) dist /= _zoom * (1f + 0.05f * Mathf.Sin((1f - _punch) * Mathf.PI));

            float ox = (free.center.x / sw - 0.5f) * 2f, oy = (free.center.y / sh - 0.5f) * 2f;
            var pos = _subject.center - rot * Vector3.forward * dist
                      - rot * Vector3.right * (ox * dist * tanH) - rot * Vector3.up * (oy * dist * tanV);
            c.transform.SetPositionAndRotation(pos, rot);
            var lens = c.Lens;
            lens.NearClipPlane = Mathf.Max(0.1f, dist * 0.05f);
            lens.FarClipPlane = dist * 6f + 200f;
            c.Lens = lens;
        }

        /// <summary>A short push towards the board when it is solved (not with effects reduced, docs/08).</summary>
        public void Punch()
        {
            if (!ReducedMotion && _shot == Shot.Puzzle) _punch = 1f;
        }

        void Update()
        {
            if (_drift) Place();
            if (_shot != Shot.Puzzle) return;

            bool changed = false;
            if (_punch > 0f)
            {
                _punch = Mathf.Max(0f, _punch - Time.unscaledDeltaTime / 0.45f);
                changed = true;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f)
                {
                    _zoom = Mathf.Clamp(_zoom * (1f + Mathf.Sign(wheel) * 0.08f), 0.85f, 1.6f);
                    changed = true;
                }
            }

            var touch = Touchscreen.current;
            if (touch != null)
            {
                int down = 0;
                Vector2 a = default, b = default;
                foreach (var t in touch.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (down == 0) a = t.position.ReadValue();
                    else if (down == 1) b = t.position.ReadValue();
                    down++;
                }
                if (down >= 2)
                {
                    var mid = (a + b) * 0.5f;
                    float span = (a - b).magnitude;
                    if (_lastSpan > 0f)
                    {
                        _zoom = Mathf.Clamp(_zoom * span / _lastSpan, 0.85f, 1.6f);
                        _orbit = Mathf.Clamp(_orbit + (mid.x - _lastMid.x) / Screen.width * 40f, -18f, 18f);
                        changed = true;
                    }
                    _lastMid = mid;
                    _lastSpan = span;
                }
                else _lastSpan = 0f;
            }

            if (changed) Place();
        }

        /// <summary>Two fingers are on the screen: the UI should not treat it as a puzzle tap.</summary>
        public bool Gesturing => _lastSpan > 0f;
    }
}
