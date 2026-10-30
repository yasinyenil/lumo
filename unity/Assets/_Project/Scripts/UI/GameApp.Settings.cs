using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Lumo.Core;
using Lumo.Game.Flow;
using Lumo.Game.Fx;
using Lumo.Game.World;
using Lumo.Services;
using Lumo.Services.Offline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using PlayMode = Lumo.Core.PlayMode;

namespace Lumo.UI
{
    /// <summary>GameApp, part: Settings and the parent gate.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Settings and parent gate

        void ShowSettings()
        {
            Clear();
            _view = View.Settings;
            Action back = _save.Profiles.Count > 0 ? (Action)ShowMap : ShowTitle;
            var page = Page(T("UI_SETTINGS_TITLE"), back);
            var s = _save.Settings;

            var body = Ui.Box("row");
            body.style.justifyContent = Justify.Center;
            body.style.flexGrow = 1f;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.width = 1400f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var card = Ui.Solid("sheet");
            scroll.Add(card);
            body.Add(scroll);
            page.Add(body);

            void Changed()
            {
                Persist();
                ApplySettings();
                ShowSettings();
            }

            VisualElement OnOff(bool value, Action<bool> set) =>
                Ui.Segmented(new[] { T("UI_SETTINGS_OFF"), T("UI_SETTINGS_ON") }, value ? 1 : 0, i =>
                {
                    set(i == 1);
                    Changed();
                });

            void Row(string titleKey, string detail, VisualElement control)
            {
                var row = Ui.Box("setting");
                var text = Ui.Box("col", "setting__text");
                text.Add(Ui.Text(T(titleKey), "t-heading"));
                if (detail != null) text.Add(Ui.Text(detail, "t-small"));
                row.Add(text);
                row.Add(control);
                card.Add(row);
            }

            Row("UI_SETTINGS_LANGUAGE", null, Ui.Segmented(new[] { T("UI_SETTINGS_LANG_TR"), T("UI_SETTINGS_LANG_EN") },
                s.Language == LocTable.English ? 1 : 0, i =>
                {
                    s.Language = i == 1 ? LocTable.English : LocTable.Turkish;
                    Changed();
                }));

            if (_save.Profiles.Count > 0)
            {
                var modes = new[] { PlayMode.Explore, PlayMode.Adventure, PlayMode.Master };
                var detail = T(Profile.Mode == PlayMode.Master ? "UI_MODE_MASTER_DESC" : Profile.Mode == PlayMode.Adventure ? "UI_MODE_ADVENTURE_DESC" : "UI_MODE_EXPLORE_DESC");
                Row("UI_SETTINGS_MODE", detail, Ui.Segmented(Array.ConvertAll(modes, ModeName), Array.IndexOf(modes, Profile.Mode), i =>
                {
                    Profile.Mode = modes[i];
                    Changed();
                }));
            }

            Row("UI_SETTINGS_TEXT", null, Ui.Segmented(new[] { T("UI_TEXT_NORMAL"), T("UI_TEXT_LARGE"), T("UI_TEXT_XLARGE") },
                Mathf.Clamp(s.TextScale, 0, 2), i =>
                {
                    s.TextScale = i;
                    Changed();
                }));

            Row("UI_SETTINGS_SOUND", null, OnOff(s.Sound, on => s.Sound = on));
            Row("UI_SETTINGS_MUSIC", null, OnOff(s.Music, on => s.Music = on));
            Row("UI_SETTINGS_HAPTICS", T("UI_SETTINGS_HAPTICS_DESC"), OnOff(s.Haptics, on => s.Haptics = on));

            Row("UI_SETTINGS_COLOR", T("UI_SETTINGS_COLOR_DESC"), Ui.Segmented(
                new[] { T("UI_COLOR_NONE"), T("UI_COLOR_PROTAN"), T("UI_COLOR_DEUTAN"), T("UI_COLOR_TRITAN") },
                Mathf.Clamp(s.ColorVision, 0, 3), i =>
                {
                    s.ColorVision = i;
                    Changed();
                }));

            Row("UI_SETTINGS_MOTION", T("UI_SETTINGS_MOTION_DESC"), Ui.Segmented(new[] { T("UI_SETTINGS_OFF"), T("UI_SETTINGS_ON") },
                s.ReducedMotion ? 1 : 0, i =>
                {
                    s.ReducedMotion = i == 1;
                    Changed();
                }));

            // Changing the age band is a grown-up decision (docs/10).
            if (_save.Profiles.Count > 0)
                Row("UI_SETTINGS_AGE", T("UI_SETTINGS_AGE_DESC"), Ui.Button(T("UI_GATE_TITLE"), () => RequireParent(() => ShowAgeGate(band =>
                {
                    Profile.AgeBand = band;
                    Persist();
                    ShowSettings();
                }, ShowSettings)), IconKind.Lock));
        }

        /// <summary>Runs <paramref name="then"/> after a grown-up answers the multiplication (docs/08 "Ebeveyn kapısı").</summary>
        void RequireParent(Action then)
        {
            var gate = new ParentalGate(_rng);
            var (_, card) = OpenModal("sheet");
            card.Add(Ui.Text(T("UI_GATE_TITLE"), "t-title", "t-accent"));
            var question = Ui.Text(_loc.Get("UI_GATE_QUESTION", ("a", T(gate.KeyA)), ("b", T(gate.KeyB))), "t-body", "t-center");
            question.style.marginTop = 12f;
            card.Add(question);
            var entered = Ui.Text("", "entered");
            card.Add(entered);

            var keypad = Ui.Box("keypad");
            foreach (int d in gate.Keypad)
            {
                int digit = d;
                keypad.Add(Ui.Button(digit.ToString(), () =>
                {
                    gate.Press(digit);
                    entered.text = gate.Entered;
                    if (gate.Entered.Length < 2) return;
                    if (gate.IsCorrect)
                    {
                        CloseOverlay();
                        then();
                    }
                    else
                    {
                        gate.Clear();
                        entered.text = "";
                    }
                }));
            }
            card.Add(keypad);
            var row = Ui.Box("row");
            row.Add(Ui.Button(T("UI_GATE_CLEAR"), () => { gate.Clear(); entered.text = ""; }, IconKind.Back, "btn--ghost"));
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay, IconKind.Close));
            card.Add(row);
        }
    }
}
