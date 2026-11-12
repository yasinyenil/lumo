using System.Collections.Generic;
using Lumo.Core.Explore;
using Lumo.Game.Flow;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// ExploreScreen, part: the workshop table (docs/v3/03 "Atölye"). Recipe cards on the left, the table's slots in
    /// the middle, the bag along the bottom; then one big button per step, then what came out. While it is open the
    /// walking input is blocked, and these elements take the taps.
    /// </summary>
    public sealed partial class ExploreScreen
    {
        CraftSession _craft;
        VisualElement _craftScrim, _craftCard;
        readonly List<WorldChange> _craftChanges = new List<WorldChange>();

        bool WorkshopOpen => _craft != null;

        void OpenWorkshop()
        {
            if (WorkshopOpen || director == null || director.State == null) return;
            _craft = new CraftSession(director.Island, director.State);
            if (input != null) input.Blocked = true;
            (_craftScrim, _craftCard) = Ui.Modal("card");
            _craftCard.AddToClassList("craft");
            _root.Add(_craftScrim);
            RenderWorkshop();
        }

        void CloseWorkshop()
        {
            if (!WorkshopOpen) return;
            _craft = null;
            _craftScrim.RemoveFromHierarchy();
            _craftScrim = _craftCard = null;
            if (input != null) input.Blocked = false;
        }

        void RenderWorkshop()
        {
            _craftCard.Clear();
            var head = Ui.Box("row", "craft__head");
            head.Add(Ui.Text(T("UI_CRAFT_TITLE"), "t-title", "grow"));
            head.Add(Ui.IconButton(IconKind.Close, CloseWorkshop, "btn--round"));
            _craftCard.Add(head);

            switch (_craft.Phase)
            {
                case CraftPhase.Choose: RenderChoose(); break;
                case CraftPhase.Steps: RenderStep(); break;
                default: RenderMade(); break;
            }
        }

        // ---------------------------------------------------------------------------------------------------- Choose

        void RenderChoose()
        {
            var body = Ui.Box("row", "craft__body");

            // Recipe cards: a picture sum. Tapping one lays its ingredients out, when the bag has them.
            var cards = Ui.Box("craft__cards");
            cards.Add(Ui.Text(T("UI_CRAFT_RECIPES"), "t-heading"));
            var recipes = _craft.Cards();
            if (recipes.Count == 0) cards.Add(Ui.Text(T("UI_CRAFT_NO_RECIPES"), "t-small"));
            foreach (var recipe in recipes)
            {
                var r = recipe;
                var card = new Tap(() =>
                {
                    if (_craft.Fill(r)) RenderWorkshop();
                });
                card.AddToClassList("craft__recipe");
                card.SetEnabled(_craft.CanFill(r));
                var sum = Ui.Box("row");
                for (int i = 0; i < r.Inputs.Count; i++)
                {
                    if (i > 0) sum.Add(Ui.Text("+", "craft__sign"));
                    sum.Add(new Glyph(r.Inputs[i]));
                }
                sum.Add(Ui.Text("=", "craft__sign"));
                sum.Add(new Glyph(r.Output));
                card.Add(sum);
                card.Add(Ui.Text(T(ExploreGuide.ItemKey(r.Output)), "craft__recipe-name"));
                cards.Add(card);
            }
            body.Add(cards);

            // The table: four places, filled from the left. Tapping a filled one takes the thing back.
            var table = Ui.Box("craft__table");
            var slots = Ui.Box("row");
            for (int i = 0; i < Crafting.MaxInputs; i++)
            {
                int index = i;
                bool filled = i < _craft.Slots.Count;
                var slot = new Tap(() =>
                {
                    if (_craft.RemoveAt(index)) RenderWorkshop();
                });
                slot.AddToClassList("craft__slot");
                if (filled)
                {
                    slot.AddToClassList("craft__slot--filled");
                    slot.Add(new Glyph(_craft.Slots[i]));
                }
                else slot.pickingMode = PickingMode.Ignore;
                slots.Add(slot);
            }
            table.Add(slots);
            table.Add(Ui.Text(T(_craft.CanStart ? "UI_CRAFT_READY" : "UI_EXPLORE_NOTE_TABLE"), "t-body", "t-center", "craft__hint"));
            var mix = Ui.Button(T("UI_EXPLORE_USE_MIX"), () =>
            {
                if (_craft.Start()) RenderWorkshop();
            }, IconKind.None, "btn--primary", "btn--big");
            mix.SetEnabled(_craft.CanStart);
            table.Add(mix);
            body.Add(table);
            _craftCard.Add(body);

            // The bag: what is left of each thing after what lies on the table.
            var bag = Ui.Box("row", "craft__bag");
            var carried = director.State.Bag();
            if (carried.Count == 0) bag.Add(Ui.Text(T("UI_CRAFT_BAG_EMPTY"), "t-body", "t-muted"));
            foreach (var pair in carried)
            {
                string item = pair.Key;
                int left = _craft.Left(item);
                var tile = new Tap(() =>
                {
                    if (_craft.Add(item)) RenderWorkshop();
                });
                tile.AddToClassList("craft__tile");
                tile.SetEnabled(left > 0 && _craft.Slots.Count < Crafting.MaxInputs);
                tile.Add(new Glyph(item));
                tile.Add(Ui.Text(T(ExploreGuide.ItemKey(item)), "craft__tile-name"));
                tile.Add(Ui.Text(left.ToString(), "craft__count"));
                bag.Add(tile);
            }
            _craftCard.Add(bag);
        }

        // ---------------------------------------------------------------------------------------------------- Steps

        void RenderStep()
        {
            string step = _craft.CurrentStep;
            var body = Ui.Box("craft__step");
            body.Add(Ui.Text(_loc.Get("UI_CRAFT_STEP_OF", ("n", _craft.Step + 1), ("of", _craft.Steps.Count)), "t-small"));
            body.Add(Ui.Text(T(ExploreGuide.StepKey(step)), "t-title"));

            var button = new Tap(() =>
            {
                _craftChanges.Clear();
                _craft.Tap(_craftChanges);
                RenderWorkshop();
                // After the panel shows the result: the world behind catches up (gate, quest marker, bag).
                if (_craft != null && _craft.Phase == CraftPhase.Done) director.Publish(_craftChanges);
            });
            button.AddToClassList("craft__go");
            button.Add(new Glyph(Glyph.Step(step)));
            body.Add(button);

            var pips = Ui.Box("row");
            for (int i = 0; i < CraftSession.TapsPerStep; i++)
            {
                var pip = Ui.Box("craft__pip");
                if (i < _craft.Taps) pip.AddToClassList("craft__pip--on");
                pips.Add(pip);
            }
            body.Add(pips);
            body.Add(Ui.Text(T("UI_CRAFT_TAP"), "t-body", "t-muted"));
            _craftCard.Add(body);
        }

        // ---------------------------------------------------------------------------------------------------- Made

        void RenderMade()
        {
            bool odd = ExploreGuide.IsOddMix(_craft.Made);
            var body = Ui.Box("craft__step");
            var prize = Ui.Box("craft__prize");
            prize.Add(new Glyph(_craft.Made));
            body.Add(prize);
            body.Add(Ui.Text(odd ? T("UI_EXPLORE_NOTE_ODD") : _loc.Get("UI_EXPLORE_NOTE_MADE", ("item", T(ExploreGuide.ItemKey(_craft.Made)))), "t-title", "t-center"));
            if (odd) body.Add(Ui.Text(T("UI_CRAFT_ODD_ALBUM"), "t-body", "t-muted", "t-center"));
            var row = Ui.Box("row");
            row.Add(Ui.Button(T("UI_CRAFT_AGAIN"), () =>
            {
                _craft.Again();
                RenderWorkshop();
            }));
            row.Add(Ui.Button(T("UI_COMMON_OK"), CloseWorkshop, IconKind.Check, "btn--primary"));
            body.Add(row);
            _craftCard.Add(body);
        }
    }
}
