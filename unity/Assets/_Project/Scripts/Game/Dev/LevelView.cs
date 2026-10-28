using System.Collections.Generic;
using Lumo.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lumo.Game.Dev
{
    /// <summary>
    /// Faz 1 gray-box player: draws a level with plain squares and lines and lets you tap pieces.
    /// Dev-only, so its HUD labels are not localized. Real presentation replaces this in Faz 2.
    /// Keys: Z undo, R reset, H hint, W wait (levels with a timed lamp), N next, P previous.
    /// Rotors are orange bars (bright while running, dark when stopped); every move turns the running ones.
    /// Prisms are pale yellow T shapes; light coming up the stem splits to both ends of the bar.
    /// Color glass: tap to pick it up (it pulses), tap an empty cell to put it down (only a pedestal, if the level has any).
    /// Ice: tap to select, then tap a cell in the direction to push it; it slides until something stops it.
    /// Portals are violet; partners share the core tint. A white rim means it can be carried like glass.
    /// Timed lamps have a lilac rim that is bright only on the ticks they can be lit; Wait advances the clock.
    /// </summary>
    public sealed class LevelView : MonoBehaviour
    {
        [SerializeField] TextAsset[] levels = new TextAsset[0];
        [SerializeField] int startIndex;
        [SerializeField] float beamWidth = 0.14f;

        const float HudHeight = 80f;

        static readonly Color CellA = new Color(0.12f, 0.14f, 0.20f);
        static readonly Color CellB = new Color(0.15f, 0.17f, 0.24f);
        static readonly Color WallColor = new Color(0.32f, 0.26f, 0.22f);
        static readonly Color FogColor = new Color(0.75f, 0.76f, 0.80f, 0.55f);
        static readonly Color MirrorMovable = new Color(0.75f, 0.92f, 1f);
        static readonly Color MirrorFixed = new Color(0.42f, 0.47f, 0.52f);
        static readonly Color RotorRunning = new Color(1f, 0.62f, 0.25f);
        static readonly Color RotorStopped = new Color(0.62f, 0.42f, 0.25f);
        static readonly Color ClockColor = new Color(0.85f, 0.6f, 1f);
        static readonly Color PortalColor = new Color(0.45f, 0.3f, 0.75f);
        static readonly Color IceColor = new Color(0.72f, 0.88f, 0.98f, 0.8f);
        static readonly Color SlotColor = new Color(0.45f, 0.42f, 0.38f);
        static readonly Color PrismColor = new Color(0.95f, 0.9f, 0.45f);
        static readonly Color SourceColor = new Color(1f, 0.85f, 0.25f);
        static readonly Color HintColor = new Color(1f, 0.45f, 0.9f);

        Camera _cam;
        Sprite _square;
        Material _lineMaterial;
        Transform _root;
        Board _board;
        int _index;
        int _par;
        int _hintPiece = -1;
        int _carried = -1;
        float _startTime;
        float _solvedTime = -1f;
        string _error;

        readonly List<Transform> _pieceRoots = new List<Transform>();
        readonly List<SpriteRenderer> _pieceBodies = new List<SpriteRenderer>();
        readonly List<LineRenderer> _beams = new List<LineRenderer>();

        void Awake()
        {
            _cam = Camera.main;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
            _cam.transform.position = new Vector3(0f, 0f, -10f);

            var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
            var pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            _lineMaterial = new Material(Shader.Find("Sprites/Default"));

            Load(startIndex);
        }

        void Load(int index)
        {
            if (_root != null) Destroy(_root.gameObject);
            _pieceRoots.Clear();
            _pieceBodies.Clear();
            _beams.Clear();
            _board = null;
            _error = null;
            _hintPiece = -1;
            _carried = -1;
            _solvedTime = -1f;
            _startTime = Time.time;

            if (levels.Length == 0)
            {
                _error = "No levels assigned. Use Lumo > Graybox > Create Level Scene.";
                return;
            }

            _index = (index % levels.Length + levels.Length) % levels.Length;
            try
            {
                var level = LevelJson.Parse(levels[_index].text);
                _board = new Board(level);
                _par = level.Par >= 0 ? level.Par : Solver.Solve(level).Par;
            }
            catch (LevelFormatException e)
            {
                _error = e.Message;
                return;
            }

            BuildStatic();
            FitCamera();
            Refresh();
        }

        Vector3 CellToWorld(float x, float y) =>
            new Vector3(x - (_board.Width - 1) * 0.5f, y - (_board.Height - 1) * 0.5f, 0f);

        void FitCamera()
        {
            // The top and bottom HUD bands are not available to the grid.
            float free = Mathf.Max(0.2f, 1f - 2f * HudHeight * GuiScale / Mathf.Max(1, Screen.height));
            float byHeight = (_board.Height + 1f) * 0.5f / free;
            float byWidth = (_board.Width + 1f) * 0.5f / Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = Mathf.Max(byHeight, byWidth);
        }

        SpriteRenderer MakeQuad(Transform parent, string name, Color color, Vector3 localPos, Vector2 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _square;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        void BuildStatic()
        {
            _root = new GameObject("Board").transform;

            for (int y = 0; y < _board.Height; y++)
            for (int x = 0; x < _board.Width; x++)
                MakeQuad(_root, $"Cell {x},{y}", (x + y) % 2 == 0 ? CellA : CellB, CellToWorld(x, y), Vector2.one * 0.98f, 0);

            var pieces = _board.Level.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var pieceRoot = new GameObject($"{i} {p.Type}").transform;
                pieceRoot.SetParent(_root, false);
                pieceRoot.localPosition = CellToWorld(p.X, p.Y);
                _pieceRoots.Add(pieceRoot);

                SpriteRenderer body;
                switch (p.Type)
                {
                    case PieceType.Wall:
                        body = MakeQuad(pieceRoot, "Body", WallColor, Vector3.zero, Vector2.one * 0.94f, 4);
                        break;
                    case PieceType.Fog:
                        body = MakeQuad(pieceRoot, "Body", FogColor, Vector3.zero, Vector2.one, 5);
                        break;
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                        // A timed lamp has a clock-colored rim that brightens while its window is open.
                        MakeQuad(pieceRoot, "Rim", p.Type == PieceType.TimedLamp ? ClockColor : new Color(0.05f, 0.05f, 0.05f),
                            Vector3.zero, Vector2.one * 0.74f, 4);
                        body = MakeQuad(pieceRoot, "Body", Color.gray, Vector3.zero, Vector2.one * 0.6f, 4);
                        body.sortingOrder = 5;
                        break;
                    case PieceType.Mirror:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, new Vector2(1.2f, 0.12f), 4);
                        break;
                    case PieceType.Portal:
                        // Violet ring; a movable portal has a white rim. Partners share the inner tint.
                        MakeQuad(pieceRoot, "Rim", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.8f, 4);
                        body = MakeQuad(pieceRoot, "Body", PortalColor, Vector3.zero, Vector2.one * 0.66f, 5);
                        MakeQuad(pieceRoot, "Core", PairTint(p.Pair), Vector3.zero, Vector2.one * 0.3f, 6);
                        break;
                    case PieceType.Ice:
                        // Pale blue block; a frozen mirror shows as a bar inside it.
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : IceColor, Vector3.zero, Vector2.one * 0.86f, 4);
                        if (p.State != 2)
                        {
                            var bar = MakeQuad(pieceRoot, "Frozen", MirrorMovable, Vector3.zero, new Vector2(1.1f, 0.1f), 5);
                            bar.transform.localRotation = Quaternion.Euler(0f, 0f, p.State == 0 ? 45f : -45f);
                        }
                        break;
                    case PieceType.Slot:
                        // Pedestal: a dark frame the glass sits in.
                        body = MakeQuad(pieceRoot, "Body", SlotColor, Vector3.zero, Vector2.one * 0.9f, 1);
                        MakeQuad(pieceRoot, "Inner", CellA, Vector3.zero, Vector2.one * 0.7f, 2);
                        break;
                    case PieceType.Glass:
                        // Translucent tinted pane; fixed glass gets a gray frame.
                        MakeQuad(pieceRoot, "Frame", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.84f, 4);
                        body = MakeQuad(pieceRoot, "Body", GlassTint(p.Color), Vector3.zero, Vector2.one * 0.72f, 5);
                        break;
                    case PieceType.Prism:
                        // A T: the bar across the cell and the stem pointing to the state's direction (drawn for S).
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, 0.08f, 0f), new Vector2(0.9f, 0.18f), 4);
                        MakeQuad(pieceRoot, "Stem", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, -0.2f, 0f), new Vector2(0.18f, 0.42f), 4);
                        break;
                    case PieceType.Rotor:
                        // Hub marks a rotor; a fixed rotor cannot be stopped, so its hub is gray.
                        MakeQuad(pieceRoot, "Hub", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, Vector2.one * 0.26f, 5);
                        body = MakeQuad(pieceRoot, "Body", RotorRunning, Vector3.zero, new Vector2(1.2f, 0.16f), 4);
                        break;
                    default:
                        body = MakeQuad(pieceRoot, "Body", SourceColor, Vector3.zero, Vector2.one * 0.62f, 4);
                        MakeQuad(pieceRoot, "Nozzle", SourceColor, new Vector3(0f, 0.38f, 0f), new Vector2(0.22f, 0.22f), 4);
                        if (!p.Fixed) MakeQuad(pieceRoot, "Ring", MirrorMovable, Vector3.zero, Vector2.one * 0.3f, 5);
                        break;
                }
                _pieceBodies.Add(body);
            }
        }

        static Color PairTint(string pair)
        {
            int h = 0;
            foreach (char ch in pair ?? "") h = h * 31 + ch;
            return Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.5f, 1f);
        }

        static Color GlassTint(LightColor c)
        {
            var t = ToColor(c);
            t.a = 0.65f;
            return t;
        }

        static Color ToColor(LightColor c)
        {
            switch (c)
            {
                case LightColor.Red: return new Color(0.95f, 0.30f, 0.27f);
                case LightColor.Yellow: return new Color(1f, 0.85f, 0.2f);
                case LightColor.Blue: return new Color(0.3f, 0.6f, 1f);
                case LightColor.Orange: return new Color(1f, 0.55f, 0.2f);
                case LightColor.Green: return new Color(0.3f, 0.8f, 0.35f);
                case LightColor.Purple: return new Color(0.6f, 0.4f, 0.9f);
                case LightColor.White: return new Color(1f, 0.97f, 0.85f);
                default: return Color.clear;
            }
        }

        void Refresh()
        {
            var beam = _board.Simulate();
            var pieces = _board.Level.Pieces;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);

            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                switch (p.Type)
                {
                    case PieceType.Mirror:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, _board.GetState(i) == 0 ? 45f : -45f);
                        _pieceBodies[i].color = i == _hintPiece ? Color.Lerp(MirrorMovable, HintColor, pulse) : p.Fixed ? MirrorFixed : MirrorMovable;
                        break;
                    case PieceType.Rotor:
                    {
                        int st = _board.GetState(i);
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, RotorState.Orientation(st) == 0 ? 45f : -45f);
                        var baseColor = RotorState.IsRunning(st) ? RotorRunning : RotorStopped;
                        _pieceBodies[i].color = i == _hintPiece ? Color.Lerp(baseColor, HintColor, pulse) : baseColor;
                        break;
                    }
                    case PieceType.Portal:
                    {
                        var (px, py) = _board.PositionOf(i);
                        _pieceRoots[i].localPosition = CellToWorld(px, py);
                        _pieceBodies[i].color = i == _carried ? Color.Lerp(PortalColor, Color.white, pulse)
                            : i == _hintPiece ? Color.Lerp(PortalColor, HintColor, pulse) : PortalColor;
                        break;
                    }
                    case PieceType.Ice:
                    {
                        var (ix, iy) = _board.PositionOf(i);
                        _pieceRoots[i].localPosition = CellToWorld(ix, iy);
                        var baseColor = p.Fixed ? MirrorFixed : IceColor;
                        _pieceBodies[i].color = i == _carried ? Color.Lerp(baseColor, Color.white, pulse)
                            : i == _hintPiece ? Color.Lerp(baseColor, HintColor, pulse) : baseColor;
                        break;
                    }
                    case PieceType.Glass:
                    {
                        var (gx, gy) = _board.PositionOf(i);
                        _pieceRoots[i].localPosition = CellToWorld(gx, gy);
                        var tint = GlassTint(p.Color);
                        _pieceBodies[i].color = i == _carried ? Color.Lerp(tint, Color.white, pulse)
                            : i == _hintPiece ? Color.Lerp(tint, HintColor, pulse) : tint;
                        break;
                    }
                    case PieceType.Prism:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, -90f * (_board.GetState(i) - (int)Dir.S));
                        _pieceBodies[i].color = i == _hintPiece ? Color.Lerp(PrismColor, HintColor, pulse) : p.Fixed ? MirrorFixed : PrismColor;
                        break;
                    case PieceType.Source:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, -90f * (int)SourceState.Facing(_board.GetState(i)));
                        _pieceBodies[i].color = i == _hintPiece ? Color.Lerp(SourceColor, HintColor, pulse) : SourceColor;
                        break;
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                        bool awake = p.IsAwake(_board.GetState(i));
                        bool lit = awake && LightColors.Satisfies(p.Color, beam.ReceivedAt(i));
                        if (p.Type == PieceType.TimedLamp)
                            _pieceRoots[i].Find("Rim").GetComponent<SpriteRenderer>().color = awake ? ClockColor : Color.Lerp(ClockColor, Color.black, 0.75f);
                        var want = ToColor(p.Color);
                        _pieceBodies[i].color = lit ? want : Color.Lerp(want, Color.black, 0.7f);
                        break;
                }
            }

            for (int s = 0; s < beam.Segments.Count; s++)
            {
                if (s >= _beams.Count) _beams.Add(MakeLine(s));
                var seg = beam.Segments[s];
                var end = new Vector2(seg.EndX, seg.EndY);
                if (seg.End == BeamEnd.Blocked || seg.End == BeamEnd.Exited)
                    end -= new Vector2(seg.Dir.Dx(), seg.Dir.Dy()) * 0.5f;

                var line = _beams[s];
                line.enabled = true;
                line.startColor = line.endColor = ToColor(seg.Color);
                line.SetPosition(0, CellToWorld(seg.StartX, seg.StartY));
                line.SetPosition(1, CellToWorld(end.x, end.y));
            }
            for (int s = beam.Segments.Count; s < _beams.Count; s++) _beams[s].enabled = false;
        }

        LineRenderer MakeLine(int index)
        {
            var go = new GameObject($"Beam {index}");
            go.transform.SetParent(_root, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.material = _lineMaterial;
            line.widthMultiplier = beamWidth;
            line.numCapVertices = 2;
            line.sortingOrder = 3;
            return line;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.nKey.wasPressedThisFrame) Load(_index + 1);
                if (kb.pKey.wasPressedThisFrame) Load(_index - 1);
            }

            if (_board == null) return;

            if (kb != null)
            {
                if (kb.zKey.wasPressedThisFrame) Undo();
                if (kb.rKey.wasPressedThisFrame) ResetLevel();
                if (kb.hKey.wasPressedThisFrame) Hint();
                if (kb.wKey.wasPressedThisFrame) Wait();
            }

            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame)
            {
                Vector2 screen = pointer.position.ReadValue();
                float hud = HudHeight * GuiScale;
                if (screen.y > hud && screen.y < Screen.height - hud) Tap(screen);
            }

            if (_hintPiece >= 0 || _carried >= 0) Refresh();
        }

        void Tap(Vector2 screen)
        {
            if (_board.IsSolved) return;

            var world = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            int x = Mathf.RoundToInt(world.x + (_board.Width - 1) * 0.5f);
            int y = Mathf.RoundToInt(world.y + (_board.Height - 1) * 0.5f);
            int piece = _board.PieceAt(x, y);

            // Ice: tap it to select, then tap any cell in the direction to push it.
            if (_carried >= 0 && _board.Level.Pieces[_carried].CanSlide && piece != _carried)
            {
                var (ix, iy) = _board.PositionOf(_carried);
                int dx = x - ix, dy = y - iy;
                if (dx == 0 && dy == 0) return;
                var dir = Mathf.Abs(dx) >= Mathf.Abs(dy) ? (dx > 0 ? Dir.E : Dir.W) : (dy > 0 ? Dir.N : Dir.S);
                if (!_board.TryApply(Move.Slide(_carried, dir))) return;
                _carried = -1;
                _hintPiece = -1;
                if (_board.IsSolved) _solvedTime = Time.time;
                Refresh();
                return;
            }

            // Glass: tap it to pick it up, then tap an empty cell to put it down.
            if (piece >= 0 && (_board.Level.Pieces[piece].CanCarry || _board.Level.Pieces[piece].CanSlide))
            {
                _carried = _carried == piece ? -1 : piece;
                Refresh();
                return;
            }
            if (_carried >= 0)
            {
                bool inside = x >= 0 && y >= 0 && x < _board.Width && y < _board.Height;
                if (!inside || !_board.TryApply(Move.Place(_carried, y * _board.Width + x))) return;
                _carried = -1;
            }
            else if (piece < 0 || !_board.TryApply(Move.Rotate(piece))) return;

            _hintPiece = -1;
            if (_board.IsSolved) _solvedTime = Time.time;
            Refresh();
        }

        void Undo()
        {
            if (!_board.Undo()) return;
            _hintPiece = -1;
            _carried = -1;
            if (!_board.IsSolved) _solvedTime = -1f;
            Refresh();
        }

        void ResetLevel()
        {
            _board.Reset();
            _hintPiece = -1;
            _carried = -1;
            _solvedTime = -1f;
            Refresh();
        }

        void Wait()
        {
            if (_board.IsSolved || !_board.TryApply(Move.Wait())) return;
            _hintPiece = -1;
            _carried = -1;
            if (_board.IsSolved) _solvedTime = Time.time;
            Refresh();
        }

        void Hint()
        {
            var move = Solver.NextHint(_board);
            _hintPiece = move.HasValue ? move.Value.PieceIndex : -1;
            Refresh();
        }

        static float GuiScale => Mathf.Max(1f, Screen.height / 900f);

        void OnGUI()
        {
            float s = GuiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            var label = new GUIStyle(GUI.skin.label) { fontSize = 22 };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 22 };

            if (_error != null)
            {
                label.normal.textColor = new Color(1f, 0.5f, 0.5f);
                GUI.Label(new Rect(16, 16, w - 32, 200), _error, label);
                if (levels.Length > 1 && GUI.Button(new Rect(16, h - HudHeight + 10, 200, 56), "Next >", button)) Load(_index + 1);
                return;
            }
            if (_board == null) return;

            float elapsed = (_solvedTime >= 0f ? _solvedTime : Time.time) - _startTime;
            GUI.Label(new Rect(16, 16, w - 32, 40),
                $"{_board.Level.Id}   moves {_board.MoveCount}   par {_par}   {elapsed:0.0}s", label);

            if (_board.IsSolved)
            {
                int stars = Scoring.Stars(_board.MoveCount, _par, _board.Level.EffectiveSlack(_par));
                var big = new GUIStyle(label) { fontSize = 34, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, h * 0.5f - 30, w, 60), "Solved  " + new string('*', stars) + new string('.', 3 - stars), big);
            }

            float bw = (w - 16 * 6) / 5f, by = h - HudHeight + 10;
            if (GUI.Button(new Rect(16, by, bw, 56), "< Prev", button)) Load(_index - 1);
            if (GUI.Button(new Rect(16 * 2 + bw, by, bw, 56), "Undo", button)) Undo();
            if (GUI.Button(new Rect(16 * 3 + bw * 2, by, bw, 56), "Reset", button)) ResetLevel();
            if (GUI.Button(new Rect(16 * 4 + bw * 3, by, bw, 56), "Hint", button)) Hint();
            if (GUI.Button(new Rect(16 * 5 + bw * 4, by, bw, 56), "Next >", button)) Load(_index + 1);
            if (_board.Level.HasClock && GUI.Button(new Rect(w - 16 - bw, by - 66, bw, 56), "Wait", button)) Wait();
        }
    }
}
