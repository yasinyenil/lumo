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
    /// <summary>GameApp, part: The sticker album.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Sticker album (docs/04 "Başarımlar"): every achievement, earned ones in color, the rest with their goal.

        void OpenAlbum()
        {
            var (_, card) = OpenModal("sheet");
            card.AddToClassList("picker");
            var header = Ui.Box("row");
            header.Add(Ui.Text(T("UI_ALBUM_TITLE"), "t-title", "t-accent", "grow"));
            header.Add(Ui.Chip(IconKind.Star, _loc.Get("UI_ALBUM_COUNT", ("done", Achievements.EarnedCount(Profile)), ("total", Achievements.All.Length))));
            header.Add(Ui.IconButton(IconKind.Close, CloseOverlay, "btn--round"));
            card.Add(header);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexShrink = 1f;
            var grid = Ui.Box("picker-grid");
            foreach (var a in Achievements.All)
            {
                bool earned = Profile.Achievements.Contains(a.Id);
                var cell = Ui.Box("sticker");
                if (earned) cell.AddToClassList("sticker--earned");
                var badge = Ui.Box("sticker__badge");
                badge.style.backgroundColor = earned ? StickerColor(a.Group) : Palette.WithAlpha(Palette.Muted, 0.35f);
                badge.Add(new Icon(earned ? StickerIcon(a.Group) : IconKind.Lock, Palette.White));
                cell.Add(badge);
                cell.Add(Ui.Text(T(a.NameKey), "t-heading", "t-center"));
                cell.Add(Ui.Text(T(a.DescriptionKey), "t-small", "t-center"));
                grid.Add(cell);
            }
            scroll.Add(grid);
            card.Add(scroll);
        }

        static IconKind StickerIcon(AchievementGroup group) =>
            group == AchievementGroup.Story ? IconKind.SunBright
            : group == AchievementGroup.Stars ? IconKind.Star
            : group == AchievementGroup.Master ? IconKind.Clock
            : group == AchievementGroup.Daily ? IconKind.SunSoft
            : IconKind.Dust;

        static Color StickerColor(AchievementGroup group) =>
            group == AchievementGroup.Story ? Palette.Hex(0xF29C38)
            : group == AchievementGroup.Stars ? Palette.Hex(0xF5C04A)
            : group == AchievementGroup.Master ? Palette.Hex(0x9B7FD4)
            : group == AchievementGroup.Daily ? Palette.Hex(0x3DB39E)
            : Palette.Hex(0x5FA8E8);

        void OpenWardrobe()
        {
            var (_, card) = OpenModal("sheet");
            card.AddToClassList("picker");
            var header = Ui.Box("row");
            header.Add(Ui.Text(T("UI_WARDROBE_TITLE"), "t-title", "t-accent", "grow"));
            header.Add(Ui.Chip(IconKind.Dust, Profile.Dust.ToString(), Palette.Sky));
            header.Add(Ui.IconButton(IconKind.Close, CloseOverlay, "btn--round"));
            card.Add(header);

            var worn = Wardrobe.Worn(Profile);
            var grid = Ui.Box("picker-grid");
            foreach (var costume in Wardrobe.Shown(Profile))
            {
                var c = costume;
                string name = T(c.NameKey);
                var cell = Ui.Box("costume");
                var art = new LumoArt { Costume = c.Id, Happy = c.Id == worn };
                art.AddToClassList("costume__art");
                cell.Add(art);
                cell.Add(Ui.Text(name, "t-heading", "t-center"));
                if (c.Id == worn) cell.Add(Ui.Button(T("UI_WARDROBE_WORN"), null, IconKind.Check, "btn--primary"));
                else if (Wardrobe.Owns(Profile, c.Id)) cell.Add(Ui.Button(T("UI_WARDROBE_WEAR"), () => WearCostume(c.Id)));
                else cell.Add(Ui.Button(c.Price.ToString(), () => ConfirmBuy(name, c.Price, () => Wardrobe.TryBuy(Profile, c.Id), () => WearCostume(c.Id)),
                    IconKind.Dust, "btn--paper"));
                grid.Add(cell);
            }
            card.Add(grid);
        }

        void WearCostume(string id)
        {
            if (Wardrobe.Wear(Profile, id)) Persist();
            LumoArt.Worn = Wardrobe.Worn(Profile);
            // Rebuild the screen behind (dust chip, the shore's Lumo), then show the wardrobe again.
            if (_view == View.Shore) ShowShore();
            else ShowMap();
            OpenWardrobe();
            Announce(Achievements.Update(Profile));
        }

        /// <summary>Spending dust always asks first: a child's mis-tap must not empty the jar (docs/10).</summary>
        void ConfirmBuy(string name, int price, Func<BuyResult> buy, Action then)
        {
            if (Profile.Dust < price)
            {
                Toast(T("UI_LEVEL_NO_DUST"));
                return;
            }
            var (_, card) = OpenModal();
            card.Add(Ui.Text(_loc.Get("UI_SHOP_CONFIRM", ("name", name), ("price", price)), "t-body", "t-center"));
            var row = Ui.Box("row");
            row.style.marginTop = 28f;
            row.style.justifyContent = Justify.Center;
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            row.Add(Ui.Button(T("UI_SHOP_BUY"), () =>
            {
                var result = buy();
                if (result == BuyResult.Bought || result == BuyResult.AlreadyOwned)
                {
                    Persist();
                    CloseOverlay();
                    then();
                }
                else
                {
                    CloseOverlay();
                    Toast(T("UI_LEVEL_NO_DUST"));
                }
            }, IconKind.Dust, "btn--primary"));
            card.Add(row);
        }
    }
}
