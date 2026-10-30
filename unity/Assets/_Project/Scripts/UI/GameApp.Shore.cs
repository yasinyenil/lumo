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
    /// <summary>GameApp, part: Lumo'nun Kıyısı and the wardrobe.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Lumo'nun Kıyısı and the wardrobe (docs/12 v2.1): crystal dust buys decorations and costumes, never money.

        int _shoreSlot = -1;

        /// <summary>Marker in ProfileData.SeenScenes: the "night puzzles are open" toast was shown.</summary>
        const string NightNotice = "NOTICE_NIGHT";

        void ShowShore()
        {
            if (world.Shore == null) return;
            Clear();
            _view = View.Shore;
            _shoreSlot = -1;
            LumoArt.Worn = Wardrobe.Worn(Profile);
            cameras.ShowIsland(world.Shore.Center, Free(150f, 0f, 120f));
            MenuMusic();

            var bar = Ui.Box("topbar");
            bar.Add(Ui.IconButton(IconKind.Back, ShowMap, "btn--round"));
            bar.Add(Ui.Text(T("UI_SHORE_TITLE"), "t-title", "topbar__title"));
            bar.Add(Ui.Chip(IconKind.Dust, Profile.Dust.ToString(), Palette.Sky));
            bar.Add(Ui.Button(T("UI_WARDROBE_TITLE"), OpenWardrobe, IconKind.Star, "btn--paper"));
            _screen.Add(bar);
            _screen.Add(Ui.Text(T("UI_SHORE_HINT"), "t-body", "t-center", "shore-hint"));
            RefreshShore();
        }

        void RefreshShore() => world.Shore?.Show(Shore.Layout(Profile), Wardrobe.Worn(Profile), _shoreSlot);

        void OpenShoreSlot(int slot)
        {
            _shoreSlot = slot;
            RefreshShore();
            var (_, card) = OpenModal("sheet");
            card.AddToClassList("picker");
            card.Add(Ui.Text(_loc.Get("UI_SHORE_SPOT", ("number", slot + 1)), "t-title", "t-accent", "t-center"));

            var current = Shore.Layout(Profile)[slot];
            var grid = Ui.Box("picker-grid");
            foreach (var item in Shore.All)
            {
                var info = item;
                string name = T(info.NameKey);
                if (Shore.Owns(Profile, info.Id))
                {
                    bool here = current == info.Id;
                    grid.Add(Ui.Button(name, () => PlaceOnShore(slot, info.Id), here ? IconKind.Check : IconKind.None,
                        here ? "btn--primary" : "btn--paper", "picker-item"));
                }
                else if (info.Source == ShoreSource.Dust)
                {
                    grid.Add(Ui.Button(_loc.Get("UI_SHOP_PRICE", ("name", name), ("price", info.Price)),
                        () => ConfirmBuy(name, info.Price, () => Shore.TryBuy(Profile, info.Id), () => PlaceOnShore(slot, info.Id)),
                        IconKind.Dust, "btn--paper", "picker-item"));
                }
                else
                {
                    var island = T($"UI_ISLAND_{info.Island}");
                    grid.Add(Ui.Button(name, () => Toast(_loc.Get("UI_SHORE_KEEPSAKE_HINT", ("island", island))), IconKind.Lock,
                        "btn--paper", "picker-item", "picker-item--locked"));
                }
            }
            card.Add(grid);

            var row = Ui.Box("row");
            row.style.marginTop = 20f;
            row.style.justifyContent = Justify.Center;
            row.Add(Ui.Button(T("UI_COMMON_CLOSE"), () =>
            {
                CloseOverlay();
                _shoreSlot = -1;
                RefreshShore();
            }));
            if (current != "") row.Add(Ui.Button(T("UI_SHORE_EMPTY"), () => PlaceOnShore(slot, ""), IconKind.Reset));
            card.Add(row);
        }

        void PlaceOnShore(int slot, string id)
        {
            if (Shore.Place(Profile, slot, id)) Persist();
            ShowShore();
            Announce(Achievements.Update(Profile));
        }

        /// <summary>Achievements earned outside a level (shop, shore) appear as a toast; the save keeps them.</summary>
        void Announce(List<string> earned)
        {
            if (earned.Count == 0) return;
            Persist();
            Toast(_loc.Get("UI_RESULT_ACHIEVEMENT", ("name", T(Achievements.Find(earned[earned.Count - 1]).NameKey))));
        }
    }
}
