using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// Small builders for UI Toolkit elements with the game's look, so screens read as layout, not styling.
    /// Sizes are in panel units at the 1080×1920 reference resolution; touch targets stay ≥ 120 units (≈ 56 dp).
    /// </summary>
    static class Ui
    {
        public static readonly Color Sea = new Color(0.06f, 0.08f, 0.13f);
        public static readonly Color Panel = new Color(0.11f, 0.13f, 0.20f, 0.96f);
        public static readonly Color PanelLight = new Color(0.18f, 0.21f, 0.30f);
        public static readonly Color Accent = new Color(1f, 0.80f, 0.30f);
        public static readonly Color Text = new Color(0.96f, 0.95f, 0.90f);
        public static readonly Color TextDim = new Color(0.65f, 0.67f, 0.72f);
        public static readonly Color Locked = new Color(0.22f, 0.23f, 0.27f);
        public static readonly Color Solved = new Color(0.30f, 0.55f, 0.40f);

        public const float ButtonHeight = 128f;

        /// <summary>Body text size in panel units; GameApp sets it from the text size setting (docs/08).</summary>
        public static float FontBase = 40f;

        /// <summary>A layout box that lets taps through to the board unless it has a background.</summary>
        public static VisualElement Box(FlexDirection direction = FlexDirection.Column, bool passThrough = true)
        {
            var e = new VisualElement();
            e.style.flexDirection = direction;
            if (passThrough) e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public static VisualElement Card(FlexDirection direction = FlexDirection.Column)
        {
            var e = Box(direction, passThrough: false);
            e.style.backgroundColor = Panel;
            SetRadius(e, 28f);
            SetPadding(e, 28f);
            e.style.marginBottom = 24f;
            return e;
        }

        public static Label Label(string text, float scale = 1f, Color? color = null, bool bold = false)
        {
            var l = new Label(text);
            l.pickingMode = PickingMode.Ignore;
            l.style.fontSize = FontBase * scale;
            l.style.color = color ?? Text;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            return l;
        }

        public static Button Button(string text, Action onClick, bool primary = false)
        {
            var b = new Button(onClick) { text = text };
            b.style.height = ButtonHeight;
            b.style.minWidth = 160f;
            b.style.fontSize = FontBase;
            b.style.backgroundColor = primary ? Accent : PanelLight;
            b.style.color = primary ? new Color(0.12f, 0.10f, 0.05f) : Text;
            b.style.unityFontStyleAndWeight = primary ? FontStyle.Bold : FontStyle.Normal;
            SetRadius(b, 32f);
            SetBorder(b, 0f, Color.clear);
            b.style.marginLeft = b.style.marginRight = 10f;
            b.style.marginTop = b.style.marginBottom = 8f;
            b.style.paddingLeft = b.style.paddingRight = 28f;
            return b;
        }

        /// <summary>Full-screen dimmed layer that catches taps (for dialogue and modals).</summary>
        public static VisualElement Overlay(float dim = 0.55f)
        {
            var e = Box(FlexDirection.Column, passThrough: false);
            e.style.position = Position.Absolute;
            e.style.left = e.style.right = e.style.top = e.style.bottom = 0f;
            e.style.backgroundColor = new Color(0f, 0f, 0f, dim);
            e.style.justifyContent = Justify.Center;
            SetPadding(e, 48f);
            return e;
        }

        /// <summary>A row of filled and empty star marks, drawn as shapes so no glyph is needed.</summary>
        public static VisualElement Stars(int stars, float size = 22f)
        {
            var row = Box(FlexDirection.Row);
            for (int i = 0; i < 3; i++)
            {
                var s = new VisualElement { pickingMode = PickingMode.Ignore };
                s.style.width = s.style.height = size;
                s.style.marginLeft = s.style.marginRight = 3f;
                s.style.backgroundColor = i < stars ? Accent : new Color(1f, 1f, 1f, 0.15f);
                s.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
                row.Add(s);
            }
            return row;
        }

        public static void SetRadius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        }

        public static void SetPadding(VisualElement e, float p)
        {
            e.style.paddingLeft = e.style.paddingRight = p;
            e.style.paddingTop = e.style.paddingBottom = p;
        }

        public static void SetBorder(VisualElement e, float width, Color color)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = width;
            e.style.borderTopWidth = e.style.borderBottomWidth = width;
            e.style.borderLeftColor = e.style.borderRightColor = color;
            e.style.borderTopColor = e.style.borderBottomColor = color;
        }
    }
}
