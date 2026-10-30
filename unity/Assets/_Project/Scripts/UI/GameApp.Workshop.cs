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
    /// <summary>GameApp, part: Atölye, the local level editor.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Atölye (docs/04 "Seviye Editörü"): the player's own puzzles, on this device only, played for fun.

        LevelData _design;
        WorkshopTool _tool = WorkshopTool.Mirror;
        Label _designStatus;
        int _checkVersion;

        static readonly WorkshopTool[] Tools =
        {
            WorkshopTool.Source, WorkshopTool.Lamp, WorkshopTool.Mirror, WorkshopTool.FixedMirror, WorkshopTool.Rotor,
            WorkshopTool.Prism, WorkshopTool.Wall, WorkshopTool.Fog, WorkshopTool.Erase,
        };

        void ShowWorkshopList()
        {
            Clear();
            _view = View.Players;
            var page = Page(T("UI_WORKSHOP_TITLE"), ShowMap);
            page.Add(Ui.Text(T("UI_WORKSHOP_INTRO"), "t-body", "t-center"));
            var row = Ui.Box("row");
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 24f;
            for (int slot = 1; slot <= Workshop.Slots; slot++)
            {
                int s = slot;
                var design = Workshop.Load(Profile, s);
                var card = Ui.Solid("card", "player");
                card.Add(Ui.Text(_loc.Get("UI_WORKSHOP_SLOT", ("number", s)), "t-heading", "t-center"));
                card.Add(Ui.Text(design.Pieces.Count == 0 ? T("UI_WORKSHOP_EMPTY") : _loc.Get("UI_WORKSHOP_PIECES", ("count", design.Pieces.Count)),
                    "t-small", "t-center"));
                card.Add(Ui.Button(T(design.Pieces.Count == 0 ? "UI_WORKSHOP_NEW" : "UI_WORKSHOP_EDIT"), () => ShowWorkshop(s), IconKind.Build,
                    "btn--secondary"));
                row.Add(card);
            }
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.Add(row);
            page.Add(scroll);
        }

        void ShowWorkshop(int slot)
        {
            Clear();
            _view = View.Workshop;
            _design = Workshop.Load(Profile, slot);
            puzzle.Begin(_design, Profile, 0);
            world.SetNight(false);
            _audio.Theme(1);

            _boardSlot = Ui.Box("board-slot");
            _boardSlot.RegisterCallback<GeometryChangedEvent>(_ => FrameBoard());
            _screen.Add(_boardSlot);

            var bar = Ui.Box("topbar");
            bar.Add(Ui.IconButton(IconKind.Back, ShowWorkshopList, "btn--round"));
            bar.Add(Ui.Text(_loc.Get("UI_WORKSHOP_SLOT", ("number", slot)), "t-title", "topbar__title"));
            _designStatus = Ui.Text("", "t-body");
            bar.Add(_designStatus);
            bar.Add(Ui.Button(T("UI_WORKSHOP_CLEAR"), () => ConfirmClearDesign(slot), IconKind.Reset, "btn--paper"));
            bar.Add(Ui.Button(T("UI_WORKSHOP_PLAY"), PlayDesign, IconKind.Play, "btn--primary"));
            _screen.Add(bar);

            var tools = Ui.Box("row", "workshop-tools");
            foreach (var tool in Tools)
            {
                var t = tool;
                tools.Add(Ui.Button(T($"UI_TOOL_{t.ToString().ToUpperInvariant()}"), () =>
                {
                    _tool = t;
                    ShowWorkshop(slot);
                }, t == WorkshopTool.Erase ? IconKind.Close : IconKind.None, t == _tool ? "btn--primary" : "btn--paper", "workshop-tool"));
            }
            _screen.Add(tools);
            CheckDesign();
        }

        void EditCell(int x, int y)
        {
            if (_design == null || !Workshop.Apply(_design, _tool, x, y)) return;
            Workshop.Store(Profile, _design);
            Persist();
            puzzle.Begin(_design, Profile, 0);
            _audio.Tink(1);
            CheckDesign();
        }

        /// <summary>Runs the solver on the design off the main thread and shows what it found.</summary>
        async void CheckDesign()
        {
            if (_designStatus == null) return;
            int version = ++_checkVersion;
            var design = _design;
            _designStatus.text = T("UI_WORKSHOP_CHECKING");
            var copy = new LevelData { Id = design.Id, Island = design.Island, Width = design.Width, Height = design.Height };
            copy.Pieces.AddRange(design.Pieces);
            var (check, par) = await Task.Run(() => Workshop.Check(copy));
            if (version != _checkVersion || _designStatus == null) return;
            design.Par = par;
            _designStatus.text = check == WorkshopCheck.Ok ? _loc.Get("UI_WORKSHOP_OK", ("par", par)) : T($"UI_WORKSHOP_{check.ToString().ToUpperInvariant()}");
        }

        void PlayDesign()
        {
            if (_design == null) return;
            if (_design.Par < 0)
            {
                Toast(T("UI_WORKSHOP_NOT_READY"));
                return;
            }
            var level = new LevelData { Id = _design.Id, Island = 1, Width = _design.Width, Height = _design.Height, Par = _design.Par };
            level.Pieces.AddRange(_design.Pieces);
            StartLevel(level);
        }

        void ConfirmClearDesign(int slot)
        {
            var (_, card) = OpenModal();
            card.Add(Ui.Text(T("UI_WORKSHOP_CLEAR_CONFIRM"), "t-body", "t-center"));
            var row = Ui.Box("row");
            row.style.marginTop = 28f;
            row.style.justifyContent = Justify.Center;
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            row.Add(Ui.Button(T("UI_WORKSHOP_CLEAR"), () =>
            {
                Workshop.Store(Profile, Workshop.Empty(slot));
                Persist();
                ShowWorkshop(slot);
            }, IconKind.Reset, "btn--primary"));
            card.Add(row);
        }
    }
}
