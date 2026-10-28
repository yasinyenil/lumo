using System.Collections.Generic;
using Lumo.Core;
using UnityEngine;

namespace Lumo.Game
{
    /// <summary>
    /// Draws a Board with generated shapes (soft tiles, glowing beams) and maps screen taps to cells.
    /// Presentation only: the board's state comes from Lumo.Core. Every light color also carries a symbol
    /// (red ●, yellow ▲, blue ■, orange ◆, green ✚, purple ★; docs/08), and gates show their number as dots,
    /// so neither color nor text is ever the only cue.
    /// </summary>
    public sealed class BoardView
    {
        static readonly Color TileA = new Color(0.16f, 0.19f, 0.36f, 0.92f);
        static readonly Color TileB = new Color(0.19f, 0.22f, 0.41f, 0.92f);
        static readonly Color WallColor = new Color(0.36f, 0.30f, 0.30f);
        static readonly Color WallTop = new Color(0.47f, 0.40f, 0.38f);
        static readonly Color FogColor = new Color(0.78f, 0.80f, 0.88f, 0.5f);
        static readonly Color MirrorMovable = new Color(0.72f, 0.93f, 1f);
        static readonly Color MirrorFixed = new Color(0.46f, 0.51f, 0.60f);
        static readonly Color RotorRunning = new Color(1f, 0.62f, 0.25f);
        static readonly Color RotorStopped = new Color(0.62f, 0.42f, 0.25f);
        static readonly Color ClockColor = new Color(0.85f, 0.6f, 1f);
        static readonly Color PortalColor = new Color(0.45f, 0.3f, 0.75f);
        static readonly Color IceColor = new Color(0.72f, 0.88f, 0.98f, 0.8f);
        static readonly Color SlotColor = new Color(0.40f, 0.42f, 0.55f);
        static readonly Color PrismColor = new Color(0.98f, 0.92f, 0.5f);
        static readonly Color SourceColor = new Color(1f, 0.80f, 0.34f);
        static readonly Color HintColor = new Color(1f, 0.45f, 0.9f);
        static readonly Color SymbolColor = new Color(0.08f, 0.08f, 0.1f, 0.85f);
        static readonly Color SisliColor = new Color(0.66f, 0.70f, 0.82f);
        static readonly Color SisliCalm = new Color(0.62f, 0.78f, 1f);
        static readonly Color ShadeColor = new Color(0.06f, 0.07f, 0.16f, 0.95f);
        static readonly Color MoonColor = new Color(0.80f, 0.84f, 1f);
        static readonly Color MoonWoken = new Color(1f, 0.55f, 0.35f);
        static readonly Color GateClosed = new Color(0.40f, 0.36f, 0.58f);
        static readonly Color GateOpen = new Color(1f, 0.82f, 0.42f);

        readonly Camera _cam;
        readonly Sprite _square;
        readonly Sprite _tile;
        readonly Sprite _circle;
        readonly Sprite _triangle;
        readonly Sprite _glow;
        readonly Sprite _backdrop;
        readonly Material _lineMaterial;
        readonly List<Transform> _pieceRoots = new List<Transform>();
        readonly List<SpriteRenderer> _pieceBodies = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _halos = new List<SpriteRenderer>();
        readonly List<LineRenderer> _beams = new List<LineRenderer>();
        readonly List<LineRenderer> _beamGlows = new List<LineRenderer>();
        Transform _root;
        SpriteRenderer _background;
        Board _board;
        Color _islandTint = new Color(0.36f, 0.42f, 0.94f);

        public float BeamWidth { get; set; } = 0.13f;

        public BoardView(Camera cam)
        {
            _cam = cam;
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.04f, 0.06f, 0.14f);
            _cam.transform.position = new Vector3(0f, 0f, -10f);

