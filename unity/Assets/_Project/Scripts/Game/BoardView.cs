using System.Collections.Generic;
using Lumo.Core;
using UnityEngine;

namespace Lumo.Game
{
    /// <summary>
    /// Draws a Board with plain shapes and line beams (the Faz 2 placeholder art) and maps screen taps to cells.
    /// Presentation only: the board's state comes from Lumo.Core. Every light color also carries a symbol
    /// (red ●, yellow ▲, blue ■, orange ◆, green ✚, purple ★; docs/08), drawn from shapes so no font is needed.
    /// </summary>
    public sealed class BoardView
    {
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
        static readonly Color SymbolColor = new Color(0.08f, 0.08f, 0.1f, 0.85f);

        readonly Camera _cam;
        readonly Sprite _square;
        readonly Sprite _circle;
        readonly Sprite _triangle;
        readonly Material _lineMaterial;
        readonly List<Transform> _pieceRoots = new List<Transform>();
        readonly List<SpriteRenderer> _pieceBodies = new List<SpriteRenderer>();
        readonly List<LineRenderer> _beams = new List<LineRenderer>();
        Transform _root;
        Board _board;

        public float BeamWidth { get; set; } = 0.14f;

        public BoardView(Camera cam)
        {
            _cam = cam;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
            _cam.transform.position = new Vector3(0f, 0f, -10f);

            _square = MakeSprite(4, (x, y, n) => true);
            _circle = MakeSprite(32, (x, y, n) => (x - n / 2f + 0.5f) * (x - n / 2f + 0.5f) + (y - n / 2f + 0.5f) * (y - n / 2f + 0.5f) <= n * n / 4f);
            _triangle = MakeSprite(32, (x, y, n) => Mathf.Abs(x - n / 2f + 0.5f) <= (n - y) * 0.5f);
            _lineMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        static Sprite MakeSprite(int n, System.Func<int, int, int, bool> inside)
        {
            var tex = new Texture2D(n, n) { filterMode = n <= 4 ? FilterMode.Point : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                pixels[y * n + x] = inside(x, y, n) ? Color.white : Color.clear;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        public Board Board => _board;

        public void Show(Board board)
        {
            Clear();
            _board = board;
            BuildStatic();
        }

        public void Clear()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            _root = null;
            _board = null;
            _pieceRoots.Clear();
            _pieceBodies.Clear();
            _beams.Clear();
        }

        Vector3 CellToWorld(float x, float y) =>
            new Vector3(x - (_board.Width - 1) * 0.5f, y - (_board.Height - 1) * 0.5f, 0f);

        /// <summary>Fits the grid between a top and a bottom band of the screen (in pixels) kept for the HUD.</summary>
        public void Fit(float topPx, float bottomPx)
        {
            if (_board == null) return;
            float screenH = Mathf.Max(1, Screen.height);
            float free = Mathf.Max(0.2f, 1f - (topPx + bottomPx) / screenH);
            float byHeight = (_board.Height + 0.6f) * 0.5f / free;
            float byWidth = (_board.Width + 0.6f) * 0.5f / Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = Mathf.Max(byHeight, byWidth);
            // Shift so the grid centres in the free band rather than the whole screen.
            float worldPerPx = 2f * _cam.orthographicSize / screenH;
            _cam.transform.position = new Vector3(0f, (topPx - bottomPx) * 0.5f * worldPerPx, -10f);
        }

        /// <summary>Grid cell under a screen point (Unity screen space, origin bottom left); false outside the grid.</summary>
        public bool ScreenToCell(Vector2 screen, out int x, out int y)
        {
            x = y = -1;
            if (_board == null) return false;
            var world = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            x = Mathf.RoundToInt(world.x + (_board.Width - 1) * 0.5f);
            y = Mathf.RoundToInt(world.y + (_board.Height - 1) * 0.5f);
            return x >= 0 && y >= 0 && x < _board.Width && y < _board.Height;
        }

        SpriteRenderer MakeQuad(Transform parent, string name, Color color, Vector3 localPos, Vector2 scale, int order, Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite ?? _square;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>The shape that stands for a light color, so color is never the only cue.</summary>
        void AddSymbol(Transform parent, LightColor color, int order)
        {
            const float s = 0.26f;
            switch (color)
            {
                case LightColor.Red:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, Vector2.one * s, order, _circle);
                    break;
                case LightColor.Yellow:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, Vector2.one * s, order, _triangle);
                    break;
                case LightColor.Blue:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, Vector2.one * s * 0.85f, order);
                    break;
                case LightColor.Orange:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, Vector2.one * s * 0.8f, order).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
                case LightColor.Green:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, new Vector2(s, s * 0.3f), order);
                    MakeQuad(parent, "Symbol2", SymbolColor, Vector3.zero, new Vector2(s * 0.3f, s), order);
                    break;
                case LightColor.Purple:
                    MakeQuad(parent, "Symbol", SymbolColor, Vector3.zero, Vector2.one * s * 0.75f, order);
                    MakeQuad(parent, "Symbol2", SymbolColor, Vector3.zero, Vector2.one * s * 0.75f, order).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
            }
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
                        MakeQuad(pieceRoot, "Rim", p.Type == PieceType.TimedLamp ? ClockColor : new Color(0.05f, 0.05f, 0.05f),
                            Vector3.zero, Vector2.one * 0.74f, 4);
                        body = MakeQuad(pieceRoot, "Body", Color.gray, Vector3.zero, Vector2.one * 0.6f, 5);
                        if (p.Color != LightColor.White) AddSymbol(pieceRoot, p.Color, 6);
                        break;
                    case PieceType.Mirror:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, new Vector2(1.2f, 0.12f), 4);
                        break;
                    case PieceType.Portal:
                        MakeQuad(pieceRoot, "Rim", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.8f, 4, _circle);
                        body = MakeQuad(pieceRoot, "Body", PortalColor, Vector3.zero, Vector2.one * 0.66f, 5, _circle);
                        MakeQuad(pieceRoot, "Core", PairTint(p.Pair), Vector3.zero, Vector2.one * 0.3f, 6, _circle);
                        break;
                    case PieceType.Ice:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : IceColor, Vector3.zero, Vector2.one * 0.86f, 4);
                        if (p.State != 2)
                            MakeQuad(pieceRoot, "Frozen", MirrorMovable, Vector3.zero, new Vector2(1.1f, 0.1f), 5).transform.localRotation =
                                Quaternion.Euler(0f, 0f, p.State == 0 ? 45f : -45f);
                        break;
                    case PieceType.Slot:
                        body = MakeQuad(pieceRoot, "Body", SlotColor, Vector3.zero, Vector2.one * 0.9f, 1);
                        MakeQuad(pieceRoot, "Inner", CellA, Vector3.zero, Vector2.one * 0.7f, 2);
                        break;
                    case PieceType.Glass:
                        MakeQuad(pieceRoot, "Frame", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.84f, 4);
                        body = MakeQuad(pieceRoot, "Body", GlassTint(p.Color), Vector3.zero, Vector2.one * 0.72f, 5);
                        AddSymbol(pieceRoot, p.Color, 6);
                        break;
                    case PieceType.Prism:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, 0.08f, 0f), new Vector2(0.9f, 0.18f), 4);
                        MakeQuad(pieceRoot, "Stem", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, -0.2f, 0f), new Vector2(0.18f, 0.42f), 4);
                        break;
                    case PieceType.Rotor:
                        MakeQuad(pieceRoot, "Hub", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, Vector2.one * 0.26f, 5, _circle);
                        body = MakeQuad(pieceRoot, "Body", RotorRunning, Vector3.zero, new Vector2(1.2f, 0.16f), 4);
                        break;
                    default:
                        body = MakeQuad(pieceRoot, "Body", SourceColor, Vector3.zero, Vector2.one * 0.62f, 4, _circle);
                        MakeQuad(pieceRoot, "Nozzle", SourceColor, new Vector3(0f, 0.38f, 0f), new Vector2(0.22f, 0.22f), 4);
                        if (!p.Fixed) MakeQuad(pieceRoot, "Ring", MirrorMovable, Vector3.zero, Vector2.one * 0.3f, 5, _circle);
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

        public static Color ToColor(LightColor c)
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

        /// <param name="hintPiece">Piece to highlight for a hint, or -1.</param>
        /// <param name="selected">Glass, portal or ice the player picked up, or -1.</param>
        /// <param name="pulse">0..1 animation phase; pass a constant when reduced motion is on.</param>
        public void Refresh(int hintPiece, int selected, float pulse)
        {
            if (_board == null) return;
            var beam = _board.Simulate();
            var pieces = _board.Level.Pieces;

            Color Mark(int i, Color baseColor) =>
                i == selected ? Color.Lerp(baseColor, Color.white, pulse) : i == hintPiece ? Color.Lerp(baseColor, HintColor, pulse) : baseColor;

            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p.IsMobile)
                {
                    var (mx, my) = _board.PositionOf(i);
                    _pieceRoots[i].localPosition = CellToWorld(mx, my);
                }

                switch (p.Type)
                {
                    case PieceType.Mirror:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, _board.GetState(i) == 0 ? 45f : -45f);
                        _pieceBodies[i].color = Mark(i, p.Fixed ? MirrorFixed : MirrorMovable);
                        break;
                    case PieceType.Rotor:
                    {
                        int st = _board.GetState(i);
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, RotorState.Orientation(st) == 0 ? 45f : -45f);
                        _pieceBodies[i].color = Mark(i, RotorState.IsRunning(st) ? RotorRunning : RotorStopped);
                        break;
                    }
                    case PieceType.Portal:
                        _pieceBodies[i].color = Mark(i, PortalColor);
                        break;
                    case PieceType.Ice:
                        _pieceBodies[i].color = Mark(i, p.Fixed ? MirrorFixed : IceColor);
                        break;
                    case PieceType.Glass:
                        _pieceBodies[i].color = Mark(i, GlassTint(p.Color));
                        break;
                    case PieceType.Prism:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, -90f * (_board.GetState(i) - (int)Dir.S));
                        _pieceBodies[i].color = Mark(i, p.Fixed ? MirrorFixed : PrismColor);
                        break;
                    case PieceType.Source:
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, -90f * _board.GetState(i));
                        _pieceBodies[i].color = Mark(i, SourceColor);
                        break;
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                    {
                        bool awake = p.IsAwake(_board.GetState(i));
                        bool lit = awake && LightColors.Satisfies(p.Color, beam.ReceivedAt(i));
                        if (p.Type == PieceType.TimedLamp)
                            _pieceRoots[i].Find("Rim").GetComponent<SpriteRenderer>().color = awake ? ClockColor : Color.Lerp(ClockColor, Color.black, 0.75f);
                        var want = ToColor(p.Color);
                        _pieceBodies[i].color = lit ? want : Color.Lerp(want, Color.black, 0.7f);
                        break;
                    }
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
            line.widthMultiplier = BeamWidth;
            line.numCapVertices = 2;
            line.sortingOrder = 3;
            return line;
        }
    }
}
