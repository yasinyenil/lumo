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
    /// <summary>GameApp, part: Title, age gate and players.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Title

        void ShowTitle()
        {
            Clear();
            _view = View.Title;
            LumoArt.Worn = Wardrobe.Worn(Profile);
            cameras.ShowOverview(world.Extent(), Free(0f, 0f, 380f), drift: true);
            MenuMusic();

            var column = Ui.Box("screen", "title");
            var card = Ui.Box("title__card");
            var lumo = new LumoArt();
            lumo.AddToClassList("title__lumo");
            card.Add(lumo);
            card.Add(Ui.Text(T("UI_TITLE_GAME"), "t-display"));
            card.Add(Ui.Text(T("UI_TITLE_SUB"), "t-title", "t-accent", "t-center"));
            column.Add(card);
            column.Add(Ui.Button(T("UI_TITLE_PLAY"), () =>
            {
                if (_save.Profiles.Count == 0) ShowAgeGate(StartNewProfile, null);
                else ShowMap();
            }, IconKind.Play, "btn--primary", "btn--big"));
            _screen.Add(column);

            if (_save.Profiles.Count > 0)
            {
                var corner = Ui.Box("corner", "row");
                corner.Add(Ui.IconButton(IconKind.Players, ShowPlayers, "btn--round"));
                corner.Add(Ui.IconButton(IconKind.Settings, ShowSettings, "btn--round"));
                _screen.Add(corner);
            }
        }

        // ------------------------------------------------------------------------------------------------------
        // Age gate and players (docs/10: only the band is kept, never the year; no year is preselected)

        void ShowAgeGate(Action<AgeBand> done, Action back)
        {
            Clear();
            _view = View.AgeGate;
            int now = DateTime.UtcNow.Year;
            int consentAge = _config.Get(ConfigKeys.ConsentAge, ConfigKeys.ConsentAgeDefault);

            var page = Ui.Solid("screen", "page", "center");
            var sheet = Ui.Solid("sheet");
            sheet.style.width = 1240f;
            sheet.style.alignItems = Align.Center;
            page.Add(sheet);
            _screen.Add(page);

            var header = Ui.Box("row");
            header.style.alignSelf = Align.Stretch;
            var title = Ui.Text(T("UI_AGE_TITLE"), "t-title", "grow");
            header.Add(title);
            if (back != null) header.Add(Ui.IconButton(IconKind.Close, back, "btn--round"));
            sheet.Add(header);

            var grid = Ui.Box("pick-grid");
            sheet.Add(grid);

            void Decades()
            {
                grid.Clear();
                title.text = T("UI_AGE_TITLE");
                for (int decade = now / 10 * 10; decade >= now - 100; decade -= 10)
                {
                    int from = decade;
                    grid.Add(Ui.Button(_loc.Get("UI_AGE_RANGE", ("from", from), ("to", Math.Min(from + 9, now))), () => Years(from)));
                }
            }

            void Years(int decade)
            {
                grid.Clear();
                title.text = T("UI_AGE_PICK_YEAR");
                for (int year = decade; year <= Math.Min(decade + 9, now); year++)
                {
                    int y = year;
                    grid.Add(Ui.Button(y.ToString(), () => done(AgeGate.FromBirthYear(y, now, consentAge))));
                }
                grid.Add(Ui.Button(T("UI_COMMON_BACK"), Decades, IconKind.Back, "btn--ghost"));
            }

            Decades();
        }

        void StartNewProfile(AgeBand band)
        {
            if (Profiles.Create(_save, band, _rng) == null)
            {
                ShowPlayers();
                return;
            }
            Persist();
            RefreshWorld(animate: false);
            ShowMap();
        }

        void ShowPlayers()
        {
            Clear();
            _view = View.Players;
            var page = Page(T("UI_PROFILE_TITLE"), ShowMap);

            var row = Ui.Box("row");
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 40f;
            // Saves from before the limit may hold more players than fit: they scroll instead of running off screen.
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.Add(row);

            foreach (var p in _save.Profiles)
            {
                var profile = p;
                bool active = p == Profile;
                var card = Ui.Solid("card", "player");
                if (active) card.AddToClassList("player--active");
                var name = Nicknames.Display(_loc, p.Nickname);
                card.Add(Portrait.For(null, name));
                card.Add(Ui.Text(name, "t-heading", "t-center"));
                card.Add(Ui.Chip(IconKind.None, ModeName(p.Mode)));
                card.Add(Ui.Button(T("UI_PROFILE_PLAY"), () =>
                {
                    _save.ActiveProfileId = profile.Id;
                    Persist();
                    RefreshWorld(animate: false);
                    ShowMap();
                }, IconKind.Play, active ? "btn--primary" : "btn--secondary"));
                if (active)
                    card.Add(Ui.Button(T("UI_PROFILE_REROLL"), () =>
                    {
                        Profile.Nickname = Nicknames.Generate(_rng);
                        Persist();
                        ShowPlayers();
                    }, IconKind.Reset, "btn--ghost"));
                row.Add(card);
            }

            if (Profiles.CanAdd(_save))
            {
                var add = Ui.Solid("card", "player", "center");
                add.Add(Ui.Button(T("UI_PROFILE_ADD"), () => ShowAgeGate(StartNewProfile, ShowPlayers), IconKind.Players));
                row.Add(add);
            }
            page.Add(scroll);
            if (!Profiles.CanAdd(_save))
                page.Add(Ui.Text(_loc.Get("UI_PROFILE_FULL", ("max", Profiles.Max)), "t-small", "t-center", "players-full"));
        }

        string ModeName(PlayMode mode) =>
            T(mode == PlayMode.Master ? "UI_MODE_MASTER" : mode == PlayMode.Adventure ? "UI_MODE_ADVENTURE" : "UI_MODE_EXPLORE");
    }
}