            _square = MakeSprite(4, (x, y, n) => 1f);
            _tile = MakeSprite(64, (x, y, n) => RoundedRect(x, y, n, 0.2f));
            _circle = MakeSprite(64, (x, y, n) => Disc(x, y, n));
            _triangle = MakeSprite(64, (x, y, n) => Mathf.Clamp01((((n - y) * 0.5f) - Mathf.Abs(x - n / 2f + 0.5f)) + 0.5f));
            _glow = MakeSprite(64, (x, y, n) =>
            {
                float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                return Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
            });
            _backdrop = MakeSprite(8, (x, y, n) => 1f, (x, y, n) => Color.Lerp(new Color(0.03f, 0.05f, 0.12f), new Color(0.10f, 0.12f, 0.28f), y / (n - 1f)));
            _lineMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        static float Disc(int x, int y, int n)
        {
            float dx = x - n / 2f + 0.5f, dy = y - n / 2f + 0.5f;
            return Mathf.Clamp01(n / 2f - Mathf.Sqrt(dx * dx + dy * dy));
        }

        /// <summary>Alpha of a rounded square with corner radius r (fraction of the side), anti-aliased by one pixel.</summary>
        static float RoundedRect(int x, int y, int n, float r)
        {
            float rad = r * n, half = n / 2f;
            float px = Mathf.Abs(x + 0.5f - half) - (half - rad);
            float py = Mathf.Abs(y + 0.5f - half) - (half - rad);
            float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f)) + Mathf.Min(Mathf.Max(px, py), 0f);
            return Mathf.Clamp01(rad - outside);
        }

        static Sprite MakeSprite(int n, System.Func<int, int, int, float> alpha, System.Func<int, int, int, Color> color = null)
        {
            var tex = new Texture2D(n, n) { filterMode = n <= 4 ? FilterMode.Point : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var c = color?.Invoke(x, y, n) ?? Color.white;
                c.a = alpha(x, y, n);
                pixels[y * n + x] = c;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        public Board Board => _board;

        /// <summary>The island's color, used for the board's frame and backdrop glow.</summary>
        public void SetIslandTint(Color c) => _islandTint = c;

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
            _background = null;
            _pieceRoots.Clear();
            _pieceBodies.Clear();
            _halos.Clear();
            _beams.Clear();
            _beamGlows.Clear();
        }

        Vector3 CellToWorld(float x, float y) =>
            new Vector3(x - (_board.Width - 1) * 0.5f, y - (_board.Height - 1) * 0.5f, 0f);

        /// <summary>Fits the grid inside a screen rectangle in pixels (origin bottom left) left free by the HUD.</summary>
        public void Fit(Rect px)
        {
            if (_board == null || px.width < 1f || px.height < 1f) return;
            float screenH = Mathf.Max(1, Screen.height), screenW = Mathf.Max(1, Screen.width);
            const float pad = 0.8f;
            float byHeight = (_board.Height + pad) * screenH / (2f * px.height);
            float byWidth = (_board.Width + pad) * screenH / (2f * px.width);
            _cam.orthographicSize = Mathf.Max(byHeight, byWidth);
            float worldPerPx = 2f * _cam.orthographicSize / screenH;
            _cam.transform.position = new Vector3((screenW * 0.5f - px.center.x) * worldPerPx, (screenH * 0.5f - px.center.y) * worldPerPx, -10f);

            if (_background != null)
            {
                // The backdrop fills the whole view whatever the camera does.
                _background.transform.position = new Vector3(_cam.transform.position.x, _cam.transform.position.y, 5f);
                _background.transform.localScale = new Vector3(screenW * worldPerPx * 1.02f, screenH * worldPerPx * 1.02f, 1f);
            }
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

        /// <summary>Small dots in a row: a gate's number, or a dimmable source's intensity.</summary>
        void AddDots(Transform parent, string name, int count, float y, Color color, int order)
        {
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * 0.17f;
                MakeQuad(parent, $"{name} {i}", color, new Vector3(x, y, 0f), Vector2.one * 0.12f, order, _circle);
            }
        }

        void BuildStatic()
        {
            _root = new GameObject("Board").transform;
            _background = MakeQuad(_root, "Backdrop", Color.white, Vector3.zero, Vector2.one, -20, _backdrop);

            var glow = MakeQuad(_root, "Glow", new Color(_islandTint.r, _islandTint.g, _islandTint.b, 0.22f), Vector3.zero,
                new Vector2(_board.Width + 6f, _board.Height + 5f), -10, _glow);
            glow.transform.localPosition = Vector3.zero;

            // A soft frame around the grid.
            MakeQuad(_root, "Frame", new Color(0.05f, 0.07f, 0.16f, 0.85f), Vector3.zero, new Vector2(_board.Width + 0.5f, _board.Height + 0.5f), -5, _tile);

            for (int y = 0; y < _board.Height; y++)
            for (int x = 0; x < _board.Width; x++)
                MakeQuad(_root, $"Cell {x},{y}", (x + y) % 2 == 0 ? TileA : TileB, CellToWorld(x, y), Vector2.one * 0.92f, 0, _tile);

            var pieces = _board.Level.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var pieceRoot = new GameObject($"{i} {p.Type}").transform;
                pieceRoot.SetParent(_root, false);
                pieceRoot.localPosition = CellToWorld(p.X, p.Y);
                _pieceRoots.Add(pieceRoot);
                SpriteRenderer halo = null;

                SpriteRenderer body;
                switch (p.Type)
                {
                    case PieceType.Wall:
                        body = MakeQuad(pieceRoot, "Body", WallColor, Vector3.zero, Vector2.one * 0.9f, 4, _tile);
                        MakeQuad(pieceRoot, "Top", WallTop, new Vector3(0f, 0.06f, 0f), new Vector2(0.78f, 0.7f), 5, _tile);
                        break;
                    case PieceType.Fog:
                        MakeQuad(pieceRoot, "Puff", FogColor, new Vector3(-0.18f, -0.06f, 0f), Vector2.one * 0.6f, 5, _circle);
                        MakeQuad(pieceRoot, "Puff2", FogColor, new Vector3(0.18f, -0.04f, 0f), Vector2.one * 0.55f, 5, _circle);
                        body = MakeQuad(pieceRoot, "Body", FogColor, new Vector3(0f, 0.14f, 0f), Vector2.one * 0.62f, 5, _circle);
                        break;
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                        halo = MakeQuad(pieceRoot, "Halo", Color.clear, Vector3.zero, Vector2.one * 2.2f, 2, _glow);
                        MakeQuad(pieceRoot, "Rim", p.Type == PieceType.TimedLamp ? ClockColor : new Color(0.06f, 0.07f, 0.14f),
                            Vector3.zero, Vector2.one * 0.76f, 4, _circle);
                        body = MakeQuad(pieceRoot, "Body", Color.gray, Vector3.zero, Vector2.one * 0.6f, 5, _circle);
                        if (p.Color != LightColor.White) AddSymbol(pieceRoot, p.Color, 6);
                        if (p.MinIntensity == Intensity.Bright)
                        {
                            // A sleeping plant: a ring of rays says "needs bright light".
                            for (int k = 0; k < 8; k++)
                            {
                                var ray = MakeQuad(pieceRoot, $"Ray {k}", SourceColor, Vector3.zero, new Vector2(0.06f, 0.14f), 3, _tile);
                                float a = k * 45f;
                                ray.transform.localRotation = Quaternion.Euler(0f, 0f, a);
                                ray.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.46f, 0f);
                            }
                        }
                        break;
                    case PieceType.Gate:
                        halo = MakeQuad(pieceRoot, "Halo", Color.clear, Vector3.zero, Vector2.one * 2f, 2, _glow);
                        MakeQuad(pieceRoot, "Frame", new Color(0.06f, 0.07f, 0.14f), Vector3.zero, Vector2.one * 0.84f, 4, _tile);
                        body = MakeQuad(pieceRoot, "Body", GateClosed, Vector3.zero, Vector2.one * 0.68f, 5, _tile);
                        if (p.Color != LightColor.White) AddSymbol(pieceRoot, p.Color, 6);
                        AddDots(pieceRoot, "Order", p.Order, -0.22f, new Color(1f, 1f, 1f, 0.9f), 7);
                        break;
                    case PieceType.Sisli:
                        halo = MakeQuad(pieceRoot, "Halo", Color.clear, Vector3.zero, Vector2.one * 2f, 2, _glow);
                        MakeQuad(pieceRoot, "Puff", SisliColor, new Vector3(-0.22f, -0.08f, 0f), Vector2.one * 0.55f, 4, _circle);
                        MakeQuad(pieceRoot, "Puff2", SisliColor, new Vector3(0.22f, -0.08f, 0f), Vector2.one * 0.55f, 4, _circle);
                        body = MakeQuad(pieceRoot, "Body", SisliColor, new Vector3(0f, 0.08f, 0f), Vector2.one * 0.72f, 4, _circle);
                        MakeQuad(pieceRoot, "EyeL", Color.white, new Vector3(-0.13f, 0.08f, 0f), new Vector2(0.14f, 0.18f), 5, _circle);
                        MakeQuad(pieceRoot, "EyeR", Color.white, new Vector3(0.13f, 0.08f, 0f), new Vector2(0.14f, 0.18f), 5, _circle);
                        MakeQuad(pieceRoot, "PupilL", new Color(0.1f, 0.12f, 0.2f), new Vector3(-0.12f, 0.06f, 0f), Vector2.one * 0.08f, 6, _circle);
                        MakeQuad(pieceRoot, "PupilR", new Color(0.1f, 0.12f, 0.2f), new Vector3(0.14f, 0.06f, 0f), Vector2.one * 0.08f, 6, _circle);
                        break;
                    case PieceType.Shade:
                        MakeQuad(pieceRoot, "Dark", ShadeColor, Vector3.zero, Vector2.one * 0.92f, 1, _tile);
                        body = MakeQuad(pieceRoot, "Body", MoonColor, new Vector3(-0.04f, 0.02f, 0f), Vector2.one * 0.42f, 2, _circle);
                        MakeQuad(pieceRoot, "Bite", ShadeColor, new Vector3(0.08f, 0.1f, 0f), Vector2.one * 0.38f, 3, _circle);
                        break;
                    case PieceType.Mirror:
                        MakeQuad(pieceRoot, "Pivot", new Color(0.1f, 0.12f, 0.2f, 0.6f), Vector3.zero, Vector2.one * 0.22f, 3, _circle);
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, new Vector2(1.18f, 0.14f), 4, _tile);
                        break;
                    case PieceType.Portal:
                        MakeQuad(pieceRoot, "Rim", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.8f, 4, _circle);
                        body = MakeQuad(pieceRoot, "Body", PortalColor, Vector3.zero, Vector2.one * 0.66f, 5, _circle);
                        MakeQuad(pieceRoot, "Core", PairTint(p.Pair), Vector3.zero, Vector2.one * 0.3f, 6, _circle);
                        break;
                    case PieceType.Ice:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : IceColor, Vector3.zero, Vector2.one * 0.86f, 4, _tile);
                        if (p.State != 2)
                            MakeQuad(pieceRoot, "Frozen", MirrorMovable, Vector3.zero, new Vector2(1.05f, 0.1f), 5, _tile).transform.localRotation =
                                Quaternion.Euler(0f, 0f, p.State == 0 ? 45f : -45f);
                        break;
                    case PieceType.Slot:
                        body = MakeQuad(pieceRoot, "Body", SlotColor, Vector3.zero, Vector2.one * 0.86f, 1, _tile);
                        MakeQuad(pieceRoot, "Inner", TileA, Vector3.zero, Vector2.one * 0.66f, 2, _tile);
                        break;
                    case PieceType.Glass:
                        MakeQuad(pieceRoot, "Frame", p.Fixed ? MirrorFixed : Color.white, Vector3.zero, Vector2.one * 0.84f, 4, _tile);
                        body = MakeQuad(pieceRoot, "Body", GlassTint(p.Color), Vector3.zero, Vector2.one * 0.72f, 5, _tile);
                        AddSymbol(pieceRoot, p.Color, 6);
                        break;
                    case PieceType.Prism:
                        body = MakeQuad(pieceRoot, "Body", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, 0.08f, 0f), new Vector2(0.92f, 0.2f), 4, _tile);
                        MakeQuad(pieceRoot, "Stem", p.Fixed ? MirrorFixed : PrismColor, new Vector3(0f, -0.2f, 0f), new Vector2(0.2f, 0.44f), 4, _tile);
                        break;
                    case PieceType.Rotor:
                        MakeQuad(pieceRoot, "Hub", p.Fixed ? MirrorFixed : MirrorMovable, Vector3.zero, Vector2.one * 0.28f, 5, _circle);
                        body = MakeQuad(pieceRoot, "Body", RotorRunning, Vector3.zero, new Vector2(1.18f, 0.16f), 4, _tile);
                        break;
                    default:
                        halo = MakeQuad(pieceRoot, "Halo", new Color(1f, 0.8f, 0.35f, 0.45f), Vector3.zero, Vector2.one * 1.9f, 2, _glow);
                        body = MakeQuad(pieceRoot, "Body", SourceColor, Vector3.zero, Vector2.one * 0.66f, 4, _circle);
                        MakeQuad(pieceRoot, "Nozzle", SourceColor, new Vector3(0f, 0.38f, 0f), new Vector2(0.26f, 0.26f), 4, _triangle);
                        MakeQuad(pieceRoot, "EyeL", Palette.Ink, new Vector3(-0.1f, 0.02f, 0f), new Vector2(0.09f, 0.13f), 5, _circle);
                        MakeQuad(pieceRoot, "EyeR", Palette.Ink, new Vector3(0.1f, 0.02f, 0f), new Vector2(0.09f, 0.13f), 5, _circle);
                        if (!p.Fixed) MakeQuad(pieceRoot, "Ring", MirrorMovable, Vector3.zero, Vector2.one * 0.84f, 3, _circle).color = new Color(0.72f, 0.93f, 1f, 0.55f);
                        if (p.Dimmable) AddDots(pieceRoot, "Level", 3, -0.24f, Palette.Ink, 6);
                        break;
                }
                _pieceBodies.Add(body);
                _halos.Add(halo);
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

        /// <summary>How strong a beam looks: width and opacity both fall as it is dimmed.</summary>
        static float Strength(Intensity i) => i == Intensity.Bright ? 1f : i == Intensity.Soft ? 0.66f : 0.4f;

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
                    {
                        int st = _board.GetState(i);
                        _pieceRoots[i].localRotation = Quaternion.Euler(0f, 0f, -90f * (int)SourceState.Facing(st));
                        float k = Strength(SourceState.Intensity(st));
                        _pieceBodies[i].color = Mark(i, Color.Lerp(new Color(0.55f, 0.5f, 0.42f), SourceColor, k));
                        if (_halos[i] != null) _halos[i].color = new Color(1f, 0.8f, 0.35f, 0.5f * k);
                        if (p.Dimmable)
                        {
                            int on = (int)SourceState.Intensity(st) + 1;
                            for (int d = 0; d < 3; d++)
                            {
                                var dot = _pieceRoots[i].Find($"Level {d}");
                                if (dot != null) dot.GetComponent<SpriteRenderer>().color = d < on ? Palette.Ink : new Color(0f, 0f, 0f, 0.18f);
                            }
                        }
                        break;
                    }
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                    {
                        bool awake = p.IsAwake(_board.GetState(i));
                        bool lit = beam.IsSatisfied(i);
                        if (p.Type == PieceType.TimedLamp)
                            _pieceRoots[i].Find("Rim").GetComponent<SpriteRenderer>().color = awake ? ClockColor : Color.Lerp(ClockColor, Color.black, 0.75f);
                        var want = ToColor(p.Color);
                        _pieceBodies[i].color = lit ? want : Color.Lerp(want, Color.black, 0.7f);
                        _halos[i].color = lit ? new Color(want.r, want.g, want.b, 0.55f) : Color.clear;
                        break;
                    }
                    case PieceType.Gate:
                    {
                        bool open = _board.GetState(i) == 1;
                        _pieceBodies[i].color = open ? GateOpen : GateClosed;
                        _halos[i].color = open ? new Color(1f, 0.8f, 0.4f, 0.5f) : Color.clear;
                        break;
                    }
                    case PieceType.Sisli:
                    {
                        // Calm and glowing in gentle light, grey and drawn back in the dark or in bright light.
                        bool calm = beam.IsSatisfied(i);
                        var got = beam.IntensityAt(i);
                        _pieceBodies[i].color = calm ? SisliCalm : SisliColor;
                        _pieceRoots[i].localScale = got == Intensity.Bright ? Vector3.one * 0.82f : Vector3.one;
                        _halos[i].color = calm ? new Color(0.6f, 0.75f, 1f, 0.45f) : Color.clear;
                        break;
                    }
                    case PieceType.Shade:
                        _pieceBodies[i].color = beam.IsSatisfied(i) ? MoonColor : MoonWoken;
                        break;
                }
            }

            for (int s = 0; s < beam.Segments.Count; s++)
            {
                if (s >= _beams.Count)
                {
                    _beamGlows.Add(MakeLine($"Glow {s}", 3));
                    _beams.Add(MakeLine($"Beam {s}", 4));
                }
                var seg = beam.Segments[s];
                var end = new Vector2(seg.EndX, seg.EndY);
                if (seg.End == BeamEnd.Blocked || seg.End == BeamEnd.Exited)
                    end -= new Vector2(seg.Dir.Dx(), seg.Dir.Dy()) * 0.5f;

                float k = Strength(seg.Intensity);
                var color = ToColor(seg.Color);
                var from = CellToWorld(seg.StartX, seg.StartY);
                var to = CellToWorld(end.x, end.y);

                var core = _beams[s];
                core.enabled = true;
                core.widthMultiplier = BeamWidth * (0.55f + 0.45f * k);
                core.startColor = core.endColor = new Color(Mathf.Lerp(color.r, 1f, 0.45f), Mathf.Lerp(color.g, 1f, 0.45f), Mathf.Lerp(color.b, 1f, 0.45f), 0.55f + 0.45f * k);
                core.SetPosition(0, from);
                core.SetPosition(1, to);

                var glow = _beamGlows[s];
                glow.enabled = true;
                glow.widthMultiplier = BeamWidth * 3.4f * k;
                glow.startColor = glow.endColor = new Color(color.r, color.g, color.b, 0.28f * k);
                glow.SetPosition(0, from);
                glow.SetPosition(1, to);
            }
            for (int s = beam.Segments.Count; s < _beams.Count; s++)
            {
                _beams[s].enabled = false;
                _beamGlows[s].enabled = false;
            }
        }

        LineRenderer MakeLine(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.material = _lineMaterial;
            line.widthMultiplier = BeamWidth;
            line.numCapVertices = 6;
            line.sortingOrder = order;
            return line;
        }

        /// <summary>Colors the board shares with the UI (same values as Lumo.UI.Palette).</summary>
        static class Palette
        {
            public static readonly Color Ink = new Color(0.043f, 0.063f, 0.149f);
        }
    }
}
