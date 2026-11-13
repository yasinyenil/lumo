using Lumo.Core;
using Lumo.Game.Explore;
using Lumo.Game.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// ExploreScreen, part: inside a Lantern Room (docs/v3/03 "Fener Odası"). The walking HUD steps aside for the
    /// puzzle's: the way back, the room's name, moves, and undo, reset and hint. Taps that are not on a button go to
    /// the board. When the lamp is lit a card says so and leads back to the island.
    /// </summary>
    public sealed partial class ExploreScreen
    {
        const float SolvedPause = 1.1f;

        [SerializeField] RoomStage rooms;

        VisualElement _room, _roomResult;
        Label _roomMoves;
        float _solvedFor;

        bool InRoom => rooms != null && rooms.Active;

        public void SetupRooms(RoomStage stage) => rooms = stage;

        void ListenToRooms()
        {
            if (rooms == null) return;
            rooms.Entered += OnRoomEntered;
            rooms.Left += OnRoomLeft;
            if (rooms.Puzzle != null) rooms.Puzzle.Notice += OnPuzzleNotice;
        }

        void ForgetRooms()
        {
            if (rooms == null) return;
            rooms.Entered -= OnRoomEntered;
            rooms.Left -= OnRoomLeft;
            if (rooms.Puzzle != null) rooms.Puzzle.Notice -= OnPuzzleNotice;
        }

        void OnPuzzleNotice(string key) => Notice(null, T(key));

        void OnRoomEntered()
        {
            _walk.style.display = DisplayStyle.None;
            _solvedFor = 0f;
            _room = Ui.Box("screen");

            var bar = Ui.Box("topbar");
            bar.Add(Ui.IconButton(IconKind.Back, rooms.Leave, "btn--round"));
            var plaque = Ui.Box("plaque");
            var names = Ui.Box("col");
            names.Add(Ui.Text(T("UI_EXPLORE_ROOM"), "plaque__island"));
            names.Add(Ui.Text(_loc.Has(rooms.Level.TitleKey) ? T(rooms.Level.TitleKey) : rooms.Level.Id, "plaque__title"));
            plaque.Add(names);
            bar.Add(plaque);
            bar.Add(Ui.Box("grow"));
            _roomMoves = Ui.Text("", "chip__label");
            var moves = Ui.Box("chip");
            moves.Add(_roomMoves);
            bar.Add(moves);
            _room.Add(bar);

            var dock = Ui.Box("dock");
            var inner = Ui.Solid("dock__inner");
            inner.Add(Ui.Button(T("UI_LEVEL_UNDO"), () => rooms.Puzzle.Undo(), IconKind.Undo, "btn--tool"));
            inner.Add(Ui.Button(T("UI_LEVEL_RESET"), () => rooms.Puzzle.Reset(), IconKind.Reset, "btn--tool"));
            inner.Add(Ui.Button(T("UI_LEVEL_HINT"), RoomHint, IconKind.Hint, "btn--tool", "btn--hint"));
            dock.Add(inner);
            _room.Add(dock);

            // Under the notice and the speech bubble, over nothing else: the walking HUD is hidden.
            _root.Insert(_root.IndexOf(_walk) + 1, _room);
        }

        void OnRoomLeft()
        {
            _room?.RemoveFromHierarchy();
            _roomResult?.RemoveFromHierarchy();
            _room = _roomResult = null;
            _walk.style.display = DisplayStyle.Flex;
        }

        /// <summary>One frame inside a room: the clock, the board's taps, the moves, and the result once solved.</summary>
        void UpdateRoom()
        {
            var puzzle = rooms.Puzzle;
            var session = puzzle.Session;
            if (session == null) return;
            if (_roomResult == null) session.Tick(Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f));

            var pointer = Pointer.current;
            if (pointer != null && _roomResult == null)
            {
                var screen = pointer.position.ReadValue();
                if (pointer.press.wasPressedThisFrame && !OverUi(screen)) puzzle.Press(screen);
                if (pointer.press.wasReleasedThisFrame) puzzle.Release(screen);
            }

            _roomMoves.text = _loc.Get("UI_LEVEL_MOVES", ("moves", session.MoveCount), ("par", rooms.Level.Par));

            if (session.Solved && _roomResult == null && (_solvedFor += Time.unscaledDeltaTime) >= SolvedPause) ShowRoomResult();
        }

        bool OverUi(Vector2 screen)
        {
            var panel = _root.panel;
            var at = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            return panel.Pick(at) != null;
        }

        void ShowRoomResult()
        {
            var (scrim, card) = Ui.Modal("card");
            _roomResult = scrim;
            var prize = Ui.Box("craft__prize");
            prize.Add(new Glyph(Glyph.Room));
            card.Add(prize);
            card.Add(Ui.Text(T("UI_RESULT_TITLE"), "t-title", "t-center"));
            card.Add(Ui.Button(T("UI_EXPLORE_ROOM_BACK"), rooms.Leave, IconKind.Check, "btn--primary", "btn--big"));
            _root.Add(scrim);
        }

        /// <summary>The level's hint ladder (docs/04): glow, then the ghost of the right move, then the move is made.</summary>
        async void RoomHint()
        {
            var puzzle = rooms.Puzzle;
            var session = puzzle.Session;
            if (session == null || session.Solved) return;
            if (session.RequestHint() == HintAccess.NotEnoughDust) return;
            var move = await session.ComputeHint();
            if (this == null || session != puzzle.Session || !move.HasValue) return;

            if (session.HintTier >= 3)
            {
                puzzle.TryMove(move.Value, fromHint: true);
                Notice(null, T("UI_HINT_STEP"));
                return;
            }
            puzzle.ShowHint(move.Value, ghost: session.HintTier >= 2);
            if (session.HintTier >= 2) Notice(null, T("UI_HINT_GHOST_MORE"));
        }
    }
}
