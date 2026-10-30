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
        Build,
    }

    /// <summary>Rounded line icons painted with Painter2D, so the game needs no icon images and they stay sharp at any size.</summary>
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
                case IconKind.Build:
                    // A small hammer: the Atölye.
                    Line(P(0.22f, 0.82f), P(0.58f, 0.46f));
                    Poly(P(0.44f, 0.3f), P(0.62f, 0.12f), P(0.86f, 0.36f), P(0.68f, 0.54f));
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

    /// <summary>A row of three painted stars, the first <c>count</c> gold with a warm outline.</summary>
    sealed class StarsView : VisualElement
    {
        readonly int _count;
        int _shown = 3;

        /// <summary>How many of the earned stars are filled yet; the result card raises it one by one.</summary>
        public int Shown
        {
            get => _shown;
            set
            {
                _shown = value;
                MarkDirtyRepaint();
            }
        }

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
                    var pts = Icon.StarPoints(c, h * 0.5f, h * 0.23f);
                    bool on = i < _count && i < _shown;
                    p.fillColor = on ? Palette.Sun : Palette.WithAlpha(Palette.PaperEdge, 0.9f);
                    p.strokeColor = on ? Palette.Accent : Palette.WithAlpha(Palette.Muted, 0.5f);
                    p.lineWidth = Mathf.Max(1.5f, h * 0.06f);
                    p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    p.MoveTo(pts[0]);
                    for (int k = 1; k < pts.Length; k++) p.LineTo(pts[k]);
                    p.ClosePath();
                    p.Fill();
                    p.Stroke();
                }
            };
        }
    }

    static class Shapes
    {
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
    }

    /// <summary>
    /// Lumo from the character sheet (docs/02): a round, soft yellow spirit with big amber eyes, rosy cheeks, a small
    /// smile, little arms and feet, in a warm glow. <see cref="Mood"/> tints the glow (dimmed light is paler) and
    /// <see cref="Happy"/> closes the eyes into smiling arcs and raises the arms.
    /// </summary>
    sealed class LumoArt : VisualElement
    {
        Color _mood = Palette.Sun;
        bool _happy;
        string _costume;

        /// <summary>The active player's costume (Wardrobe id); every Lumo drawing wears it unless it has its own.</summary>
        public static string Worn = "default";

        /// <summary>A costume for this drawing only (the wardrobe's previews); null wears <see cref="Worn"/>.</summary>
        public string Costume
        {
            get => _costume;
            set
            {
                _costume = value;
                MarkDirtyRepaint();
            }
        }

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

        public bool Happy
        {
            get => _happy;
            set
            {
                _happy = value;
                MarkDirtyRepaint();
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0f) return;
            var c = r.center + new Vector2(0f, -s * 0.02f);
            var p = ctx.painter2D;
            float rad = s * 0.3f;

            for (int i = 6; i >= 1; i--)
            {
                p.fillColor = Palette.WithAlpha(_mood, 0.07f);
                p.BeginPath();
                p.Arc(c, rad * (1f + i * 0.12f), Icon.Deg(0f), Icon.Deg(360f));
                p.Fill();
            }

            var body = _mood;
            var shade = Color.Lerp(body, Palette.Accent, 0.35f);
            // Feet and arms behind the body.
            p.fillColor = shade;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                p.BeginPath();
                Shapes.Ellipse(p, c + new Vector2(sd * rad * 0.38f, rad * 0.98f), rad * 0.24f, rad * 0.16f);
                p.Fill();
                p.BeginPath();
                var arm = _happy ? c + new Vector2(sd * rad * 1.02f, -rad * 0.35f) : c + new Vector2(sd * rad * 1.02f, rad * 0.18f);
                Shapes.Ellipse(p, arm, rad * 0.2f, rad * 0.15f);
                p.Fill();
            }

            p.fillColor = body;
            p.BeginPath();
            p.Arc(c, rad, Icon.Deg(0f), Icon.Deg(360f));
            p.Fill();
            p.fillColor = Palette.WithAlpha(Color.white, 0.45f);
            p.BeginPath();
            Shapes.Ellipse(p, c + new Vector2(-rad * 0.38f, -rad * 0.5f), rad * 0.22f, rad * 0.14f);
            p.Fill();

            var ink = Palette.Hex(0x4A2E1A);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var eye = c + new Vector2(sd * rad * 0.36f, -rad * 0.06f);
                if (_happy)
                {
                    p.strokeColor = ink;
                    p.lineWidth = rad * 0.08f;
                    p.lineCap = LineCap.Round;
                    p.BeginPath();
                    p.Arc(eye + new Vector2(0f, rad * 0.06f), rad * 0.14f, Icon.Deg(200f), Icon.Deg(340f));
                    p.Stroke();
                }
                else
                {
                    p.fillColor = ink;
                    p.BeginPath();
                    Shapes.Ellipse(p, eye, rad * 0.15f, rad * 0.19f);
                    p.Fill();
                    p.fillColor = Palette.Hex(0xB86A1E);
                    p.BeginPath();
                    Shapes.Ellipse(p, eye + new Vector2(0f, rad * 0.06f), rad * 0.1f, rad * 0.1f);
                    p.Fill();
                    p.fillColor = Color.white;
                    p.BeginPath();
                    p.Arc(eye + new Vector2(rad * 0.05f, -rad * 0.07f), rad * 0.055f, Icon.Deg(0f), Icon.Deg(360f));
                    p.Fill();
                }
                p.fillColor = Palette.WithAlpha(Palette.Hex(0xFF8E8E), 0.6f);
                p.BeginPath();
                Shapes.Ellipse(p, c + new Vector2(sd * rad * 0.58f, rad * 0.2f), rad * 0.13f, rad * 0.08f);
                p.Fill();
            }

            p.strokeColor = ink;
            p.lineWidth = rad * 0.06f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.Arc(c + new Vector2(0f, rad * 0.16f), rad * (_happy ? 0.2f : 0.13f), Icon.Deg(20f), Icon.Deg(160f));
            p.Stroke();

            DrawCostume(p, c, rad, _costume ?? Worn);
        }

        static void Polygon(Painter2D p, Color fill, params Vector2[] pts)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
            p.Fill();
        }

        static void Dot(Painter2D p, Vector2 at, float r, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.Arc(at, r, Icon.Deg(0f), Icon.Deg(360f));
            p.Fill();
        }

        /// <summary>The same accessories as the 3D Lumo (Wearables): captain's hat, flower crown, scarf, crown.</summary>
        static void DrawCostume(Painter2D p, Vector2 c, float rad, string costume)
        {
            Vector2 P(float x, float y) => c + new Vector2(x * rad, y * rad);
            switch (costume)
            {
                case "captain":
                    Polygon(p, Palette.White, P(-0.5f, -0.96f), P(-0.58f, -1.32f), P(0.58f, -1.32f), P(0.5f, -0.96f));
                    Polygon(p, Palette.Hex(0x3B4A7A), P(-0.56f, -0.84f), P(-0.56f, -1.0f), P(0.56f, -1.0f), P(0.56f, -0.84f));
                    p.fillColor = Palette.Hex(0x2E2A3A);
                    p.BeginPath();
                    Shapes.Ellipse(p, P(0f, -0.82f), rad * 0.5f, rad * 0.09f);
                    p.Fill();
                    Dot(p, P(0f, -1.12f), rad * 0.08f, Palette.Hex(0xF5C04A));
                    break;
                case "flowers":
                    for (int i = 0; i < 7; i++)
                    {
                        float a = Mathf.Lerp(200f, 340f, i / 6f) * Mathf.Deg2Rad;
                        var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad * 0.97f;
                        Dot(p, at, rad * 0.17f, i % 2 == 0 ? Palette.Hex(0xF59ABF) : Palette.Hex(0xFFD45C));
                        Dot(p, at, rad * 0.06f, i % 2 == 0 ? Palette.Hex(0xFFD45C) : Palette.White);
                    }
                    break;
                case "scarf":
                    Polygon(p, Palette.Hex(0xF0705F), P(-0.86f, 0.42f), P(0.86f, 0.42f), P(0.8f, 0.66f), P(-0.8f, 0.66f));
                    Polygon(p, Palette.Hex(0xF0705F), P(0.3f, 0.6f), P(0.56f, 0.6f), P(0.62f, 1.08f), P(0.36f, 1.08f));
                    Polygon(p, Palette.White, P(0.35f, 1.0f), P(0.62f, 1.0f), P(0.63f, 1.08f), P(0.36f, 1.08f));
                    break;
                case "crown":
                    Polygon(p, Palette.Hex(0xF5C04A), P(-0.5f, -0.86f), P(-0.56f, -1.32f), P(-0.28f, -1.1f), P(0f, -1.4f), P(0.28f, -1.1f),
                        P(0.56f, -1.32f), P(0.5f, -0.86f));
                    Dot(p, P(0f, -1.0f), rad * 0.09f, Palette.Hex(0x7FD8F0));
                    Dot(p, P(-0.3f, -0.97f), rad * 0.06f, Palette.Hex(0xF59ABF));
                    Dot(p, P(0.3f, -0.97f), rad * 0.06f, Palette.Hex(0xF59ABF));
                    break;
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

            var disc = Ui.Box("dialogue__portrait", "portrait", "center");
            disc.style.backgroundColor = Palette.Speaker(speakerKey);
            var initial = Ui.Text(string.IsNullOrEmpty(speakerName) ? "?" : speakerName.Substring(0, 1), "portrait__initial");
            disc.Add(initial);
            return disc;
        }
    }
}
