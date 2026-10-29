using System.Collections.Generic;
using Lumo.Core;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Draws a Board as low-poly pieces standing on an island's plateau: Lumo as the light source, mossy mirrors,
    /// lantern posts as lamps, stone arches as gates, Sisli as a soft grey cloud. Presentation only; the state comes from
    /// Lumo.Core. Every color also has a shape token (docs/08), gates show their number as studs.
    /// </summary>
    public sealed class PuzzleView
    {
        sealed class PieceGo
        {
            public Transform Root;
            public Transform Turn;
            public Renderer Main;
            public Material Own;
            public Renderer Extra;
            public Material ExtraOwn;
            public MirrorController Touch;
        }

        readonly WorldKit _kit;
        readonly List<PieceGo> _pieces = new List<PieceGo>();
        readonly List<LineRenderer> _cores = new List<LineRenderer>();
        readonly List<LineRenderer> _glows = new List<LineRenderer>();
        readonly List<WorldRay> _rays = new List<WorldRay>();
        // Private materials of this board (colors that change per piece); destroyed with it so levels do not leak them.
        readonly List<Material> _owned = new List<Material>();
        Color _markColor;
        Transform _root;
        Board _board;
        Renderer _mark;
        Material _markMat;
        static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        public PuzzleView(WorldKit kit) => _kit = kit;

        public Transform Root => _root;
        public Board Board => _board;

        static Mesh M(string key, System.Func<Mesh> make)
        {
            if (!Meshes.TryGetValue(key, out var m) || m == null) Meshes[key] = m = make();
            return m;
        }

        public static Color ToColor(LightColor c)
        {
            switch (c)
            {
                case LightColor.Red: return new Color(1f, 0.35f, 0.32f);
                case LightColor.Yellow: return new Color(1f, 0.84f, 0.25f);
                case LightColor.Blue: return new Color(0.32f, 0.62f, 1f);
                case LightColor.Orange: return new Color(1f, 0.58f, 0.22f);
                case LightColor.Green: return new Color(0.35f, 0.85f, 0.4f);
                case LightColor.Purple: return new Color(0.66f, 0.45f, 0.95f);
                case LightColor.White: return new Color(1f, 0.95f, 0.78f);
                default: return Color.clear;
            }
        }

        static float Strength(Intensity i) => i == Intensity.Bright ? 1f : i == Intensity.Soft ? 0.6f : 0.32f;

        public void Show(Board board, Transform anchor)
        {
            Clear();
            _board = board;
            _root = new GameObject("Board").transform;
            _root.SetParent(anchor, false);

            var design = IslandDesign.Of(board.Level.Island);
            Part(_root, "Tiles", M($"tiles{board.Width}x{board.Height}:{design.TileA}:{design.TileB}",
                () => Props.Tiles(board.Width, board.Height, design.TileA, design.TileB)), _kit.atlas, Vector3.zero);

            _markMat = Own(_kit.beam, Color.clear);
            _mark = Part(_root, "Mark", M("mark", Props.MarkRing), _markMat, Vector3.zero);
            _mark.gameObject.SetActive(false);

            var pieces = board.Level.Pieces;
            for (int i = 0; i < pieces.Count; i++) _pieces.Add(Build(i, pieces[i]));
        }

        public void Clear()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            foreach (var m in _owned) Object.Destroy(m);
            _owned.Clear();
            _root = null;
            _board = null;
            _pieces.Clear();
            _cores.Clear();
            _glows.Clear();
        }

        Material Own(Material template, Color color)
        {
            var m = _kit.Own(template, color);
            _owned.Add(m);
            return m;
        }

        Vector3 Cell(float x, float y) => LightRaySolver.CellToLocal(_board.Width, _board.Height, x, y, 0.12f);

        Renderer Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 local, float yaw = 0f, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        /// <summary>A small dark token above a piece for its color: ● ▲ ■ ◆ ✚ ★ (docs/08).</summary>
        void Symbol(Transform parent, LightColor c, float height)
        {
            if (c == LightColor.White || c == LightColor.None) return;
            var mesh = M("sym" + c, () =>
            {
                var k = new MeshKit();
                var at = new Vector3(0f, 0f, 0f);
                switch (c)
                {
                    case LightColor.Red: k.Blob(at, Vector3.one * 0.09f, Pal.Ink, null, 0f, 1); break;
                    case LightColor.Yellow: k.Cone(at + Vector3.down * 0.08f, 0.1f, 0.18f, 3, Pal.Ink); break;
                    case LightColor.Blue: k.Box(at, Vector3.one * 0.15f, Pal.Ink); break;
                    case LightColor.Orange: k.Box(at, Vector3.one * 0.13f, Pal.Ink, -1, Quaternion.Euler(45f, 0f, 45f)); break;
                    case LightColor.Green:
                        k.Box(at, new Vector3(0.2f, 0.06f, 0.06f), Pal.Ink);
                        k.Box(at, new Vector3(0.06f, 0.2f, 0.06f), Pal.Ink);
                        break;
                    default:
                        k.Box(at, new Vector3(0.14f, 0.14f, 0.04f), Pal.Ink);
                        k.Box(at, new Vector3(0.14f, 0.14f, 0.04f), Pal.Ink, -1, Quaternion.Euler(0f, 0f, 45f));
                        break;
                }
                return k.Build("Symbol" + c);
            });
            Part(parent, "Symbol", mesh, _kit.atlas, new Vector3(0f, height, 0f));
        }

        PieceGo Build(int index, PieceData p)
        {
            var go = new PieceGo();
            var root = new GameObject($"{index} {p.Type}").transform;
            root.SetParent(_root, false);
            root.localPosition = Cell(p.X, p.Y);
            go.Root = root;
            var turn = new GameObject("Turn").transform;
            turn.SetParent(root, false);
            go.Turn = turn;

            // Everything the player can touch gets a collider for taps and drags (MirrorController on top).
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(0.92f, 0.9f, 0.92f);

            var rng = index * 31 + p.X * 7 + p.Y;
            switch (p.Type)
            {
                case PieceType.Source:
                    go.Own = Own(_kit.glow, Pal.Of(Pal.LumoYellow));
                    go.Main = Part(turn, "Body", M("lumoBody", Props.LumoBody), go.Own, Vector3.zero);
                    Part(turn, "Face", M("lumoFace", Props.LumoFace), _kit.atlas, Vector3.zero);
                    if (!p.Fixed) Part(root, "Turnable", M("mark", Props.MarkRing), _kit.Colored(_kit.beam, new Color(0.6f, 0.9f, 1f, 0.5f)), Vector3.zero);
                    break;
                case PieceType.Lamp:
                case PieceType.TimedLamp:
                    Part(root, "Post", M("lampPost", Props.LampPost), _kit.atlas, Vector3.zero);
                    go.Own = Own(_kit.glow, ToColor(p.Color) * 0.3f);
                    go.Main = Part(root, "Orb", M("orb", Props.Orb), go.Own, new Vector3(0f, 0.68f, 0f));
                    if (p.Type == PieceType.TimedLamp)
                    {
                        go.ExtraOwn = Own(_kit.glow, Pal.Of(Pal.Purple));
                        go.Extra = Part(root, "Clock", M("clockRing", () =>
                        {
                            var k = new MeshKit();
                            k.Hoop(Vector3.zero, 0.3f, 0.3f, 0.05f, 0.05f, 14, Pal.White, Quaternion.Euler(90f, 0f, 0f));
                            return k.Build("ClockRing");
                        }), go.ExtraOwn, new Vector3(0f, 0.68f, 0f));
                    }
                    if (p.MinIntensity == Intensity.Bright)
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * 60f;
                            Part(root, "Petal", M("petal", () => Props.Flower(0, Pal.FlowerYellow)), _kit.atlas,
                                Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.32f), a, 0.7f);
                        }
                    Symbol(root, p.Color, 1.05f);
                    break;
                case PieceType.Wall:
                    Part(root, "Rock", M("wall" + (rng % 3), () => Props.WallRock(rng % 3)), _kit.atlas, Vector3.zero, rng * 37 % 360);
                    break;
                case PieceType.Fog:
                    Part(root, "Puff", M("fog" + (rng % 2), () => Props.FogPuff(rng % 2)), _kit.Colored(_kit.tintTransparent, new Color(0.92f, 0.93f, 0.97f, 0.6f)), Vector3.zero);
                    break;
                case PieceType.Mirror:
                    Part(turn, "Frame", M(p.Fixed ? "mirrorFixed" : "mirror", () => Props.MirrorFrame(!p.Fixed)), _kit.atlas, Vector3.zero);
                    go.Own = Own(_kit.tint, Pal.Of(Pal.Mirror));
                    go.Main = Part(turn, "Glass", M("mirrorGlass", Props.MirrorGlass), go.Own, Vector3.zero);
                    break;
                case PieceType.Rotor:
                    Part(root, "Base", M("rotor", Props.Rotor), _kit.atlas, Vector3.zero);
                    Part(turn, "Frame", M("mirror", () => Props.MirrorFrame(true)), _kit.atlas, new Vector3(0f, 0.15f, 0f), 0f, 0.85f);
                    go.Own = Own(_kit.tint, Pal.Of(Pal.Orange));
                    go.Main = Part(turn, "Glass", M("mirrorGlass", Props.MirrorGlass), go.Own, new Vector3(0f, 0.15f, 0f), 0f, 0.85f);
                    break;
                case PieceType.Prism:
                    go.Main = Part(turn, "Prism", M("prism", Props.PrismPiece), _kit.atlas, Vector3.zero);
                    break;
                case PieceType.Glass:
                    Part(root, "Stand", M("glassStand", Props.GlassStand), _kit.atlas, Vector3.zero);
                    var c = ToColor(p.Color);
                    go.Own = Own(_kit.tintTransparent, new Color(c.r, c.g, c.b, 0.7f));
                    go.Main = Part(root, "Pane", M("glassPane", Props.GlassPane), go.Own, Vector3.zero);
                    Symbol(root, p.Color, 0.5f);
                    break;
                case PieceType.Slot:
                    Part(root, "Pedestal", M("pedestal", Props.Pedestal), _kit.atlas, Vector3.down * 0.02f);
                    Object.Destroy(box);
                    break;
                case PieceType.Ice:
                    go.Own = Own(_kit.tintTransparent, new Color(0.75f, 0.9f, 1f, 0.75f));
                    go.Main = Part(root, "Ice", M("iceBlock", Props.IceBlock), go.Own, Vector3.zero);
                    if (p.State != 2) Part(root, "Frozen", M("mirrorGlass", Props.MirrorGlass), _kit.Colored(_kit.tint, Pal.Of(Pal.Mirror)),
                        Vector3.down * 0.15f, p.State == 0 ? -45f : 45f, 0.9f);
                    break;
                case PieceType.Portal:
                    Part(root, "Ring", M("portal", Props.PortalRing), _kit.atlas, Vector3.zero);
                    go.Own = Own(_kit.glow, PairTint(p.Pair));
                    go.Main = Part(root, "Core", M("orb", Props.Orb), go.Own, new Vector3(0f, 0.55f, 0f), 0f, 1.3f);
                    break;
                case PieceType.Gate:
                    Part(root, "Arch", M("gateArch", Props.GateArch), _kit.atlas, Vector3.zero);
                    go.Own = Own(_kit.glow, Pal.Of(Pal.Lavender) * 0.5f);
                    go.Main = Part(root, "Door", M("gateDoor", Props.GateDoor), go.Own, Vector3.zero);
                    for (int s = 0; s < p.Order; s++)
                        Part(root, "Stud", M("stud", () =>
                        {
                            var k = new MeshKit();
                            k.Blob(Vector3.zero, Vector3.one * 0.07f, Pal.Gold);
                            return k.Build("Stud");
                        }), _kit.atlas, new Vector3((s - (p.Order - 1) * 0.5f) * 0.2f, 0.95f, -0.18f));
                    Symbol(root, p.Color, 1.25f);
                    break;
                case PieceType.Sisli:
                    go.Own = Own(_kit.tint, Pal.Of(Pal.Stone));
                    go.Main = Part(turn, "Body", M("sisli", Props.SisliBody), go.Own, Vector3.zero);
                    Part(turn, "Face", M("sisliFace", Props.SisliFace), _kit.atlas, Vector3.zero);
                    break;
                case PieceType.Shade:
                    Part(root, "Patch", M("shade", Props.ShadePatch), _kit.Colored(_kit.tint, Pal.Of(Pal.Navy)), Vector3.zero);
                    go.Own = Own(_kit.glow, new Color(0.8f, 0.85f, 1f));
                    go.Main = Part(root, "Moon", M("moon", Props.Moon), go.Own, Vector3.zero);
                    break;
            }
            if (p.CanTouch || p.CanDim)
            {
                go.Touch = root.gameObject.AddComponent<MirrorController>();
                go.Touch.Init(index);
            }
            return go;
        }

        static Color PairTint(string pair)
        {
            int h = 0;
            foreach (char ch in pair ?? "") h = h * 31 + ch;
            return Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.5f, 1f);
        }

        /// <summary>Which piece a collider belongs to, or -1.</summary>
        public int PieceOf(Collider c)
        {
            if (c == null) return -1;
            for (int i = 0; i < _pieces.Count; i++)
                if (_pieces[i].Root == c.transform) return i;
            return -1;
        }

        /// <summary>The short bounce of a piece that just turned.</summary>
        public void Nudge(int piece)
        {
            if (piece >= 0 && piece < _pieces.Count) _pieces[piece].Touch?.Nudge();
        }

        /// <summary>
        /// Redraws the board from its state: pieces, colors, beams and the mark. Traces the beam once, so it runs
        /// after a move, undo, reset or hint only, never per frame; <see cref="Pulse"/> animates the mark in between.
        /// </summary>
        /// <param name="hintPiece">Piece to mark for a hint, or -1.</param>
        /// <param name="selected">Glass, portal or ice picked up, or -1.</param>
        /// <param name="pulse">0..1; a constant when effects are reduced.</param>
        public void Refresh(int hintPiece, int selected, float pulse)
        {
            if (_board == null) return;
            var beam = _board.Simulate();
            var pieces = _board.Level.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var go = _pieces[i];
                if (p.IsMobile)
                {
                    var (mx, my) = _board.PositionOf(i);
                    go.Root.localPosition = Cell(mx, my);
                }
                int st = _board.GetState(i);
                switch (p.Type)
                {
                    case PieceType.Mirror:
                        go.Turn.localRotation = Quaternion.Euler(0f, st == 0 ? -45f : 45f, 0f);
                        break;
                    case PieceType.Rotor:
                        go.Turn.localRotation = Quaternion.Euler(0f, RotorState.Orientation(st) == 0 ? -45f : 45f, 0f);
                        WorldKit.SetColor(go.Own, RotorState.IsRunning(st) ? Pal.Of(Pal.Orange) : Pal.Of(Pal.Wood));
                        break;
                    case PieceType.Prism:
                        go.Turn.localRotation = Quaternion.Euler(0f, LightRaySolver.YawFor((Dir)st), 0f);
                        break;
                    case PieceType.Source:
                    {
                        go.Turn.localRotation = Quaternion.Euler(0f, LightRaySolver.YawFor(SourceState.Facing(st)), 0f);
                        float k = Strength(SourceState.Intensity(st));
                        WorldKit.SetColor(go.Own, Color.Lerp(new Color(0.55f, 0.5f, 0.42f), Pal.Of(Pal.LumoYellow), 0.35f + 0.65f * k));
                        break;
                    }
                    case PieceType.Lamp:
                    case PieceType.TimedLamp:
                    {
                        bool lit = beam.IsSatisfied(i);
                        var want = ToColor(p.Color);
                        WorldKit.SetColor(go.Own, lit ? want : want * 0.25f + new Color(0.08f, 0.08f, 0.1f));
                        if (go.ExtraOwn != null) WorldKit.SetColor(go.ExtraOwn, p.IsAwake(st) ? Pal.Of(Pal.Purple) : Pal.Of(Pal.Navy));
                        break;
                    }
                    case PieceType.Gate:
                        WorldKit.SetColor(go.Own, st == 1 ? Pal.Of(Pal.Gold) : Pal.Of(Pal.Lavender) * 0.45f);
                        break;
                    case PieceType.Sisli:
                    {
                        bool calm = beam.IsSatisfied(i);
                        WorldKit.SetColor(go.Own, calm ? new Color(0.72f, 0.82f, 1f) : Pal.Of(Pal.Stone));
                        go.Root.localScale = beam.IntensityAt(i) == Intensity.Bright ? Vector3.one * 0.8f : Vector3.one;
                        break;
                    }
                    case PieceType.Shade:
                        WorldKit.SetColor(go.Own, beam.IsSatisfied(i) ? new Color(0.8f, 0.85f, 1f) : new Color(1f, 0.55f, 0.35f));
                        break;
                }
            }

            int marked = selected >= 0 ? selected : hintPiece;
            _mark.gameObject.SetActive(marked >= 0);
            if (marked >= 0)
            {
                _mark.transform.localPosition = _pieces[marked].Root.localPosition;
                _markColor = selected >= 0 ? new Color(1f, 1f, 1f) : new Color(1f, 0.6f, 0.95f);
                Pulse(pulse);
            }

            LightRaySolver.Rays(_board, beam, _root, _rays);
            var rays = _rays;
            for (int s = 0; s < rays.Count; s++)
            {
                if (s >= _cores.Count)
                {
                    _glows.Add(Line("Glow " + s));
                    _cores.Add(Line("Beam " + s));
                }
                var r = rays[s];
                float k = Strength(r.Intensity);
                var col = ToColor(r.Color);
                Set(_cores[s], r, 0.07f + 0.06f * k, new Color(Mathf.Lerp(col.r, 1f, 0.5f), Mathf.Lerp(col.g, 1f, 0.5f), Mathf.Lerp(col.b, 1f, 0.5f), 0.5f + 0.5f * k));
                Set(_glows[s], r, 0.38f * k + 0.08f, new Color(col.r, col.g, col.b, 0.32f * k + 0.06f));
            }
            for (int s = rays.Count; s < _cores.Count; s++)
            {
                _cores[s].enabled = false;
                _glows[s].enabled = false;
            }
        }

        /// <summary>Brightness of the hint / selection mark (0..1), without touching the rest of the board.</summary>
        public void Pulse(float pulse)
        {
            if (_markMat != null) WorldKit.SetColor(_markMat, _markColor * (0.35f + 0.65f * pulse));
        }

        static void Set(LineRenderer line, WorldRay r, float width, Color c)
        {
            line.enabled = true;
            line.widthMultiplier = width;
            line.startColor = line.endColor = c;
            line.SetPosition(0, r.From);
            line.SetPosition(1, r.To);
        }

        LineRenderer Line(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.sharedMaterial = _kit.beam;
            line.numCapVertices = 6;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <summary>The board's footprint in world space, for camera framing.</summary>
        public Bounds WorldBounds()
        {
            if (_board == null) return new Bounds();
            var c = _root.position + Vector3.up * 0.5f;
            return new Bounds(c, new Vector3(_board.Width + 0.6f, 1.2f, _board.Height + 0.6f));
        }
    }
}
