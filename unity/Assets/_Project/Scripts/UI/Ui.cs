using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// Builders for the game's UI Toolkit elements. Looks live in UI/Lumo.uss; these only pick classes, so screens read
    /// as layout. Buttons are plain elements with a Clickable (no theme Button), which keeps the theme out of the way.
    /// </summary>
    static class Ui
    {
        public static VisualElement Box(params string[] classes)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        /// <summary>A box that catches taps, so they do not reach the board under it.</summary>
        public static VisualElement Solid(params string[] classes)
        {
            var e = Box(classes);
            e.pickingMode = PickingMode.Position;
            return e;
        }

        public static Label Text(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) l.AddToClassList(c);
            return l;
        }

        /// <summary>A tappable pill: optional icon, optional label. Extra classes pick the variant (btn--primary, ...).</summary>
        public static Tap Button(string label, Action onClick, IconKind icon = IconKind.None, params string[] classes)
        {
            var b = new Tap(onClick);
            b.AddToClassList("btn");
            foreach (var c in classes)
                if (!string.IsNullOrEmpty(c)) b.AddToClassList(c);
            if (icon != IconKind.None) b.Add(new Icon(icon, OnAccent(classes) ? Palette.White : Palette.Ink) { name = "icon" });
            if (!string.IsNullOrEmpty(label))
                b.Add(icon != IconKind.None ? Text(label, "btn__label", "btn__label--after-icon") : Text(label, "btn__label"));
            return b;
        }

        public static Tap IconButton(IconKind icon, Action onClick, params string[] classes)
        {
            var b = Button(null, onClick, icon, classes);
            b.AddToClassList("btn--icon");
            return b;
        }

        static bool OnAccent(string[] classes) => Array.IndexOf(classes, "btn--primary") >= 0;

        public static VisualElement Chip(IconKind icon, string text, Color? iconColor = null)
        {
            var c = Box("chip");
            if (icon != IconKind.None) c.Add(new Icon(icon, iconColor ?? Palette.Accent));
            c.Add(Text(text, "chip__label"));
            return c;
        }

        /// <summary>Choices in a pill; the chosen one is gold. <paramref name="pick"/> gets the index.</summary>
        public static VisualElement Segmented(string[] labels, int selected, Action<int> pick)
        {
            var row = Solid("segmented");
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = Button(labels[i], () => pick(index));
                if (i == selected) b.AddToClassList("btn--on");
                row.Add(b);
            }
            return row;
        }

        /// <summary>A dimmed full-screen layer with a centered card; fades and pops in.</summary>
        public static (VisualElement scrim, VisualElement card) Modal(string cardClass = "card")
        {
            var scrim = Solid("scrim", "scrim--hidden");
            var card = Solid(cardClass, "modal");
            scrim.Add(card);
            scrim.schedule.Execute(() => scrim.RemoveFromClassList("scrim--hidden")).StartingIn(16);
            return (scrim, card);
        }

        public static void SetClass(VisualElement e, string cls, bool on)
        {
            if (on) e.AddToClassList(cls);
            else e.RemoveFromClassList(cls);
        }
    }

    /// <summary>A tappable element: a Clickable gives it :hover and :active like a Button, without the theme's looks.</summary>
    sealed class Tap : VisualElement
    {
        readonly Clickable _clickable;

        /// <summary>Any tappable element was tapped (the soft UI pop, docs/09).</summary>
        public static event Action Pressed;

        public Tap(Action onClick)
        {
            focusable = true;
            pickingMode = PickingMode.Position;
            _clickable = new Clickable(() =>
            {
                Pressed?.Invoke();
                onClick?.Invoke();
            });
            this.AddManipulator(_clickable);
        }

        public event Action clicked
        {
            add => _clickable.clicked += value;
            remove => _clickable.clicked -= value;
        }

        public string text
        {
            get => this.Q<Label>(className: "btn__label")?.text;
            set
            {
                var l = this.Q<Label>(className: "btn__label");
                if (l != null) l.text = value;
            }
        }
    }

    /// <summary>The warm paper palette of the UI (docs/08 "Görsel dil"), matching the tokens in Lumo.uss.</summary>
    static class Palette
    {
        public static readonly Color Ink = Hex(0x5A3A22);
        public static readonly Color Paper = Hex(0xFFF6E3);
        public static readonly Color PaperEdge = Hex(0xE8C99A);
        public static readonly Color Muted = Hex(0xA4855F);
        public static readonly Color Accent = Hex(0xF29C38);
        public static readonly Color Sun = Hex(0xFFD54A);
        public static readonly Color Sky = Hex(0x5BB8E8);
        public static readonly Color Coral = Hex(0xF0705F);
        public static readonly Color Teal = Hex(0x3DB39E);
        public static readonly Color White = Color.white;

        /// <summary>Each island's color, 1-based (docs/09): coral red, harvest orange, sand yellow, forest green, ice blue, cave indigo, tower purple.</summary>
        public static Color Island(int island)
        {
            switch (island)
            {
                case 1: return Hex(0xF0605A);
                case 2: return Hex(0xF59A3C);
                case 3: return Hex(0xF2C12E);
                case 4: return Hex(0x5FB35A);
                case 5: return Hex(0x4D9DE0);
                case 6: return Hex(0x5B6CF0);
                case 7: return Hex(0x9B5DE5);
                default: return Accent;
            }
        }

        /// <summary>A speaker's portrait color, from the speaker key so it stays the same across scenes.</summary>
        public static Color Speaker(string key)
        {
            switch (key)
            {
                case "UI_SPEAKER_LUMO": return Sun;
                case "UI_SPEAKER_TULA":
                case "UI_SPEAKER_TULA_FAR": return Hex(0xFF9FB2);
                case "UI_SPEAKER_KABUK": return Hex(0x6FCFB0);
                case "UI_SPEAKER_SISLI": return Hex(0xB9C0D8);
                case "UI_SPEAKER_TIK": return Island(7);
                case "UI_SPEAKER_FIREFLIES": return Hex(0xD4F06B);
                case "UI_SPEAKER_KISKAC": return Hex(0xEE6A4C);
                default:
                    int h = 0;
                    foreach (char ch in key ?? "") h = h * 31 + ch;
                    return Color.HSVToRGB(Mathf.Abs(h % 360) / 360f, 0.4f, 0.97f);
            }
        }

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
