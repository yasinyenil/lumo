using Lumo.Game.Flow;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// Small colored pictures for the walking HUD, painted with Painter2D like <see cref="Icon"/>: the things Lumo
    /// carries (by item id) and what the context button does. A picture, not a word, tells a six-year-old what a
    /// thing is (docs/v3/03); an id with no picture yet gets a plain dot, so new content never breaks the HUD.
    /// </summary>
    sealed class Glyph : VisualElement
    {
        public const string Pick = "@pick", Talk = "@talk", Give = "@give", Mix = "@mix", Trail = "@trail", Heat = "@heat", Pour = "@pour", Room = "@room";

        /// <summary>The picture of a workshop step; a step with no picture of its own is stirring the pot.</summary>
        public static string Step(string step) => step == "heat" || step == "cook" ? Heat : step == "pour" || step == "squeeze" ? Pour : Mix;

        static readonly Color Green = Palette.Hex(0x3E8A5B), GreenLight = Palette.Hex(0x7BC86A), Shell = Palette.Hex(0xF7A1B5),
            ShellDark = Palette.Hex(0xE2708C), Water = Palette.Hex(0x5BB8E8), Steam = Palette.Hex(0xBDE6F6), Tea = Palette.Hex(0xF0705F),
            Purple = Palette.Hex(0x9B5DE5), Pot = Palette.Hex(0x3B3F6B);

        string _id;

        public Glyph(string id)
        {
            _id = id;
            pickingMode = PickingMode.Ignore;
            AddToClassList("glyph");
            generateVisualContent += Draw;
        }

        public string Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                MarkDirtyRepaint();
            }
        }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0f || _id == null) return;
            var o = new Vector2(r.x + (r.width - s) * 0.5f, r.y + (r.height - s) * 0.5f);
            Vector2 P(float x, float y) => o + new Vector2(x * s, y * s);

            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = Mathf.Max(2f, s * 0.09f);

            void Line(Color c, params Vector2[] pts)
            {
                p.strokeColor = c;
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.Stroke();
            }

            void Poly(Color c, params Vector2[] pts)
            {
                p.fillColor = c;
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.ClosePath();
                p.Fill();
            }

            void Oval(Color c, Vector2 center, float rx, float ry)
            {
                p.fillColor = c;
                p.BeginPath();
                Shapes.Ellipse(p, center, rx * s, ry * s);
                p.Fill();
            }

            void Steam2(float y)
            {
                Line(Steam, P(0.4f, y), P(0.36f, y - 0.1f), P(0.42f, y - 0.2f));
                Line(Steam, P(0.6f, y), P(0.56f, y - 0.1f), P(0.62f, y - 0.2f));
            }

            switch (ExploreGuide.IsOddMix(_id) ? "odd" : _id)
            {
                case "yosun":
                    Line(Green, P(0.3f, 0.9f), P(0.22f, 0.65f), P(0.32f, 0.42f), P(0.24f, 0.2f));
                    Line(GreenLight, P(0.5f, 0.9f), P(0.56f, 0.6f), P(0.46f, 0.35f), P(0.54f, 0.1f));
                    Line(Green, P(0.7f, 0.9f), P(0.78f, 0.68f), P(0.68f, 0.48f), P(0.76f, 0.3f));
                    break;
                case "kabuk":
                    Poly(Shell, P(0.5f, 0.86f), P(0.1f, 0.5f), P(0.2f, 0.26f), P(0.5f, 0.16f), P(0.8f, 0.26f), P(0.9f, 0.5f));
                    p.lineWidth = Mathf.Max(1.5f, s * 0.05f);
                    Line(ShellDark, P(0.5f, 0.82f), P(0.5f, 0.22f));
                    Line(ShellDark, P(0.5f, 0.82f), P(0.28f, 0.32f));
                    Line(ShellDark, P(0.5f, 0.82f), P(0.72f, 0.32f));
                    break;
                case "sicak-su":
                    Poly(Water, P(0.5f, 0.3f), P(0.72f, 0.62f), P(0.28f, 0.62f));
                    Oval(Water, P(0.5f, 0.68f), 0.24f, 0.22f);
                    Oval(Color.white, P(0.42f, 0.7f), 0.05f, 0.08f);
                    Steam2(0.24f);
                    break;
                case "cay":
                    Poly(Tea, P(0.18f, 0.42f), P(0.72f, 0.42f), P(0.64f, 0.86f), P(0.26f, 0.86f));
                    Line(Tea, P(0.72f, 0.5f), P(0.88f, 0.54f), P(0.84f, 0.7f), P(0.68f, 0.72f));
                    Steam2(0.32f);
                    break;
                case "odd":
                    Poly(Purple, Icon.StarPoints(P(0.5f, 0.52f), s * 0.44f, s * 0.2f));
                    Oval(Color.white, P(0.5f, 0.52f), 0.08f, 0.08f);
                    break;
                case Pick:
                    Line(Palette.White, P(0.5f, 0.2f), P(0.5f, 0.8f));
                    Line(Palette.White, P(0.2f, 0.5f), P(0.8f, 0.5f));
                    break;
                case Talk:
                    Poly(Palette.White, P(0.14f, 0.2f), P(0.86f, 0.2f), P(0.86f, 0.66f), P(0.46f, 0.66f), P(0.26f, 0.86f), P(0.28f, 0.66f), P(0.14f, 0.66f));
                    Oval(Palette.Accent, P(0.34f, 0.43f), 0.05f, 0.05f);
                    Oval(Palette.Accent, P(0.5f, 0.43f), 0.05f, 0.05f);
                    Oval(Palette.Accent, P(0.66f, 0.43f), 0.05f, 0.05f);
                    break;
                case Give:
                    // A heart: giving is a kindness.
                    Oval(Palette.White, P(0.34f, 0.38f), 0.2f, 0.2f);
                    Oval(Palette.White, P(0.66f, 0.38f), 0.2f, 0.2f);
                    Poly(Palette.White, P(0.16f, 0.46f), P(0.84f, 0.46f), P(0.5f, 0.86f));
                    break;
                case Mix:
                    Poly(Pot, P(0.16f, 0.44f), P(0.84f, 0.44f), P(0.74f, 0.86f), P(0.26f, 0.86f));
                    Line(Pot, P(0.1f, 0.44f), P(0.9f, 0.44f));
                    Steam2(0.32f);
                    break;
                case Heat:
                    Poly(Palette.Accent, P(0.5f, 0.08f), P(0.76f, 0.44f), P(0.8f, 0.66f), P(0.66f, 0.86f), P(0.34f, 0.86f), P(0.2f, 0.66f), P(0.28f, 0.42f), P(0.4f, 0.5f));
                    Poly(Palette.Sun, P(0.5f, 0.46f), P(0.64f, 0.68f), P(0.58f, 0.84f), P(0.42f, 0.84f), P(0.36f, 0.68f));
                    break;
                case Pour:
                    Poly(Pot, P(0.1f, 0.2f), P(0.5f, 0.08f), P(0.66f, 0.44f), P(0.26f, 0.56f));
                    Line(Water, P(0.66f, 0.42f), P(0.74f, 0.6f), P(0.74f, 0.9f));
                    Oval(Water, P(0.74f, 0.9f), 0.12f, 0.04f);
                    break;
                case Room:
                    // A lantern: a gold cage with a flame inside.
                    Poly(Palette.Accent, P(0.36f, 0.14f), P(0.64f, 0.14f), P(0.7f, 0.28f), P(0.3f, 0.28f));
                    Poly(Palette.Sun, P(0.3f, 0.28f), P(0.7f, 0.28f), P(0.74f, 0.76f), P(0.26f, 0.76f));
                    Poly(Palette.Accent, P(0.22f, 0.76f), P(0.78f, 0.76f), P(0.72f, 0.9f), P(0.28f, 0.9f));
                    Poly(Palette.White, P(0.5f, 0.36f), P(0.6f, 0.56f), P(0.5f, 0.7f), P(0.4f, 0.56f));
                    break;
                case Trail:
                    Oval(Palette.Sky, P(0.34f, 0.66f), 0.13f, 0.17f);
                    Oval(Palette.Sky, P(0.66f, 0.36f), 0.13f, 0.17f);
                    Oval(Palette.Sky, P(0.3f, 0.4f), 0.05f, 0.05f);
                    Oval(Palette.Sky, P(0.62f, 0.1f), 0.05f, 0.05f);
                    break;
                default:
                    Oval(Palette.Muted, P(0.5f, 0.5f), 0.26f, 0.26f);
                    break;
            }
        }
    }
}
