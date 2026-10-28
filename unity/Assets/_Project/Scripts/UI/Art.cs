using UnityEngine;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    public enum IconKind
    {
        None,
        Back,
        Home,
        Undo,
        Reset,
        Hint,
        Settings,
        Players,
        Play,
        Lock,
        Star,
        Dust,
        Clock,
        Close,
        Check,
        Next,
        Skip,
        SunBright,
        SunSoft,
        Moon,
        Map,
    }

    /// <summary>Line icons painted with Painter2D, so the game needs no icon images and they stay sharp at any size.</summary>
    sealed class Icon : VisualElement
    {
        IconKind _kind;
        Color _color;

        public Icon(IconKind kind, Color color)
        {
            _kind = kind;
            _color = color;
            pickingMode = PickingMode.Ignore;
            AddToClassList("btn__icon");
            generateVisualContent += Draw;
        }

        public void Set(IconKind kind, Color color)
        {
            _kind = kind;
            _color = color;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0f) return;
            var o = new Vector2(r.x + (r.width - s) * 0.5f, r.y + (r.height - s) * 0.5f);
            Vector2 P(float x, float y) => o + new Vector2(x * s, y * s);

            var p = ctx.painter2D;
            p.strokeColor = _color;
            p.fillColor = _color;
            p.lineWidth = Mathf.Max(2f, s * 0.1f);
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            void Line(params Vector2[] pts)
            {
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.Stroke();
            }

            void Poly(params Vector2[] pts)
            {
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.ClosePath();
                p.Fill();
            }

            void Circle(Vector2 c, float radius, bool fill)
            {
                p.BeginPath();
                p.Arc(c, radius, Deg(0f), Deg(360f));
                p.ClosePath();
                if (fill) p.Fill();
                else p.Stroke();
            }

            void ArcStroke(Vector2 c, float radius, float from, float to)
            {
                p.BeginPath();
                p.Arc(c, radius, Deg(from), Deg(to));
                p.Stroke();
            }

            switch (_kind)
            {
                case IconKind.Back:
                    Line(P(0.62f, 0.18f), P(0.3f, 0.5f), P(0.62f, 0.82f));
                    break;
                case IconKind.Next:
                    Line(P(0.38f, 0.18f), P(0.7f, 0.5f), P(0.38f, 0.82f));
                    break;
                case IconKind.Home:
                    Line(P(0.14f, 0.5f), P(0.5f, 0.16f), P(0.86f, 0.5f));
                    Line(P(0.26f, 0.42f), P(0.26f, 0.84f), P(0.74f, 0.84f), P(0.74f, 0.42f));
                    break;
                case IconKind.Undo:
                    ArcStroke(P(0.52f, 0.56f), s * 0.3f, -170f, 90f);
                    Line(P(0.12f, 0.36f), P(0.22f, 0.56f), P(0.42f, 0.48f));
                    break;
                case IconKind.Reset:
                    ArcStroke(P(0.5f, 0.52f), s * 0.32f, -60f, 250f);
                    Poly(P(0.7f, 0.08f), P(0.84f, 0.32f), P(0.58f, 0.32f));
                    break;
                case IconKind.Hint:
                    Circle(P(0.5f, 0.4f), s * 0.24f, false);
                    Line(P(0.4f, 0.74f), P(0.6f, 0.74f));
                    Line(P(0.43f, 0.88f), P(0.57f, 0.88f));
                    break;
                case IconKind.Settings:
                    Circle(P(0.5f, 0.5f), s * 0.16f, false);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Line(P(0.5f, 0.5f) + d * s * 0.27f, P(0.5f, 0.5f) + d * s * 0.4f);
                    }
                    break;
                case IconKind.Players:
                    Circle(P(0.36f, 0.34f), s * 0.13f, false);
                    ArcStroke(P(0.36f, 0.86f), s * 0.24f, 180f, 360f);
                    Circle(P(0.7f, 0.38f), s * 0.1f, false);
                    ArcStroke(P(0.72f, 0.84f), s * 0.18f, 200f, 340f);
                    break;
                case IconKind.Play:
                    Poly(P(0.3f, 0.16f), P(0.82f, 0.5f), P(0.3f, 0.84f));
                    break;
                case IconKind.Lock:
                    ArcStroke(P(0.5f, 0.42f), s * 0.2f, 180f, 360f);
                    Line(P(0.3f, 0.42f), P(0.3f, 0.5f));
                    Line(P(0.7f, 0.42f), P(0.7f, 0.5f));
                    Poly(P(0.2f, 0.48f), P(0.8f, 0.48f), P(0.8f, 0.88f), P(0.2f, 0.88f));
                    break;
                case IconKind.Star:
                    Poly(StarPoints(P(0.5f, 0.53f), s * 0.46f, s * 0.2f));
                    break;
                case IconKind.Dust:
                    Poly(P(0.5f, 0.08f), P(0.86f, 0.42f), P(0.5f, 0.92f), P(0.14f, 0.42f));
                    break;
                case IconKind.Clock:
                    Circle(P(0.5f, 0.5f), s * 0.38f, false);
                    Line(P(0.5f, 0.26f), P(0.5f, 0.5f), P(0.68f, 0.62f));
                    break;
                case IconKind.Close:
                    Line(P(0.22f, 0.22f), P(0.78f, 0.78f));
                    Line(P(0.78f, 0.22f), P(0.22f, 0.78f));
                    break;
                case IconKind.Check:
                    Line(P(0.18f, 0.52f), P(0.42f, 0.76f), P(0.84f, 0.26f));
                    break;
                case IconKind.Skip:
                    Poly(P(0.14f, 0.2f), P(0.5f, 0.5f), P(0.14f, 0.8f));
                    Poly(P(0.5f, 0.2f), P(0.86f, 0.5f), P(0.5f, 0.8f));
                    break;
                case IconKind.SunBright:
                case IconKind.SunSoft:
                {
                    bool bright = _kind == IconKind.SunBright;
                    Circle(P(0.5f, 0.5f), s * (bright ? 0.2f : 0.16f), true);
                    int rays = bright ? 8 : 4;
                    for (int i = 0; i < rays; i++)
                    {
                        float a = i * 2f * Mathf.PI / rays;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Line(P(0.5f, 0.5f) + d * s * 0.32f, P(0.5f, 0.5f) + d * s * (bright ? 0.46f : 0.4f));
                    }
                    break;
                }
                case IconKind.Moon:
                    p.BeginPath();
                    p.Arc(P(0.5f, 0.5f), s * 0.36f, Deg(-60f), Deg(240f));
                    p.Arc(P(0.66f, 0.38f), s * 0.28f, Deg(225f), Deg(-45f), ArcDirection.CounterClockwise);
                    p.ClosePath();
                    p.Fill();
                    break;
                case IconKind.Map:
                    Line(P(0.12f, 0.24f), P(0.38f, 0.14f), P(0.62f, 0.24f), P(0.88f, 0.14f), P(0.88f, 0.76f),
                        P(0.62f, 0.86f), P(0.38f, 0.76f), P(0.12f, 0.86f), P(0.12f, 0.24f));
                    Line(P(0.38f, 0.14f), P(0.38f, 0.76f));
                    Line(P(0.62f, 0.24f), P(0.62f, 0.86f));
                    break;
            }
        }

        public static Angle Deg(float d) => new Angle(d, AngleUnit.Degree);

        /// <summary>Corners of a five-pointed star, first point up (panel y grows down).</summary>
        public static Vector2[] StarPoints(Vector2 c, float outer, float inner)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = -Mathf.PI / 2f + i * Mathf.PI / 5f;
                float rad = i % 2 == 0 ? outer : inner;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
            }
            return pts;
        }
    }

    /// <summary>A row of three painted stars, the first <c>count</c> gold.</summary>
    sealed class StarsView : VisualElement
    {
        readonly int _count;

        public StarsView(int count, float size)
        {
            _count = count;
            pickingMode = PickingMode.Ignore;
            style.width = size * 3.3f;
            style.height = size;
            generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                float h = contentRect.height;
                for (int i = 0; i < 3; i++)
                {
                    var c = new Vector2(h * 0.5f + i * h * 1.15f, h * 0.53f);
                    p.fillColor = i < _count ? Palette.Gold : new Color(1f, 1f, 1f, 0.16f);
                    p.BeginPath();
                    var pts = Icon.StarPoints(c, h * 0.5f, h * 0.22f);
                    p.MoveTo(pts[0]);
                    for (int k = 1; k < pts.Length; k++) p.LineTo(pts[k]);
                    p.ClosePath();
                    p.Fill();
                }
            };
        }
    }

    /// <summary>
    /// The night sky over the sea behind every menu: a vertical gradient, a warm glow on the horizon,
    /// a scatter of stars and a few wave lines. Hidden while a level is on screen (the board draws its own).
    /// </summary>
    sealed class Backdrop : VisualElement
    {
        Color _glow = Palette.Gold;

        public Backdrop()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
        }

        /// <summary>Tints the horizon glow (the selected island's color on the map).</summary>
        public void SetGlow(Color c)
        {
            _glow = c;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            if (r.width <= 0f) return;
            float horizon = r.height * 0.62f;
            Gradient(ctx, new Rect(0, 0, r.width, horizon), Palette.Hex(0x0A0E24), Palette.Hex(0x1D2452));
            Gradient(ctx, new Rect(0, horizon, r.width, r.height - horizon), Palette.Hex(0x10305A), Palette.Hex(0x081428));

            var p = ctx.painter2D;
            // Horizon glow: stacked translucent ellipses.
            for (int i = 6; i >= 1; i--)
            {
                p.fillColor = Palette.WithAlpha(_glow, 0.035f);
                p.BeginPath();
                Ellipse(p, new Vector2(r.width * 0.5f, horizon), r.width * 0.09f * i, r.height * 0.035f * i);
                p.Fill();
            }

            // Stars: fixed pseudo-random positions so they never jump between frames.
            var rng = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                float x = (float)rng.NextDouble() * r.width;
                float y = (float)rng.NextDouble() * horizon * 0.9f;
                float size = 1.2f + (float)rng.NextDouble() * 2.4f;
                p.fillColor = new Color(1f, 0.97f, 0.88f, 0.25f + (float)rng.NextDouble() * 0.55f);
                p.BeginPath();
                p.Arc(new Vector2(x, y), size, Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
            }

            // Gentle waves.
            p.lineWidth = 3f;
            p.lineCap = LineCap.Round;
            for (int row = 0; row < 5; row++)
            {
                float y = horizon + 40f + row * (r.height - horizon) / 5.5f;
                p.strokeColor = new Color(0.6f, 0.8f, 1f, 0.08f + row * 0.02f);
                float offset = row % 2 == 0 ? 0f : 90f;
                for (float x = -offset; x < r.width; x += 240f)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(x, y));
                    p.BezierCurveTo(new Vector2(x + 40f, y - 14f), new Vector2(x + 80f, y - 14f), new Vector2(x + 120f, y));
                    p.Stroke();
                }
            }
        }

        public static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            const int n = 40;
            for (int i = 0; i <= n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                var pt = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                if (i == 0) p.MoveTo(pt);
                else p.LineTo(pt);
            }
            p.ClosePath();
        }

        /// <summary>A rectangle whose color runs from <paramref name="top"/> to <paramref name="bottom"/>.</summary>
        public static void Gradient(MeshGenerationContext ctx, Rect rect, Color top, Color bottom)
        {
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMin, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMin, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMax, rect.yMax, Vertex.nearZ), tint = bottom });
            mesh.SetNextVertex(new Vertex { position = new Vector3(rect.xMin, rect.yMax, Vertex.nearZ), tint = bottom });
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
        }
    }

    /// <summary>One island on the map: sea ring, beach, hill in the island's color and its lighthouse.</summary>
    sealed class IslandArt : VisualElement
    {
        readonly Color _color;
        readonly bool _locked;
        readonly bool _lit;
        readonly int _seed;

        public IslandArt(int island, bool locked, bool lit)
        {
            _color = Palette.Island(island);
            _locked = locked;
            _lit = lit;
            _seed = island;
            pickingMode = PickingMode.Ignore;
            AddToClassList("stop__art");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0f) return;
            var c = new Vector2(r.center.x, r.center.y + s * 0.1f);
            var p = ctx.painter2D;
            var hill = _locked ? Color.Lerp(_color, Palette.Locked, 0.75f) : _color;

            if (_lit && !_locked)
            {
                for (int i = 5; i >= 1; i--)
                {
                    p.fillColor = Palette.WithAlpha(_color, 0.05f);
                    p.BeginPath();
                    p.Arc(c + new Vector2(0f, -s * 0.12f), s * 0.1f * i, Icon.Deg(0f), Icon.Deg(360f));
                    p.Fill();
                }
            }

            p.fillColor = new Color(0.55f, 0.8f, 1f, _locked ? 0.06f : 0.14f);
            p.BeginPath();
            Backdrop.Ellipse(p, c, s * 0.48f, s * 0.2f);
            p.Fill();

            p.fillColor = _locked ? Palette.Hex(0x4A4F6A) : Palette.Hex(0xF3D9A4);
            p.BeginPath();
            Backdrop.Ellipse(p, c, s * 0.4f, s * 0.15f);
            p.Fill();

            // The hill: a soft dome with a lighter top.
            p.fillColor = hill;
            p.BeginPath();
            p.MoveTo(c + new Vector2(-s * 0.34f, 0f));
            p.BezierCurveTo(c + new Vector2(-s * 0.3f, -s * 0.3f), c + new Vector2(s * 0.3f, -s * 0.34f), c + new Vector2(s * 0.34f, 0f));
            p.BezierCurveTo(c + new Vector2(s * 0.2f, s * 0.09f), c + new Vector2(-s * 0.2f, s * 0.09f), c + new Vector2(-s * 0.34f, 0f));
            p.Fill();
            p.fillColor = Color.Lerp(hill, Color.white, 0.22f);
            p.BeginPath();
            Backdrop.Ellipse(p, c + new Vector2(-s * 0.08f, -s * 0.15f), s * 0.12f, s * 0.05f);
            p.Fill();

            // Lighthouse on the hill.
            var baseL = c + new Vector2(s * 0.04f, -s * 0.16f);
            float w0 = s * 0.075f, w1 = s * 0.05f, h = s * 0.3f;
            p.fillColor = _locked ? Palette.Hex(0x8088A8) : Palette.Hex(0xFFF6E5);
            p.BeginPath();
            p.MoveTo(baseL + new Vector2(-w0, 0f));
            p.LineTo(baseL + new Vector2(w0, 0f));
            p.LineTo(baseL + new Vector2(w1, -h));
            p.LineTo(baseL + new Vector2(-w1, -h));
            p.ClosePath();
            p.Fill();
            p.fillColor = _locked ? Palette.Hex(0x5A6080) : Palette.Hex(0xE85D5D);
            for (int band = 0; band < 2; band++)
            {
                float y0 = -h * (0.25f + band * 0.35f), y1 = y0 - h * 0.14f;
                float wa = Mathf.Lerp(w0, w1, -y0 / h), wb = Mathf.Lerp(w0, w1, -y1 / h);
                p.BeginPath();
                p.MoveTo(baseL + new Vector2(-wa, y0));
                p.LineTo(baseL + new Vector2(wa, y0));
                p.LineTo(baseL + new Vector2(wb, y1));
                p.LineTo(baseL + new Vector2(-wb, y1));
                p.ClosePath();
                p.Fill();
            }
            var lamp = baseL + new Vector2(0f, -h - s * 0.04f);
            p.fillColor = _lit && !_locked ? Palette.Gold : Palette.Hex(0x2A3050);
            p.BeginPath();
            p.Arc(lamp, s * 0.045f, Icon.Deg(0f), Icon.Deg(360f));
            p.Fill();
            p.fillColor = _locked ? Palette.Hex(0x5A6080) : Palette.Hex(0x3B4CCA);
            p.BeginPath();
            p.MoveTo(lamp + new Vector2(-s * 0.06f, -s * 0.035f));
            p.LineTo(lamp + new Vector2(s * 0.06f, -s * 0.035f));
            p.LineTo(lamp + new Vector2(0f, -s * 0.09f));
            p.ClosePath();
            p.Fill();

            if (_lit && !_locked)
            {
                p.strokeColor = Palette.WithAlpha(Palette.Gold, 0.5f);
                p.lineWidth = s * 0.012f;
                p.lineCap = LineCap.Round;
                for (int i = -1; i <= 1; i += 2)
                {
                    p.BeginPath();
                    p.MoveTo(lamp + new Vector2(i * s * 0.07f, 0f));
                    p.LineTo(lamp + new Vector2(i * s * 0.2f, -s * 0.03f));
                    p.Stroke();
                }
            }

            if (_locked)
            {
                var badge = c + new Vector2(s * 0.28f, -s * 0.3f);
                p.fillColor = Palette.Hex(0x1B2147);
                p.BeginPath();
                p.Arc(badge, s * 0.1f, Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
                p.strokeColor = Palette.Muted;
                p.fillColor = Palette.Muted;
                p.lineWidth = s * 0.014f;
                p.BeginPath();
                p.Arc(badge + new Vector2(0f, -s * 0.012f), s * 0.035f, Icon.Deg(180f), Icon.Deg(360f));
                p.Stroke();
                p.BeginPath();
                p.MoveTo(badge + new Vector2(-s * 0.05f, -s * 0.012f));
                p.LineTo(badge + new Vector2(s * 0.05f, -s * 0.012f));
                p.LineTo(badge + new Vector2(s * 0.05f, s * 0.05f));
                p.LineTo(badge + new Vector2(-s * 0.05f, s * 0.05f));
                p.ClosePath();
                p.Fill();
            }
        }
    }

    /// <summary>Lumo: a drop of light with two big eyes (docs/02). <see cref="Mood"/> tints it (happy gold, worried pale blue).</summary>
    sealed class LumoArt : VisualElement
    {
        Color _mood = Palette.Gold;

        public LumoArt()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public Color Mood
        {
            get => _mood;
            set
            {
                _mood = value;
                MarkDirtyRepaint();
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0f) return;
            var c = r.center + new Vector2(0f, s * 0.06f);
            var p = ctx.painter2D;

            for (int i = 6; i >= 1; i--)
            {
                p.fillColor = Palette.WithAlpha(_mood, 0.06f);
                p.BeginPath();
                p.Arc(c, s * 0.08f * i, Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
            }

            // The drop: round bottom, pointed top.
            float rad = s * 0.27f;
            p.fillColor = _mood;
            p.BeginPath();
            p.MoveTo(c + new Vector2(0f, -rad * 1.75f));
            p.BezierCurveTo(c + new Vector2(rad * 0.45f, -rad * 1.1f), c + new Vector2(rad, -rad * 0.6f), c + new Vector2(rad, 0f));
            p.Arc(c, rad, Icon.Deg(0f), Icon.Deg(180f));
            p.BezierCurveTo(c + new Vector2(-rad, -rad * 0.6f), c + new Vector2(-rad * 0.45f, -rad * 1.1f), c + new Vector2(0f, -rad * 1.75f));
            p.Fill();
            p.fillColor = Color.Lerp(_mood, Color.white, 0.55f);
            p.BeginPath();
            Backdrop.Ellipse(p, c + new Vector2(-rad * 0.35f, -rad * 0.55f), rad * 0.18f, rad * 0.28f);
            p.Fill();

            for (int side = -1; side <= 1; side += 2)
            {
                var eye = c + new Vector2(side * rad * 0.38f, rad * 0.02f);
                p.fillColor = Color.white;
                p.BeginPath();
                Backdrop.Ellipse(p, eye, rad * 0.2f, rad * 0.26f);
                p.Fill();
                p.fillColor = Palette.Ink;
                p.BeginPath();
                p.Arc(eye + new Vector2(rad * 0.03f, rad * 0.05f), rad * 0.12f, Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
                p.fillColor = Color.white;
                p.BeginPath();
                p.Arc(eye + new Vector2(rad * 0.07f, -rad * 0.02f), rad * 0.04f, Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
            }
        }
    }

    /// <summary>A speaker's round portrait: Lumo is drawn, everyone else gets a colored disc with an initial.</summary>
    static class Portrait
    {
        public static VisualElement For(string speakerKey, string speakerName)
        {
            if (speakerKey == "UI_SPEAKER_LUMO")
            {
                var lumo = new LumoArt();
                lumo.AddToClassList("dialogue__portrait");
                return lumo;
            }

            var disc = Ui.Box("dialogue__portrait", "center");
            var color = Palette.Speaker(speakerKey);
            disc.style.backgroundColor = color;
            disc.style.borderTopLeftRadius = disc.style.borderTopRightRadius = 75f;
            disc.style.borderBottomLeftRadius = disc.style.borderBottomRightRadius = 75f;
            disc.style.borderTopWidth = disc.style.borderBottomWidth = disc.style.borderLeftWidth = disc.style.borderRightWidth = 6f;
            var rim = Color.Lerp(color, Color.white, 0.4f);
            disc.style.borderTopColor = disc.style.borderBottomColor = disc.style.borderLeftColor = disc.style.borderRightColor = rim;
            var initial = Ui.Text(string.IsNullOrEmpty(speakerName) ? "?" : speakerName.Substring(0, 1), "t-display");
            initial.style.fontSize = 72f;
            initial.style.color = Palette.Ink;
            initial.style.textShadow = new TextShadow();
            disc.Add(initial);
            return disc;
        }
    }
}
