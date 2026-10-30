using System;
using System.Collections.Generic;
using Lumo.Core;
using Lumo.Game.Fx;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumo.Game.World
{
    /// <summary>
    /// Draws a Board as low-poly pieces standing on an island's plateau: Lumo as the light source, mossy mirrors,
    /// lantern posts as lamps, stone arches as gates, Sisli as a soft grey cloud. Presentation only; the state comes from
    /// Lumo.Core. Every color also has a shape token (docs/08), gates show their number as studs.
    /// Feel (docs/09 "Oyun hissi"): pieces ease into their new place, new beam segments grow from the source outwards,
    /// a target pops and sparkles when the light reaches it, and a solved board glows and throws confetti. With effects
    /// reduced everything jumps straight to its end state; the Lit and Celebrated events still fire for sound.
    /// </summary>
    public sealed class PuzzleView
    {
        const float MoveTime = 0.22f;
        const float GrowTime = 0.12f;
        const float GrowStagger = 0.035f;
        const float MaxStagger = 0.3f;
        const float CelebrateTime = 1.4f;

        /// <summary>The light reached a target and satisfied it: piece index and its color (for the note).</summary>
        public event Action<int, LightColor> Lit;

        /// <summary>The last beam of a solved board arrived and the celebration started.</summary>
        public event Action Celebrated;

        /// <summary>The beam just reached the level's spark (docs/04 "Kıvılcım").</summary>
        public event Action SparkLit;

        public bool ReducedMotion { get; set; }

        /// <summary>The costume Lumo wears on the board (Wardrobe id); set before Show.</summary>
        public string Costume { get; set; }

        readonly TweenSet _tweens = new TweenSet();
        readonly List<WorldRay> _shown = new List<WorldRay>();
        readonly List<float> _grow = new List<float>();
        readonly List<(int piece, float at)> _litQueue = new List<(int, float)>();
        bool[] _lit = new bool[0];
        int _shownCount;
        float _clock;
        float _arrive;
        float _celebrateAt = -1f;
        float _celebrate;
        ParticleSystem _burst;
        Transform _spark;
        Material _sparkMat;
        bool _sparkLit;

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

        /// <param name="fxParent">Keeps the sparkle particle system, which outlives each board.</param>
        public PuzzleView(WorldKit kit, Transform fxParent)
        {
            _kit = kit;
            _burst = Sparkles(kit, fxParent);
        }

        /// <summary>One small additive particle system for every burst: lamps lighting and the solved board.</summary>
        static ParticleSystem Sparkles(WorldKit kit, Transform parent)
        {
            var go = new GameObject("Board Sparkles");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(kit.beam) { name = "Sparkle" };
            mat.SetTexture("_BaseMap", SoftDot());
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Texture2D SoftDot()
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Sparkle Dot", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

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
            _lit = new bool[pieces.Count];

            // The optional spark: a small gem floating at beam height over its cell, pale until light passes it.
            _sparkLit = false;
            if (board.Level.HasSpark)
            {
                _sparkMat = Own(_kit.glow, new Color(0.75f, 0.72f, 0.6f));
                _spark = Part(_root, "Spark", M("spark", () =>
                {
                    var k = new MeshKit();
                    k.Blob(Vector3.zero, new Vector3(0.12f, 0.2f, 0.12f), Pal.White);
                    return k.Build("Spark");
                }), _sparkMat, LightRaySolver.CellToLocal(board.Width, board.Height, board.Level.SparkX, board.Level.SparkY,
                    LightRaySolver.BeamHeight)).transform;
            }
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
            _shown.Clear();
            _shownCount = 0;
            _grow.Clear();
            _litQueue.Clear();
            _tweens.Clear();
            _celebrateAt = -1f;
            _celebrate = 0f;
            _ghost = null; // destroyed with the board root
            _spark = null;
            if (_burst != null) _burst.Clear();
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
                    var accessory = Wearables.Costume(Costume);
                    if (accessory != null) Part(turn, "Costume", accessory, _kit.atlas, Vector3.zero);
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
        /// after a move, undo, reset or hint only, never per frame; <see cref="Tick"/> animates in between.
        /// </summary>
        /// <param name="hintPiece">Piece to mark for a hint, or -1.</param>
        /// <param name="selected">Glass, portal or ice picked up, or -1.</param>
        /// <param name="pulse">0..1; a constant when effects are reduced.</param>
        /// <param name="animate">False when a board first appears: everything is placed at once, nothing pops.</param>
        public void Refresh(int hintPiece, int selected, float pulse, bool animate = true)
        {
            if (_board == null) return;
            ClearGhost();
            bool first = !animate;
            bool motion = animate && !ReducedMotion;
            var beam = _board.Simulate();
            var pieces = _board.Level.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var go = _pieces[i];
                if (p.IsMobile)
                {
                    var (mx, my) = _board.PositionOf(i);
                    Place(go.Root, Cell(mx, my), motion);
                }
                int st = _board.GetState(i);
                var yaw = TurnYaw(p, st);
                if (yaw.HasValue) Face(go.Turn, yaw.Value, motion);
                switch (p.Type)
                {
                    case PieceType.Rotor:
                        WorldKit.SetColor(go.Own, RotorState.IsRunning(st) ? Pal.Of(Pal.Orange) : Pal.Of(Pal.Wood));
                        break;
                    case PieceType.Source:
                    {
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
                // Where the piece is going, not where its tween is right now.
                if (pieces[marked].IsMobile)
                {
                    var (mx, my) = _board.PositionOf(marked);
                    _mark.transform.localPosition = Cell(mx, my);
                }
                else _mark.transform.localPosition = _pieces[marked].Root.localPosition;
                _markColor = selected >= 0 ? new Color(1f, 1f, 1f) : new Color(1f, 0.6f, 0.95f);
                Pulse(pulse);
            }

            // Beams: unchanged segments stay, new ones grow in path order, a little after each other.
            LightRaySolver.Rays(_board, beam, _root, _rays);
            var rays = _rays;
            int changed = 0;
            float last = 0f;
            for (int s = 0; s < rays.Count; s++)
            {
                if (s >= _cores.Count)
                {
                    _glows.Add(Line("Glow " + s));
                    _cores.Add(Line("Beam " + s));
                    _shown.Add(default);
                    _grow.Add(1f);
                }
                var r = rays[s];
                bool same = s < _shownCount && Same(_shown[s], r);
                _shown[s] = r;
                if (!same)
                {
                    float delay = motion ? Mathf.Min(changed++ * GrowStagger, MaxStagger) : 0f;
                    _grow[s] = motion ? -delay / GrowTime : 1f;
                    last = Mathf.Max(last, motion ? delay + GrowTime : 0f);
                }
                Style(s);
                Draw(s);
            }
            _shownCount = rays.Count;
            for (int s = rays.Count; s < _cores.Count; s++)
            {
                _cores[s].enabled = false;
                _glows[s].enabled = false;
            }
            _arrive = _clock + last;

            if (_spark != null)
            {
                bool sparkNow = _board.Level.HasSpark && beam.Crosses(_board.Level.SparkX, _board.Level.SparkY);
                WorldKit.SetColor(_sparkMat, sparkNow ? new Color(1f, 0.92f, 0.55f) : new Color(0.75f, 0.72f, 0.6f));
                if (sparkNow && !_sparkLit && !first)
                {
                    if (motion)
                    {
                        _tweens.Pop(_spark, 0.6f, 0.4f);
                        Sparkle(_spark.position, new Color(1f, 0.9f, 0.5f), 18);
                    }
                    SparkLit?.Invoke();
                }
                _sparkLit = sparkNow;
            }

            // Targets that just became satisfied pop and sparkle when their light arrives.
            for (int i = 0; i < pieces.Count && i < _lit.Length; i++)
            {
                if (!pieces[i].IsTarget) continue;
                bool now = beam.IsSatisfied(i);
                if (now && !_lit[i] && !first)
                {
                    if (motion) _litQueue.Add((i, _arrive));
                    else Lit?.Invoke(i, LitColor(beam, i));
                }
                _lit[i] = now;
            }
        }

        /// <summary>How a piece's turning part faces in a state, or null for pieces that do not turn.</summary>
        static float? TurnYaw(PieceData p, int state)
        {
            switch (p.Type)
            {
                case PieceType.Mirror: return state == 0 ? -45f : 45f;
                case PieceType.Rotor: return RotorState.Orientation(state) == 0 ? -45f : 45f;
                case PieceType.Prism: return LightRaySolver.YawFor((Dir)state);
                case PieceType.Source: return LightRaySolver.YawFor(SourceState.Facing(state));
                default: return null;
            }
        }

        GameObject _ghost;

        /// <summary>
        /// The second hint tier (docs/04 "İpucu sistemi"): a faint copy of the piece as it should be, turned or moved,
        /// standing over the real one. It goes away with the next redraw (any move, undo or new hint).
        /// </summary>
        /// <param name="states">Board.StatesAfter of the hinted move.</param>
        public void ShowGhost(int piece, int[] states)
        {
            ClearGhost();
            if (_board == null || states == null || piece < 0 || piece >= _pieces.Count) return;
            var p = _board.Level.Pieces[piece];
            var src = _pieces[piece].Root;
            _ghost = Object.Instantiate(src.gameObject, src.parent);
            _ghost.name = "Hint Ghost";
            foreach (var c in _ghost.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            foreach (var m in _ghost.GetComponentsInChildren<MirrorController>()) Object.Destroy(m);
            var look = _kit.Colored(_kit.tintTransparent, new Color(1f, 0.62f, 0.95f, 0.5f));
            foreach (var r in _ghost.GetComponentsInChildren<Renderer>()) r.sharedMaterial = look;

            var (x, y) = _board.PositionIn(states, piece);
            _ghost.transform.localPosition = Cell(x, y) + Vector3.up * 0.04f;
            _ghost.transform.localScale = Vector3.one;
            var turn = _ghost.transform.Find("Turn");
            var yaw = TurnYaw(p, states[piece]);
            if (turn != null && yaw.HasValue) turn.localRotation = Quaternion.Euler(0f, yaw.Value, 0f);
            if (!ReducedMotion) _tweens.Pop(_ghost.transform, 0.15f, 0.3f);
        }

        void ClearGhost()
        {
            if (_ghost != null) Object.Destroy(_ghost);
            _ghost = null;
        }

        LightColor LitColor(BeamResult beam, int piece)
        {
            var c = beam.ReceivedAt(piece);
            return c != LightColor.None ? c : _board.Level.Pieces[piece].Color;
        }

        /// <summary>
        /// The board is solved: once the last beam arrives, every target sparkles, the beams flare and confetti flies.
        /// </summary>
        public void Celebrate()
        {
            if (_board == null) return;
            _celebrateAt = ReducedMotion ? _clock : _arrive + 0.05f;
        }

        /// <summary>Advances tweens, growing beams, queued pops and the celebration. PuzzleManager calls it every frame.</summary>
        public void Tick(float dt)
        {
            if (_board == null) return;
            _clock += dt;
            _tweens.Tick(dt);
            if (_spark != null && !ReducedMotion) _spark.localRotation = Quaternion.Euler(0f, _clock * 90f, 0f);

            for (int s = 0; s < _shownCount; s++)
            {
                if (_grow[s] >= 1f) continue;
                _grow[s] = Mathf.Min(1f, _grow[s] + dt / GrowTime);
                Draw(s);
            }

            for (int q = _litQueue.Count - 1; q >= 0; q--)
            {
                var (piece, at) = _litQueue[q];
                if (_clock < at) continue;
                _litQueue.RemoveAt(q);
                if (!_lit[piece]) continue; // undone before the light got there
                var go = _pieces[piece];
                var color = LitColor(_board.Simulate(), piece);
                _tweens.Pop(go.Main != null ? go.Main.transform : go.Root, 0.3f, 0.35f);
                Sparkle(go.Root.position + Vector3.up * 0.7f, ToColor(color), 14);
                Lit?.Invoke(piece, color);
            }

            if (_celebrateAt >= 0f && _clock >= _celebrateAt)
            {
                _celebrateAt = -1f;
                if (!ReducedMotion)
                {
                    _celebrate = 1f;
                    var beam = _board.Simulate();
                    var pieces = _board.Level.Pieces;
                    for (int i = 0; i < pieces.Count; i++)
                    {
                        if (!pieces[i].IsTarget) continue;
                        var go = _pieces[i];
                        _tweens.Pop(go.Main != null ? go.Main.transform : go.Root, 0.25f, 0.5f);
                        Sparkle(go.Root.position + Vector3.up * 0.7f, ToColor(LitColor(beam, i)), 20);
                    }
                    Confetti();
                }
                Celebrated?.Invoke();
            }

            if (_celebrate > 0f)
            {
                _celebrate = Mathf.Max(0f, _celebrate - dt / CelebrateTime);
                for (int s = 0; s < _shownCount; s++) Style(s);
            }
        }

        void Place(Transform t, Vector3 to, bool animate)
        {
            if (animate) _tweens.Move(t, to, MoveTime);
            else t.localPosition = to;
        }

        void Face(Transform t, float yaw, bool animate)
        {
            var to = Quaternion.Euler(0f, yaw, 0f);
            if (animate) _tweens.Turn(t, to, MoveTime);
            else t.localRotation = to;
        }

        static bool Same(WorldRay a, WorldRay b) =>
            a.Color == b.Color && a.Intensity == b.Intensity && (a.From - b.From).sqrMagnitude < 1e-6f && (a.To - b.To).sqrMagnitude < 1e-6f;

        void Sparkle(Vector3 at, Color color, int count)
        {
            if (ReducedMotion || _burst == null) return;
            var e = new ParticleSystem.EmitParams { position = at, startColor = color, applyShapeToPosition = true };
            _burst.Emit(e, count);
        }

        static readonly LightColor[] ConfettiColors =
            { LightColor.Red, LightColor.Orange, LightColor.Yellow, LightColor.Green, LightColor.Blue, LightColor.Purple };

        void Confetti()
        {
            if (_burst == null) return;
            var center = _root.position + Vector3.up * 1.2f;
            for (int i = 0; i < 48; i++)
            {
                float a = i * 2.39996f; // golden angle: an even spread without a random generator
                var e = new ParticleSystem.EmitParams
                {
                    position = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.3f + (i % 5) * 0.25f),
                    velocity = new Vector3(Mathf.Cos(a) * 0.6f, 1f, Mathf.Sin(a) * 0.6f) * (2.6f + (i % 7) * 0.35f),
                    startColor = ToColor(ConfettiColors[i % ConfettiColors.Length]),
                    startSize = 0.16f + (i % 3) * 0.04f,
                    startLifetime = 1.2f + (i % 4) * 0.15f,
                };
                _burst.Emit(e, 1);
            }
        }

        /// <summary>Width and color of beam <paramref name="s"/>, brighter while the board celebrates.</summary>
        void Style(int s)
        {
            var r = _shown[s];
            float k = Strength(r.Intensity);
            float flare = 1f + 0.8f * _celebrate;
            var col = ToColor(r.Color);
            var core = _cores[s];
            core.widthMultiplier = (0.07f + 0.06f * k) * flare;
            core.startColor = core.endColor = new Color(Mathf.Lerp(col.r, 1f, 0.5f), Mathf.Lerp(col.g, 1f, 0.5f), Mathf.Lerp(col.b, 1f, 0.5f), 0.5f + 0.5f * k);
            var glow = _glows[s];
            glow.widthMultiplier = (0.38f * k + 0.08f) * flare;
            glow.startColor = glow.endColor = new Color(col.r, col.g, col.b, Mathf.Min(1f, (0.32f * k + 0.06f) * flare));
        }

        /// <summary>Beam <paramref name="s"/> from its start to as far as it has grown; hidden until it starts.</summary>
        void Draw(int s)
        {
            var r = _shown[s];
            var end = Vector3.LerpUnclamped(r.From, r.To, Ease.OutCubic(Mathf.Clamp01(_grow[s])));
            bool visible = _grow[s] > 0f;
            _cores[s].enabled = _glows[s].enabled = visible;
            _cores[s].SetPosition(0, r.From);
            _cores[s].SetPosition(1, end);
            _glows[s].SetPosition(0, r.From);
            _glows[s].SetPosition(1, end);
        }

        /// <summary>Brightness of the hint / selection mark (0..1), without touching the rest of the board.</summary>
        public void Pulse(float pulse)
        {
            if (_markMat != null) WorldKit.SetColor(_markMat, _markColor * (0.35f + 0.65f * pulse));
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
