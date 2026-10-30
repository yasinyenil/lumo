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
    /// <summary>GameApp, part: The map: islands, tags, the island sheet and its level grid.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Map: the seven 3D islands; a paper tag floats over each one. Tapping an island flies to it and opens its levels.

        void ShowMap()
        {
            Clear();
            _view = View.Map;
            _islands = MapModel.Build(Profile, AllIslands, id => _levels.ContainsKey(id), OpenAll);
            cameras.ShowOverview(world.Extent(), Free(150f, 0f, 120f));
            MenuMusic();

            var bar = Ui.Box("topbar");
            var who = Ui.Button(Nicknames.Display(_loc, Profile.Nickname), ShowPlayers, IconKind.Players, "btn--paper");
            bar.Add(who);
            LumoArt.Worn = Wardrobe.Worn(Profile);
            if (world.Shore != null) bar.Add(Ui.Button(T("UI_SHORE_TITLE"), ShowShore, IconKind.Home, "btn--paper"));
            bar.Add(Ui.Button(T("UI_WARDROBE_TITLE"), OpenWardrobe, IconKind.Star, "btn--paper"));
            bar.Add(Ui.Button(T("UI_ALBUM_TITLE"), OpenAlbum, IconKind.Check, "btn--paper"));
            bar.Add(Ui.Button(T("UI_WORKSHOP_TITLE"), ShowWorkshopList, IconKind.Build, "btn--paper"));
            bar.Add(Ui.Box("grow"));
            bar.Add(Ui.Chip(IconKind.Star, Progression.TotalStars(Profile).ToString()));
            bar.Add(Ui.Chip(IconKind.Dust, Profile.Dust.ToString(), Palette.Sky));
            bar.Add(Ui.IconButton(IconKind.Settings, ShowSettings, "btn--round"));
            _screen.Add(bar);
            _mapBar = bar;

            foreach (var island in _islands)
            {
                var info = island;
                var tag = new Tap(() => OnIsland(info));
                tag.AddToClassList("island-tag");
                if (!info.Open) tag.AddToClassList("island-tag--locked");
                var dot = Ui.Box("island-tag__dot");
                dot.style.backgroundColor = Palette.Island(info.Island);
                tag.Add(dot);
                var col = Ui.Box("col");
                col.Add(Ui.Text(T($"UI_ISLAND_{info.Island}"), "island-tag__name"));
                int solved = info.Levels.FindAll(n => n.State == NodeState.Solved).Count;
                if (info.Open)
                {
                    var progress = Ui.Box("progress");
                    var fill = Ui.Box("progress__fill");
                    fill.style.width = Length.Percent(info.Levels.Count == 0 ? 0f : 100f * solved / info.Levels.Count);
                    fill.style.backgroundColor = Palette.Island(info.Island);
                    progress.Add(fill);
                    col.Add(progress);
                }
                else col.Add(Ui.Text(T("UI_COMMON_LOCKED"), "island-tag__meta"));
                tag.Add(col);
                if (!info.Open) tag.Add(new Icon(IconKind.Lock, Palette.Muted));
                _screen.Add(tag);
                _tags.Add((info.Island, tag));
            }

            var next = MapModel.NextLevel(_islands);
            if (next != null)
            {
                var play = Ui.Button(T("UI_MAP_PLAY"), () => OpenLevel(next), IconKind.Play, "btn--primary", "btn--big", "map-play");
                _screen.Add(play);
            }

            // The night opens with the finale: say so once (the island sheet of island 6 shows the levels).
            if (Progression.NightOpen(Profile) && Profile.SeenScenes.Add(NightNotice))
            {
                Persist();
                Toast(T("UI_MAP_NIGHT_OPEN"));
            }

            if (DailyProgress.IsUnlocked(Profile))
            {
                int streak = DailyProgress.Streak(Profile, DateTime.Today);
                bool done = DailyProgress.IsDone(Profile, DateTime.Today);
                var label = streak > 0 ? _loc.Get("UI_DAILY_BUTTON_STREAK", ("days", streak)) : T("UI_DAILY_TITLE");
                _screen.Add(Ui.Button(label, OpenDaily, done ? IconKind.Check : IconKind.SunBright,
                    done ? "btn--paper" : "btn--primary", "map-daily"));
                DailyLevel(); // made in the background while the player looks at the map
            }
        }

        Matrix4x4 _tagsView;
        (int, int, bool, float) _tagsKey;

        /// <summary>Keeps each island's tag above its island as the camera moves.</summary>
        void PlaceTags()
        {
            if (_tags.Count == 0 || _root.panel == null) return;
            var cam = cameras.Camera;
            if (cam == null) return;
            // Only when the view changed: the camera moved, the screen resized, the sheet opened or a tag got its size.
            var view = cam.projectionMatrix * cam.worldToCameraMatrix;
            var key = (Screen.width, Screen.height, _sheet != null, _tags[_tags.Count - 1].tag.layout.width);
            if (view == _tagsView && key == _tagsKey) return;
            _tagsView = view;
            _tagsKey = key;
            foreach (var (island, tag) in _tags)
            {
                var p = world.IslandCenter(island) + Vector3.up * 7.5f;
                var sp = cam.WorldToScreenPoint(p);
                bool visible = sp.z > 0f && _sheet == null;
                tag.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible) continue;
                var panelPos = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(sp.x, Screen.height - sp.y));
                var local = _screen.WorldToLocal(panelPos);
                tag.style.left = local.x - tag.layout.width * 0.5f;
                tag.style.top = local.y - tag.layout.height;
            }
        }

        void OnIsland(IslandInfo island)
        {
            if (!island.Open)
            {
                Toast(island.Lock == IslandLock.Purchase ? T("UI_MAP_LOCK_PURCHASE")
                    : island.Lock == IslandLock.Stars ? _loc.Get("UI_MAP_LOCK_STARS", ("stars", island.StarsNeeded))
                    : T("UI_MAP_LOCK_PREVIOUS"));
                return;
            }
            OpenIslandSheet(island);
        }

        void OpenIslandSheet(IslandInfo island)
        {
            _sheet?.RemoveFromHierarchy();
            cameras.ShowIsland(world.IslandCenter(island.Island), Free(150f, 1040f, 40f));

            // A clear layer behind the sheet: tapping the sea closes it.
            var catcher = Ui.Solid("screen");
            catcher.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target != catcher) return;
                CloseIslandSheet();
            });

            var sheet = Ui.Solid("sheet", "island-sheet", "island-sheet--hidden");
            var header = Ui.Box("row");
            var dot = Ui.Box("island-tag__dot");
            dot.style.backgroundColor = Palette.Island(island.Island);
            header.Add(dot);
            header.Add(Ui.Text(T($"UI_ISLAND_{island.Island}"), "t-title", "grow"));
            header.Add(Ui.Chip(IconKind.Star, island.Stars.ToString()));
            header.Add(Ui.IconButton(IconKind.Close, CloseIslandSheet, "btn--round"));
            sheet.Add(header);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sheet.Add(scroll);
            scroll.Add(LevelGrid(island.Levels, ""));

            if (island.Master.Exists(n => n.State != NodeState.Locked))
            {
                var m = Ui.Text(T("UI_MAP_MASTER"), "t-heading", "t-accent");
                m.style.marginTop = 24f;
                scroll.Add(m);
                scroll.Add(LevelGrid(island.Master, "M"));
            }

            // Gece Bulmacaları on Sisli's island, after the finale (docs/04).
            if (island.Night.Count > 0 && Progression.NightOpen(Profile))
            {
                var night = Ui.Text(T("UI_MAP_NIGHT"), "t-heading", "t-accent");
                night.style.marginTop = 24f;
                scroll.Add(night);
                scroll.Add(LevelGrid(island.Night, ""));
            }

            catcher.Add(sheet);
            _screen.Add(catcher);
            _sheet = catcher;
            sheet.schedule.Execute(() => sheet.RemoveFromClassList("island-sheet--hidden")).StartingIn(16);
        }

        void CloseIslandSheet()
        {
            _sheet?.RemoveFromHierarchy();
            _sheet = null;
            cameras.ShowOverview(world.Extent(), Free(150f, 0f, 120f));
        }

        /// <param name="prefix">Before the node number: "M" for Master levels, nothing otherwise.</param>
        VisualElement LevelGrid(List<LevelNode> nodes, string prefix)
        {
            var grid = Ui.Box("level-grid");
            bool showStars = Profile.Mode != PlayMode.Explore;
            foreach (var node in nodes)
            {
                var id = node.Id;
                var n = new Tap(() => OpenLevel(id));
                n.AddToClassList("node");
                n.AddToClassList(node.State == NodeState.Solved ? "node--solved" : node.State == NodeState.Skipped ? "node--skipped"
                    : node.State == NodeState.Open ? "node--open" : "node--locked");
                n.SetEnabled(node.State != NodeState.Locked);
                if (node.State == NodeState.Locked) n.Add(new Icon(IconKind.Lock, Palette.Muted));
                else n.Add(Ui.Text(prefix + node.Number, "node__number"));
                if (node.State == NodeState.Solved)
                {
                    var stars = new StarsView(showStars ? node.Stars : 3, 24f);
                    stars.AddToClassList("node__stars");
                    n.Add(stars);
                }
                grid.Add(n);
            }
            return grid;
        }
    }
}
