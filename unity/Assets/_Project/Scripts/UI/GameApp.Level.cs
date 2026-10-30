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
    /// <summary>GameApp, part: The level screen, hints and the result card.</summary>
    public sealed partial class GameApp
    {
        // ------------------------------------------------------------------------------------------------------
        // Level: played in 3D on the island's plateau; the HUD frames it.

        void OpenLevel(string id)
        {
            if (!_levels.TryGetValue(id, out var level)) return;
            void Begin() => PlayScene(StoryCatalog.Before(level), () => StartLevel(level));

            // First visit to an island plays its arrival scene before anything else.
            if (Progression.TryParseLevelId(id, out int island, out _))
                PlayScene(StoryCatalog.Arrival(island), Begin);
            else
                Begin();
        }

        string LevelTitle(LevelData level)
        {
            if (Workshop.TryParseId(level.Id, out int design)) return _loc.Get("UI_WORKSHOP_SLOT", ("number", design));
            if (DailyPuzzle.TryParseId(level.Id, out var day)) return DailyDate(day);
            var number = Progression.TryParseLevelId(level.Id, out int island, out int n)
                ? _loc.Get("UI_LEVEL_NUMBER", ("island", island), ("number", n))
                : Progression.TryParseMasterId(level.Id, out island, out n)
                    ? _loc.Get("UI_LEVEL_MASTER_NUMBER", ("island", island), ("number", n))
                    : Progression.TryParseNightId(level.Id, out n)
                        ? _loc.Get("UI_LEVEL_NIGHT_NUMBER", ("number", n))
                        : level.Id;
            return _loc.Has(level.TitleKey) ? _loc.Get("UI_LEVEL_TITLE", ("number", number), ("title", T(level.TitleKey))) : number;
        }

        void StartLevel(LevelData level)
        {
            Clear();
            _view = View.Level;
            puzzle.Begin(level, Profile, _config.Get(ConfigKeys.AutoHintSeconds, ConfigKeys.AutoHintSecondsDefault));
            world.SetNight(Progression.TryParseNightId(level.Id, out _));
            _audio.Theme(level.Island);
            _audio.Whoosh();
            _feedback.UpdateLayers();
            _solvedFor = 0;
            _resultShown = false;
            _idleBubbleShown = false;
            _tutorial = StoryCatalog.Tutorial(_loc, level.Id);

            // Where the board goes: whatever the HUD leaves free. The puzzle camera fits the board into it.
            _boardSlot = Ui.Box("board-slot");
            _boardSlot.RegisterCallback<GeometryChangedEvent>(_ => FrameBoard());
            _screen.Add(_boardSlot);

            var bar = Ui.Box("topbar");
            bar.Add(Ui.IconButton(IconKind.Home, ShowMap, "btn--round"));
            var plaque = Ui.Box("plaque");
            var dot = Ui.Box("island-tag__dot");
            dot.style.backgroundColor = Palette.Island(level.Island);
            plaque.Add(dot);
            var titles = Ui.Box("col");
            titles.Add(Ui.Text(Session.IsDaily ? T("UI_DAILY_TITLE") : T($"UI_ISLAND_{level.Island}"), "plaque__island"));
            titles.Add(Ui.Text(LevelTitle(level), "plaque__title"));
            plaque.Add(titles);
            bar.Add(plaque);
            bar.Add(Ui.Box("grow"));
            _moves = Ui.Text("", "chip__label");
            _time = Ui.Text("", "chip__label");
            if (Session.CountsMoves)
            {
                var m = Ui.Box("chip");
                m.Add(new Icon(IconKind.Undo, Palette.Accent));
                m.Add(_moves);
                bar.Add(m);
            }
            if (Session.IsMaster)
            {
                var t = Ui.Box("chip");
                t.Add(new Icon(IconKind.Clock, Palette.Accent));
                t.Add(_time);
                bar.Add(t);
            }
            _screen.Add(bar);

            _avatar = new LumoArt();
            _avatar.AddToClassList("avatar");
            _screen.Add(_avatar);
            _bubble = Ui.Box("bubble", "bubble--hidden");
            _bubbleText = Ui.Text("", "t-body");
            _bubble.Add(_bubbleText);
            _screen.Add(_bubble);

            var dock = Ui.Box("dock");
            var tools = Ui.Solid("dock__inner");
            tools.Add(Ui.Button(T("UI_LEVEL_UNDO"), puzzle.Undo, IconKind.Undo, "btn--tool"));
            tools.Add(Ui.Button(T("UI_LEVEL_RESET"), puzzle.Reset, IconKind.Reset, "btn--tool"));
            if (level.HasClock) tools.Add(Ui.Button(T("UI_LEVEL_WAIT"), () => puzzle.TryMove(Move.Wait()), IconKind.Clock, "btn--tool"));
            _dimButton = null;
            if (puzzle.DimTarget >= 0)
            {
                _dimButton = Ui.Button(T("UI_INTENSITY_BRIGHT"), puzzle.Dim, IconKind.SunBright, "btn--tool", "btn--light");
                tools.Add(_dimButton);
            }
            _skipButton = Ui.Button(T("UI_LEVEL_SKIP"), AskSkip, IconKind.Skip, "btn--tool");
            _skipButton.style.display = DisplayStyle.None;
            tools.Add(_skipButton);
            dock.Add(tools);
            _screen.Add(dock);

            _hintButton = Ui.Button(T("UI_LEVEL_HINT"), () => Hint(), IconKind.Hint, "btn--tool", "btn--hint", "hint-corner");
            _screen.Add(_hintButton);

            if (_tutorial.HasValue) Bubble(_tutorial.Value.start);
            UpdateHud();
        }

        void LeaveLevel()
        {
            puzzle.End();
            world.SetNight(false);
            _moves = _time = null;
            _bubble = null;
            _bubbleText = null;
            _boardSlot = null;
            _avatar = null;
            _dimButton = null;
        }

        void FrameBoard()
        {
            if (_boardSlot?.panel == null || !puzzle.Active) return;
            cameras.ShowPuzzle(puzzle.BoardBounds, ScreenRect(_boardSlot));
        }

        void Bubble(string key)
        {
            if (_bubble == null) return;
            _bubbleText.text = T(key);
            _bubble.RemoveFromClassList("bubble--hidden");
        }

        void HideBubble() => _bubble?.AddToClassList("bubble--hidden");

        void OnPuzzleChanged()
        {
            _dimButton?.RemoveFromClassList("btn--primary");
            if (!_tutorial.HasValue) HideBubble();
            UpdateHud();
            if (Session != null && Session.Solved)
            {
                Persist();
                if (_tutorial.HasValue) Bubble(_tutorial.Value.success);
                if (_avatar != null) _avatar.Mood = Palette.Sun;
            }
        }

        // What the HUD shows now; UpdateHud runs every frame but only rewrites what changed (no per-frame strings).
        Label _hudFor;
        int _hudMoves, _hudSeconds, _hudHint, _hudDim, _hudSkip;

        void UpdateHud()
        {
            var session = Session;
            if (session == null) return;
            if (_hudFor != _moves)
            {
                _hudFor = _moves;
                _hudMoves = _hudSeconds = _hudHint = _hudDim = _hudSkip = -1;
            }

            if (_moves != null && session.MoveCount != _hudMoves)
            {
                _hudMoves = session.MoveCount;
                _moves.text = _loc.Get("UI_LEVEL_MOVES", ("moves", session.MoveCount), ("par", session.Level.Par));
            }
            int seconds = (int)(session.ElapsedMs / 1000);
            if (_time != null && seconds != _hudSeconds)
            {
                _hudSeconds = seconds;
                _time.text = _loc.Get("UI_LEVEL_TIME", ("time", seconds));
            }

            int hint = session.FreeHintLeft ? 1 : 0;
            if (hint != _hudHint)
            {
                _hudHint = hint;
                _hintButton.text = session.FreeHintLeft ? T("UI_LEVEL_HINT") : _loc.Get("UI_LEVEL_HINT_COST", ("cost", Progression.DustHint));
            }

            if (_dimButton != null)
            {
                var level = SourceState.Intensity(session.Board.GetState(puzzle.DimTarget));
                if ((int)level != _hudDim)
                {
                    _hudDim = (int)level;
                    _dimButton.text = T(level == Intensity.Bright ? "UI_INTENSITY_BRIGHT" : level == Intensity.Soft ? "UI_INTENSITY_SOFT" : "UI_INTENSITY_DIM");
                    _dimButton.Q<Icon>("icon")?.Set(level == Intensity.Bright ? IconKind.SunBright : level == Intensity.Soft ? IconKind.SunSoft : IconKind.Moon, Palette.Ink);
                    if (_avatar != null) _avatar.Mood = level == Intensity.Bright ? Palette.Sun : level == Intensity.Soft ? Palette.Hex(0xFFE9A8) : Palette.Hex(0xBFD4F2);
                }
            }

            // Skips are for stuck players: offered after two hints or three minutes (docs/04 "İlerleme ve kilitler").
            bool stuck = session.HintsUsed >= 2 || session.ElapsedMs >= 180_000;
            int canSkip = stuck && !session.Solved && Progression.CanSkip(Profile, AllIslands, session.Level.Id) ? 1 : 0;
            if (canSkip != _hudSkip)
            {
                _hudSkip = canSkip;
                _skipButton.style.display = canSkip == 1 ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <param name="automatic">Hikâye's own idle hint: it may show the ghost but never plays a move by itself.</param>
        async void Hint(bool automatic = false)
        {
            var session = Session;
            if (session == null || session.Solved) return;
            var access = session.RequestHint();
            if (access == HintAccess.NotEnoughDust)
            {
                Toast(T("UI_LEVEL_NO_DUST"));
                return;
            }
            if (access == HintAccess.Paid) Persist();
            var move = await session.ComputeHint();
            if (session != Session || !move.HasValue) return;

            // Third tier (Hikâye): the step is played for the player, one per tap.
            if (session.HintTier >= 3 && !automatic)
            {
                puzzle.TryMove(move.Value, fromHint: true);
                Bubble("UI_HINT_STEP");
                return;
            }
            puzzle.ShowHint(move.Value, ghost: session.HintTier >= 2);
            if (move.Value.Kind == MoveKind.Dim) _dimButton?.AddToClassList("btn--primary");
            if (session.HintTier >= 2 && move.Value.PieceIndex >= 0)
                Bubble(session.MaxHintTier > 2 ? "UI_HINT_GHOST_MORE" : "UI_HINT_GHOST");
            UpdateHud();
        }

        void AskSkip()
        {
            var (_, card) = OpenModal();
            int left = Progression.SkipsLeft(Profile, Session.Level.Island) - 1;
            card.Add(Ui.Text(_loc.Get("UI_LEVEL_SKIP_CONFIRM", ("left", left)), "t-body", "t-center"));
            var row = Ui.Box("row");
            row.style.marginTop = 28f;
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            row.Add(Ui.Button(T("UI_LEVEL_SKIP"), () =>
            {
                var id = Session.Level.Id;
                if (Progression.Skip(Profile, AllIslands, id)) Persist();
                CloseOverlay();
                GoNext(id);
            }, IconKind.Skip, "btn--primary"));
            card.Add(row);
        }

        void ShowResult()
        {
            _resultShown = true;
            var session = Session;
            var outcome = session.Outcome;
            var level = session.Level;
            var (_, card) = OpenModal("sheet");

            var lumo = new LumoArt { Mood = Palette.Sun, Happy = true };
            lumo.AddToClassList("result__lumo");
            card.Add(lumo);
            card.Add(Ui.Text(T("UI_RESULT_TITLE"), "t-title", "t-accent", "t-center"));
            int earned = session.CountsMoves ? outcome.Stars : 3;
            var stars = new StarsView(earned, 76f);
            stars.AddToClassList("result__stars");
            stars.style.marginTop = stars.style.marginBottom = 20f;
            card.Add(stars);
            RevealStars(stars, earned);

            var chips = Ui.Box("row");
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.justifyContent = Justify.Center;
            if (session.CountsMoves)
                chips.Add(Ui.Chip(IconKind.Check, _loc.Get("UI_RESULT_MOVES", ("moves", session.MoveCount), ("time", session.ElapsedMs / 1000))));
            if (session.IsDaily)
                chips.Add(Ui.Chip(IconKind.SunBright, _loc.Get("UI_DAILY_STREAK", ("days", DailyProgress.Streak(Profile, DateTime.Today)))));
            if (outcome.Spark) chips.Add(Ui.Chip(IconKind.SunBright, T("UI_RESULT_SPARK")));
            if (outcome.DustEarned > 0) chips.Add(Ui.Chip(IconKind.Dust, _loc.Get("UI_RESULT_DUST", ("dust", outcome.DustEarned)), Palette.Sky));
            if (session.IsMaster && outcome.NewBest) chips.Add(Ui.Chip(IconKind.Star, T("UI_RESULT_BEST")));
            foreach (var ach in outcome.NewAchievements)
                chips.Add(Ui.Chip(IconKind.Star, _loc.Get("UI_RESULT_ACHIEVEMENT", ("name", T("UI_" + ach)))));
            card.Add(chips);
            if (session.IsMaster && outcome.ScoreQueued && !ServiceLocator.Get<IConnectivity>().IsOnline)
                card.Add(Ui.Text(T("UI_RESULT_SYNC"), "t-small", "t-center"));

            var row = Ui.Box("row");
            row.style.marginTop = 24f;
            if (session.IsWorkshop)
            {
                row.Add(Ui.Button(T("UI_RESULT_RETRY"), () => StartLevel(level), IconKind.Reset));
                row.Add(Ui.Button(T("UI_WORKSHOP_BACK"), () =>
                {
                    CloseOverlay();
                    Workshop.TryParseId(level.Id, out int design);
                    ShowWorkshop(design);
                }, IconKind.Build, "btn--primary", "btn--big"));
            }
            else if (session.IsDaily)
            {
                // A daily has no next level: back to the map is the main way on.
                row.Add(Ui.Button(T("UI_RESULT_RETRY"), () => StartLevel(level), IconKind.Reset));
                row.Add(Ui.Button(T("UI_RESULT_MAP"), () => AfterLevel(level.Id, ShowMap), IconKind.Map, "btn--primary", "btn--big"));
            }
            else
            {
                row.Add(Ui.Button(T("UI_RESULT_MAP"), () => AfterLevel(level.Id, ShowMap), IconKind.Map));
                row.Add(Ui.Button(T("UI_RESULT_RETRY"), () => StartLevel(level), IconKind.Reset));
                row.Add(Ui.Button(T("UI_RESULT_NEXT"), () => AfterLevel(level.Id, () => GoNext(level.Id)), IconKind.Next, "btn--primary", "btn--big"));
            }
            card.Add(row);
        }

        /// <summary>The earned stars land one after another, each with a rising note (docs/09 "Yıldız").</summary>
        void RevealStars(StarsView stars, int earned)
        {
            bool motion = !_save.Settings.ReducedMotion;
            if (motion) stars.Shown = 0;
            for (int i = 0; i < earned; i++)
            {
                int n = i;
                stars.schedule.Execute(() =>
                {
                    _audio.Star(n);
                    if (!motion) return;
                    stars.Shown = n + 1;
                    stars.AddToClassList("result__stars--bump");
                    stars.schedule.Execute(() => stars.RemoveFromClassList("result__stars--bump")).StartingIn(140);
                }).StartingIn(300 + n * 280);
            }
        }

        /// <summary>An island's last level ends with its OUTRO scene, and its lighthouse lights up.</summary>
        void AfterLevel(string levelId, Action then)
        {
            CloseOverlay();
            RefreshWorld(animate: true);
            PlayScene(StoryCatalog.After(levelId), then);
        }

        void GoNext(string levelId)
        {
            string next = null;
            if (Progression.TryParseLevelId(levelId, out int island, out int number))
            {
                if (number < Progression.LevelsPerIsland) next = Progression.LevelId(island, number + 1);
                else if (island < Progression.IslandCount) next = Progression.LevelId(island + 1, 1);
            }
            else if (Progression.TryParseMasterId(levelId, out island, out number) && number < Progression.MasterLevelsPerIsland)
            {
                next = Progression.MasterLevelId(island, number + 1);
            }
            else if (Progression.TryParseNightId(levelId, out number) && number < Progression.NightLevels)
            {
                next = Progression.NightLevelId(number + 1);
            }

            if (next != null && _levels.ContainsKey(next) && (OpenAll || Progression.IsLevelOpen(Profile, AllIslands, next))) OpenLevel(next);
            else ShowMap();
        }
    }
}
