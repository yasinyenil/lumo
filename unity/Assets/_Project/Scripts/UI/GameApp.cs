using System;
using System.Collections.Generic;
using Lumo.Core;
using Lumo.Game;
using Lumo.Game.Flow;
using Lumo.Services;
using Lumo.Services.Offline;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using PlayMode = Lumo.Core.PlayMode;

namespace Lumo.UI
{
    /// <summary>
    /// The Faz 2 game: age gate → players → map → story scenes → level → result, plus settings and the parent gate
    /// (docs/08 "Ekran akışı"). Screens are built in code with UI Toolkit; rules live in Lumo.Core and Lumo.Game.Flow,
    /// this class only wires them to the screen. Works fully offline: services are the Offline implementations.
    /// Build the scene with Lumo → Game → Create Game Scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameApp : MonoBehaviour
    {
        [SerializeField] TextAsset[] levels = new TextAsset[0];
        [SerializeField] TextAsset[] tables = new TextAsset[0];

        [Header("Developer (Editor and development builds only)")]
        [Tooltip("Acts as if the \"Tüm Adalar\" purchase were made, so islands 3-7 open.")]
        [SerializeField] bool devAllIslands;
        [Tooltip("Opens every level and island regardless of progress, stars or purchase.")]
        [SerializeField] bool devOpenAllLevels;

        // Panel units at the 1080×1920 reference that the HUD keeps free above and below the board.
        const float TopBand = 210f;
        const float BottomBand = 330f;
        const float ReferenceHeight = 1920f;
        const int SolvedPauseMs = 1200;

        enum View { None, Map, Players, Level, Settings }

        readonly Dictionary<string, LevelData> _levels = new Dictionary<string, LevelData>();
        readonly System.Random _rng = new System.Random();

        UIDocument _doc;
        VisualElement _root;
        VisualElement _screen;
        VisualElement _overlay;
        Label _toast;
        float _toastUntil;

        ISaveService _saveService;
        IRemoteConfig _config;
        SaveData _save;
        LocTable _loc;
        BoardView _board;
        View _view;

        // Level state
        LevelSession _session;
        Label _hud;
        Label _bubble;
        Button _hintButton;
        Button _skipButton;
        int _hintPiece = -1;
        int _selected = -1;
        int _solvedFor;
        bool _resultShown;
        bool _idleBubbleShown;
        (string start, string idle, string success)? _tutorial;
        int _screenW;
        int _screenH;

        ProfileData Profile => _save.ActiveProfile;

        // Developer switches never apply to a release build.
        static bool DevAllowed => Application.isEditor || Debug.isDebugBuild;
        bool AllIslands => _save.AllIslands || (DevAllowed && (devAllIslands || devOpenAllLevels));
        bool OpenAll => DevAllowed && devOpenAllLevels;

        Exception _startupError;

        void Awake()
        {
            try
            {
                Init();
            }
            catch (Exception e)
            {
                _startupError = e;
                Debug.LogException(e);
            }
        }

        void Init()
        {
            _doc = GetComponent<UIDocument>();

            _loc = LocTable.Parse(Array.ConvertAll(tables, t => t.text));
            foreach (var asset in levels)
            {
                try
                {
                    var level = LevelJson.Parse(asset.text);
                    _levels[level.Id] = level;
                }
                catch (LevelFormatException e)
                {
                    Debug.LogError($"[Lumo] {asset.name}: {e.Message}");
                }
            }

            // Offline first (CLAUDE.md rule 3): Firebase implementations replace these in Faz 3.
            _saveService = new FileSaveService(Application.persistentDataPath);
            _config = new DefaultRemoteConfig();
            ServiceLocator.Register(_saveService);
            ServiceLocator.Register<IConnectivity>(new OfflineConnectivity());
            ServiceLocator.Register(_config);
            ServiceLocator.Register<ILeaderboardService>(new OfflineLeaderboardService());
            ServiceLocator.Register<IAnalytics>(new GatedAnalytics(new NoOpAnalytics(), () => _save?.ActiveProfile, () => false));

            _save = _saveService.Load();
            _board = new BoardView(Camera.main);
        }

        // The UI is built in Start, after every component (UIDocument included) is enabled.
        void Start()
        {
            if (_startupError != null) return;
            try
            {
                BuildRoot();
                Debug.Log($"[Lumo] Started: {_levels.Count} levels, {_save.Profiles.Count} players, language {_loc.Language}.");
            }
            catch (Exception e)
            {
                _startupError = e;
                Debug.LogException(e);
            }
        }

        // Shows a startup failure on screen as well as in the Console, so a broken scene is never just black.
        void OnGUI()
        {
            if (_startupError == null) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true };
            style.normal.textColor = new Color(1f, 0.6f, 0.6f);
            GUI.Label(new Rect(20, 20, Screen.width - 40, Screen.height - 40), "[Lumo] " + _startupError, style);
        }

        void BuildRoot()
        {
            if (_doc.panelSettings == null)
                throw new InvalidOperationException("UIDocument has no Panel Settings. Run Lumo > Game > Create Game Scene again.");
            if (_doc.panelSettings.themeStyleSheet == null)
                Debug.LogWarning("[Lumo] Panel Settings has no theme; text uses the built-in font only.");

            _root = _doc.rootVisualElement ?? throw new InvalidOperationException("UIDocument has no root element.");
            // Text gets Unity's built-in font directly, so it shows even if the theme cannot be resolved.
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) _root.style.unityFontDefinition = FontDefinition.FromFont(font);
            _root.style.position = Position.Absolute;
            _root.style.left = _root.style.right = _root.style.top = _root.style.bottom = 0f;
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1f;
            ApplySettings();

            _screen = Ui.Box();
            _screen.style.flexGrow = 1f;
            _root.Add(_screen);

            _toast = Ui.Label("", 0.9f, Ui.Text);
            _toast.style.position = Position.Absolute;
            _toast.style.top = 240f;
            _toast.style.left = 60f;
            _toast.style.right = 60f;
            _toast.style.unityTextAlign = TextAnchor.MiddleCenter;
            _toast.style.backgroundColor = Ui.Panel;
            Ui.SetRadius(_toast, 24f);
            Ui.SetPadding(_toast, 20f);
            _toast.style.display = DisplayStyle.None;
            _root.Add(_toast);

            if (_save.Profiles.Count == 0) ShowAgeGate(band => StartNewProfile(band));
            else ShowMap();
        }

        /// <summary>Developer helper: right-click the component → Reset Save, then press Play for a first launch.</summary>
        [ContextMenu("Reset Save (developer)")]
        void ResetSave()
        {
            foreach (var name in new[] { FileSaveService.FileName, FileSaveService.BackupName })
            {
                var path = System.IO.Path.Combine(Application.persistentDataPath, name);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            Debug.Log("[Lumo] Save deleted: " + Application.persistentDataPath);
        }

        // ------------------------------------------------------------------------------------------------------
        // Common

        void Persist() => _saveService.Save(_save);

        string T(string key) => _loc.Get(key);

        void ApplySettings()
        {
            _loc.Language = _save.Settings.Language == LocTable.English ? LocTable.English : LocTable.Turkish;
            Ui.FontBase = 40f * (1f + 0.25f * Mathf.Clamp(_save.Settings.TextScale, 0, 2));
            _root.style.fontSize = Ui.FontBase;
        }

        void Clear()
        {
            _screen.Clear();
            CloseOverlay();
            if (_view == View.Level) LeaveLevel();
            _view = View.None;
        }

        VisualElement OpenOverlay(float dim = 0.55f)
        {
            CloseOverlay();
            _overlay = Ui.Overlay(dim);
            _root.Add(_overlay);
            return _overlay;
        }

        void CloseOverlay()
        {
            _overlay?.RemoveFromHierarchy();
            _overlay = null;
        }

        void Toast(string key)
        {
            _toast.text = T(key);
            _toast.style.display = DisplayStyle.Flex;
            _toastUntil = Time.unscaledTime + 2.5f;
        }

        VisualElement ScrollPage(string titleKey, Action back)
        {
            var page = Ui.Box();
            page.style.flexGrow = 1f;
            page.style.backgroundColor = Ui.Sea;
            page.pickingMode = PickingMode.Position;
            Ui.SetPadding(page, 40f);

            var header = Ui.Box(FlexDirection.Row);
            header.style.alignItems = Align.Center;
            header.style.marginBottom = 24f;
            if (back != null) header.Add(Ui.Button(T("UI_COMMON_BACK"), back));
            var title = Ui.Label(T(titleKey), 1.4f, Ui.Accent, bold: true);
            title.style.marginLeft = 16f;
            header.Add(title);
            page.Add(header);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            page.Add(scroll);
            _screen.Add(page);
            return scroll.contentContainer;
        }

        // ------------------------------------------------------------------------------------------------------
        // Age gate and players (docs/10: only the band is kept, never the year)

        void ShowAgeGate(Action<AgeBand> done)
        {
            Clear();
            var list = ScrollPage("UI_AGE_TITLE", _save.Profiles.Count > 0 ? (Action)ShowPlayers : null);
            int now = DateTime.UtcNow.Year;
            int consentAge = _config.Get(ConfigKeys.ConsentAge, ConfigKeys.ConsentAgeDefault);

            // No preselected year and no hint (docs/10): a plain grid of years, newest first.
            var grid = Ui.Box(FlexDirection.Row, passThrough: false);
            grid.style.flexWrap = Wrap.Wrap;
            for (int year = now - 3; year >= now - 100; year--)
            {
                int y = year;
                var b = Ui.Button(y.ToString(), () => done(AgeGate.FromBirthYear(y, now, consentAge)));
                b.style.width = 220f;
                grid.Add(b);
            }
            list.Add(grid);
        }

        void StartNewProfile(AgeBand band)
        {
            Profiles.Create(_save, band, _rng);
            Persist();
            ShowMap();
        }

        void ShowPlayers()
        {
            Clear();
            _view = View.Players;
            var list = ScrollPage("UI_PROFILE_TITLE", ShowMap);

            foreach (var p in _save.Profiles)
            {
                var card = Ui.Card(FlexDirection.Row);
                card.style.alignItems = Align.Center;
                var name = Ui.Label(Nicknames.Display(_loc, p.Nickname), 1.1f, p == Profile ? Ui.Accent : Ui.Text, bold: true);
                name.style.flexGrow = 1f;
                card.Add(name);
                card.Add(Ui.Label(T(p.Mode == PlayMode.Master ? "UI_MODE_MASTER" : "UI_MODE_EXPLORE"), 0.8f, Ui.TextDim));
                var profile = p;
                card.Add(Ui.Button(T("UI_PROFILE_PLAY"), () =>
                {
                    _save.ActiveProfileId = profile.Id;
                    Persist();
                    ShowMap();
                }, primary: p == Profile));
                list.Add(card);
            }

            var actions = Ui.Box(FlexDirection.Row);
            actions.style.flexWrap = Wrap.Wrap;
            actions.Add(Ui.Button(T("UI_PROFILE_ADD"), () => ShowAgeGate(StartNewProfile)));
            actions.Add(Ui.Button(T("UI_PROFILE_REROLL"), () =>
            {
                Profile.Nickname = Nicknames.Generate(_rng);
                Persist();
                ShowPlayers();
            }));
            list.Add(actions);
        }

        // ------------------------------------------------------------------------------------------------------
        // Map

        void ShowMap()
        {
            Clear();
            _view = View.Map;
            var islands = MapModel.Build(Profile, AllIslands, id => _levels.ContainsKey(id), OpenAll);
            var list = ScrollPage("UI_MAP_TITLE", null);

            var top = Ui.Card(FlexDirection.Row);
            top.style.alignItems = Align.Center;
            top.style.flexWrap = Wrap.Wrap;
            var who = Ui.Label(Nicknames.Display(_loc, Profile.Nickname), 1f, Ui.Accent, bold: true);
            who.style.flexGrow = 1f;
            top.Add(who);
            top.Add(Ui.Label(_loc.Get("UI_MAP_STARS", ("stars", Progression.TotalStars(Profile))), 0.85f));
            var dust = Ui.Label(_loc.Get("UI_MAP_DUST", ("dust", Profile.Dust)), 0.85f);
            dust.style.marginLeft = 24f;
            top.Add(dust);
            list.Add(top);

            var actions = Ui.Box(FlexDirection.Row);
            actions.style.flexWrap = Wrap.Wrap;
            var next = MapModel.NextLevel(islands);
            if (next != null) actions.Add(Ui.Button(T("UI_MAP_PLAY"), () => OpenLevel(next), primary: true));
            actions.Add(Ui.Button(T("UI_MAP_PLAYERS"), ShowPlayers));
            actions.Add(Ui.Button(T("UI_MAP_SETTINGS"), ShowSettings));
            list.Add(actions);

            foreach (var island in islands) list.Add(IslandCard(island));
        }

        VisualElement IslandCard(IslandInfo island)
        {
            var card = Ui.Card();
            card.style.marginTop = 16f;
            var header = Ui.Box(FlexDirection.Row);
            header.style.alignItems = Align.Center;
            var name = Ui.Label(T($"UI_ISLAND_{island.Island}"), 1.15f, island.Open ? Ui.Accent : Ui.TextDim, bold: true);
            name.style.flexGrow = 1f;
            header.Add(name);
            if (island.Open) header.Add(Ui.Label(_loc.Get("UI_MAP_STARS", ("stars", island.Stars)), 0.8f, Ui.TextDim));
            card.Add(header);

            if (!island.Open)
            {
                string reason = island.Lock == IslandLock.Purchase ? T("UI_MAP_LOCK_PURCHASE")
                    : island.Lock == IslandLock.Stars ? _loc.Get("UI_MAP_LOCK_STARS", ("stars", island.StarsNeeded))
                    : T("UI_MAP_LOCK_PREVIOUS");
                card.Add(Ui.Label(reason, 0.85f, Ui.TextDim));
                return card;
            }

            card.Add(LevelGrid(island, island.Levels, master: false));
            bool anyMasterOpen = island.Master.Exists(n => n.State != NodeState.Locked);
            if (anyMasterOpen)
            {
                var m = Ui.Label(T("UI_MAP_MASTER"), 0.9f, Ui.Accent);
                m.style.marginTop = 16f;
                card.Add(m);
                card.Add(LevelGrid(island, island.Master, master: true));
            }
            return card;
        }

        VisualElement LevelGrid(IslandInfo island, List<LevelNode> nodes, bool master)
        {
            var grid = Ui.Box(FlexDirection.Row, passThrough: false);
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.marginTop = 12f;
            foreach (var node in nodes)
            {
                var id = node.Id;
                var cell = Ui.Box();
                cell.style.alignItems = Align.Center;
                cell.style.width = 180f;
                var label = _loc.Get(master ? "UI_LEVEL_MASTER_NUMBER" : "UI_LEVEL_NUMBER", ("island", island.Island), ("number", node.Number));
                var b = Ui.Button(label, () => OpenLevel(id), primary: node.State == NodeState.Open);
                b.style.width = 160f;
                b.style.minWidth = 160f;
                b.SetEnabled(node.State != NodeState.Locked);
                if (node.State == NodeState.Locked) b.style.backgroundColor = Ui.Locked;
                if (node.State == NodeState.Solved) b.style.backgroundColor = Ui.Solved;
                if (node.State == NodeState.Skipped) Ui.SetBorder(b, 4f, Ui.Accent);
                cell.Add(b);
                if (node.State == NodeState.Solved) cell.Add(Ui.Stars(Profile.Mode == PlayMode.Master ? node.Stars : 3, 18f));
                grid.Add(cell);
            }
            return grid;
        }

        // ------------------------------------------------------------------------------------------------------
        // Story scenes

        /// <summary>Plays a scene once per profile, then continues; with nothing to play, continues at once.</summary>
        void PlayScene(string scene, Action then)
        {
            var lines = StoryCatalog.Unseen(_loc, Profile, scene);
            if (lines.Count == 0)
            {
                then();
                return;
            }

            var queue = new DialogueQueue(scene, lines);
            var overlay = OpenOverlay(0.6f);
            overlay.style.justifyContent = Justify.FlexEnd;

            var panel = Ui.Card();
            var speaker = Ui.Label("", 1f, Ui.Accent, bold: true);
            var text = Ui.Label("", 1.1f);
            text.style.minHeight = 160f;
            text.style.marginTop = 12f;
            var hint = Ui.Label(T("UI_COMMON_TAP"), 0.75f, Ui.TextDim);
            hint.style.marginTop = 12f;
            panel.Add(speaker);
            panel.Add(text);
            panel.Add(hint);
            overlay.Add(panel);

            var skip = Ui.Button(T("UI_COMMON_SKIP"), null);
            skip.style.position = Position.Absolute;
            skip.style.top = 60f;
            skip.style.right = 40f;
            overlay.Add(skip);

            void Finish()
            {
                Profile.SeenScenes.Add(scene);
                Persist();
                CloseOverlay();
                then();
            }

            void Show()
            {
                speaker.text = T(_loc.SpeakerOf(queue.Current));
                text.text = T(queue.Current);
            }

            skip.clicked += Finish;
            overlay.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target == skip) return;
                if (queue.Next()) Show();
                else Finish();
            });
            Show();
        }

        // ------------------------------------------------------------------------------------------------------
        // Level

        void OpenLevel(string id)
        {
            if (!_levels.TryGetValue(id, out var level)) return;
            void Start() => PlayScene(StoryCatalog.Before(level), () => StartLevel(level));

            // First visit to an island plays its arrival scene before anything else.
            if (Progression.TryParseLevelId(id, out int island, out _))
                PlayScene(StoryCatalog.Arrival(island), Start);
            else
                Start();
        }

        void StartLevel(LevelData level)
        {
            Clear();
            _view = View.Level;
            _session = new LevelSession(level, Profile, _config.Get(ConfigKeys.AutoHintSeconds, ConfigKeys.AutoHintSecondsDefault));
            _hintPiece = _selected = -1;
            _solvedFor = 0;
            _resultShown = false;
            _idleBubbleShown = false;
            _tutorial = StoryCatalog.Tutorial(_loc, level.Id);
            _board.Show(_session.Board);

            var layout = Ui.Box();
            layout.style.flexGrow = 1f;
            layout.style.justifyContent = Justify.SpaceBetween;

            var top = Ui.Box(FlexDirection.Row, passThrough: false);
            top.style.height = TopBand;
            top.style.alignItems = Align.Center;
            top.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            Ui.SetPadding(top, 24f);
            top.Add(Ui.Button(T("UI_COMMON_BACK"), ShowMap));
            var title = Progression.TryParseLevelId(level.Id, out int island, out int number)
                ? _loc.Get("UI_LEVEL_NUMBER", ("island", island), ("number", number))
                : Progression.TryParseMasterId(level.Id, out island, out number)
                    ? _loc.Get("UI_LEVEL_MASTER_NUMBER", ("island", island), ("number", number))
                    : level.Id;
            if (_loc.Has(level.TitleKey)) title = _loc.Get("UI_LEVEL_TITLE", ("number", title), ("title", T(level.TitleKey)));
            var titleLabel = Ui.Label(title, 1.1f, Ui.Accent, bold: true);
            titleLabel.style.marginLeft = 16f;
            top.Add(titleLabel);
            _hud = Ui.Label("", 0.85f, Ui.Text);
            _hud.style.flexGrow = 1f;
            _hud.style.unityTextAlign = TextAnchor.MiddleRight;
            top.Add(_hud);
            layout.Add(top);

            var middle = Ui.Box();
            middle.style.flexGrow = 1f;
            _bubble = Ui.Label("", 1f);
            _bubble.style.backgroundColor = Ui.Panel;
            _bubble.style.marginLeft = _bubble.style.marginRight = 40f;
            _bubble.style.marginTop = 16f;
            Ui.SetRadius(_bubble, 24f);
            Ui.SetPadding(_bubble, 24f);
            _bubble.style.display = DisplayStyle.None;
            middle.Add(_bubble);
            layout.Add(middle);

            var bottom = Ui.Box(FlexDirection.Row, passThrough: false);
            bottom.style.minHeight = BottomBand;
            bottom.style.flexWrap = Wrap.Wrap;
            bottom.style.justifyContent = Justify.Center;
            bottom.style.alignContent = Align.Center;
            bottom.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            Ui.SetPadding(bottom, 16f);
            bottom.Add(Ui.Button(T("UI_LEVEL_UNDO"), () => { if (_session.Undo()) Changed(); }));
            _hintButton = Ui.Button(T("UI_LEVEL_HINT"), Hint, primary: true);
            bottom.Add(_hintButton);
            bottom.Add(Ui.Button(T("UI_LEVEL_RESET"), () => { _session.Reset(); Changed(); }));
            if (level.HasClock) bottom.Add(Ui.Button(T("UI_LEVEL_WAIT"), () => TryMove(Move.Wait())));
            _skipButton = Ui.Button(T("UI_LEVEL_SKIP"), AskSkip);
            _skipButton.style.display = DisplayStyle.None;
            bottom.Add(_skipButton);
            layout.Add(bottom);

            _screen.Add(layout);
            if (_tutorial.HasValue) Bubble(_tutorial.Value.start);
            UpdateHud();
            FitBoard();
        }

        void LeaveLevel()
        {
            _board.Clear();
            _session = null;
            _hud = null;
            _bubble = null;
        }

        void FitBoard()
        {
            float scale = Screen.height / ReferenceHeight;
            _board.Fit(TopBand * scale, BottomBand * scale);
            _board.Refresh(_hintPiece, _selected, 0f);
        }

        void Bubble(string key)
        {
            if (_bubble == null) return;
            _bubble.text = T(key);
            _bubble.style.display = DisplayStyle.Flex;
        }

        void Changed()
        {
            _hintPiece = -1;
            _selected = -1;
            if (_bubble != null && !_tutorial.HasValue) _bubble.style.display = DisplayStyle.None;
            UpdateHud();
            _board.Refresh(_hintPiece, _selected, 0f);
        }

        void UpdateHud()
        {
            if (_hud == null || _session == null) return;
            if (_session.IsMaster)
            {
                var par = _session.Level.Par;
                _hud.text = _loc.Get("UI_LEVEL_MOVES", ("moves", _session.MoveCount), ("par", par)) + "   " +
                            _loc.Get("UI_LEVEL_TIME", ("time", _session.ElapsedMs / 1000));
            }
            else
            {
                _hud.text = "";
            }

            _hintButton.text = _session.FreeHintLeft ? T("UI_LEVEL_HINT") : _loc.Get("UI_LEVEL_HINT_COST", ("cost", Progression.DustHint));

            // Skips are for stuck players: offered after two hints or three minutes (docs/04 "İlerleme ve kilitler").
            bool stuck = _session.HintsUsed >= 2 || _session.ElapsedMs >= 180_000;
            bool canSkip = stuck && !_session.Solved && Progression.CanSkip(Profile, AllIslands, _session.Level.Id);
            _skipButton.style.display = canSkip ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void TryMove(Move move)
        {
            if (_session == null || !_session.TryMove(move)) return;
            Changed();
            if (_session.Solved)
            {
                Persist();
                if (_tutorial.HasValue) Bubble(_tutorial.Value.success);
            }
        }

        async void Hint()
        {
            if (_session == null || _session.Solved) return;
            var access = _session.RequestHint();
            if (access == HintAccess.NotEnoughDust)
            {
                Toast("UI_LEVEL_NO_DUST");
                return;
            }
            if (access == HintAccess.Paid) Persist();
            var session = _session;
            var move = await session.ComputeHint();
            if (session != _session || !move.HasValue) return;
            _hintPiece = move.Value.PieceIndex;
            UpdateHud();
        }

        void AskSkip()
        {
            var overlay = OpenOverlay();
            var card = Ui.Card();
            int left = Progression.SkipsLeft(Profile, _session.Level.Island) - 1;
            card.Add(Ui.Label(_loc.Get("UI_LEVEL_SKIP_CONFIRM", ("left", left)), 1f));
            var row = Ui.Box(FlexDirection.Row);
            row.style.marginTop = 24f;
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            row.Add(Ui.Button(T("UI_LEVEL_SKIP"), () =>
            {
                var id = _session.Level.Id;
                if (Progression.Skip(Profile, AllIslands, id)) Persist();
                CloseOverlay();
                GoNext(id);
            }, primary: true));
            card.Add(row);
            overlay.Add(card);
        }

        void HandleBoardTap(Vector2 screen)
        {
            if (_session == null || _session.Solved || _overlay != null) return;
            bool inside = _board.ScreenToCell(screen, out int x, out int y);
            var board = _session.Board;
            int piece = inside ? board.PieceAt(x, y) : -1;

            // Ice picked up: a tap anywhere gives the direction to push it.
            if (_selected >= 0 && board.Level.Pieces[_selected].CanSlide && piece != _selected)
            {
                var (ix, iy) = board.PositionOf(_selected);
                if (!inside) return;
                int dx = x - ix, dy = y - iy;
                if (dx == 0 && dy == 0) return;
                var dir = Mathf.Abs(dx) >= Mathf.Abs(dy) ? (dx > 0 ? Dir.E : Dir.W) : (dy > 0 ? Dir.N : Dir.S);
                TryMove(Move.Slide(_selected, dir));
                return;
            }

            // Glass, portal or ice: tap to pick up ("seç + hedef hücreye dokun", docs/08 motor accessibility).
            if (piece >= 0 && (board.Level.Pieces[piece].CanCarry || board.Level.Pieces[piece].CanSlide))
            {
                _selected = _selected == piece ? -1 : piece;
                if (_selected >= 0) Bubble(board.Level.Pieces[piece].CanSlide ? "UI_LEVEL_PUSH" : "UI_LEVEL_CARRY");
                _board.Refresh(_hintPiece, _selected, 0f);
                return;
            }

            if (_selected >= 0)
            {
                if (inside) TryMove(Move.Place(_selected, y * board.Width + x));
                return;
            }

            if (piece >= 0) TryMove(Move.Rotate(piece));
        }

        void ShowResult()
        {
            _resultShown = true;
            var outcome = _session.Outcome;
            var level = _session.Level;
            var overlay = OpenOverlay(0.45f);
            var card = Ui.Card();
            card.style.alignItems = Align.Center;

            card.Add(Ui.Label(T("UI_RESULT_TITLE"), 1.4f, Ui.Accent, bold: true));
            var stars = Ui.Stars(_session.IsMaster ? outcome.Stars : 3, 44f);
            stars.style.marginTop = stars.style.marginBottom = 24f;
            card.Add(stars);
            if (_session.IsMaster)
            {
                card.Add(Ui.Label(_loc.Get("UI_RESULT_MOVES", ("moves", _session.MoveCount), ("time", _session.ElapsedMs / 1000))));
                if (outcome.NewBest) card.Add(Ui.Label(T("UI_RESULT_BEST"), 1f, Ui.Accent));
                if (outcome.ScoreQueued && !ServiceLocator.Get<IConnectivity>().IsOnline)
                    card.Add(Ui.Label(T("UI_RESULT_SYNC"), 0.8f, Ui.TextDim));
            }
            if (outcome.DustEarned > 0) card.Add(Ui.Label(_loc.Get("UI_RESULT_DUST", ("dust", outcome.DustEarned))));
            foreach (var ach in outcome.NewAchievements)
                card.Add(Ui.Label(_loc.Get("UI_RESULT_ACHIEVEMENT", ("name", T("UI_" + ach))), 0.9f, Ui.Accent));

            var row = Ui.Box(FlexDirection.Row);
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 24f;
            row.Add(Ui.Button(T("UI_RESULT_MAP"), () => AfterLevel(level.Id, ShowMap)));
            row.Add(Ui.Button(T("UI_RESULT_RETRY"), () => StartLevel(level)));
            row.Add(Ui.Button(T("UI_RESULT_NEXT"), () => AfterLevel(level.Id, () => GoNext(level.Id)), primary: true));
            card.Add(row);
            overlay.Add(card);
        }

        /// <summary>An island's last level ends with its OUTRO scene.</summary>
        void AfterLevel(string levelId, Action then)
        {
            CloseOverlay();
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

            if (next != null && _levels.ContainsKey(next) && (OpenAll || Progression.IsLevelOpen(Profile, AllIslands, next))) OpenLevel(next);
            else ShowMap();
        }

        // ------------------------------------------------------------------------------------------------------
        // Settings and parent gate

        void ShowSettings()
        {
            Clear();
            _view = View.Settings;
            var list = ScrollPage("UI_SETTINGS_TITLE", ShowMap);
            var s = _save.Settings;

            void Row(string labelKey, string valueKey, Action change)
            {
                var card = Ui.Card(FlexDirection.Row);
                card.style.alignItems = Align.Center;
                var l = Ui.Label(T(labelKey), 1f);
                l.style.flexGrow = 1f;
                card.Add(l);
                card.Add(Ui.Button(T(valueKey), () =>
                {
                    change();
                    Persist();
                    ApplySettings();
                    ShowSettings();
                }, primary: true));
                list.Add(card);
            }

            Row("UI_SETTINGS_LANGUAGE", s.Language == LocTable.English ? "UI_SETTINGS_LANG_EN" : "UI_SETTINGS_LANG_TR",
                () => s.Language = s.Language == LocTable.English ? LocTable.Turkish : LocTable.English);
            Row("UI_SETTINGS_MODE", Profile.Mode == PlayMode.Master ? "UI_MODE_MASTER" : "UI_MODE_EXPLORE",
                () => Profile.Mode = Profile.Mode == PlayMode.Master ? PlayMode.Explore : PlayMode.Master);
            Row("UI_SETTINGS_TEXT", s.TextScale == 2 ? "UI_TEXT_XLARGE" : s.TextScale == 1 ? "UI_TEXT_LARGE" : "UI_TEXT_NORMAL",
                () => s.TextScale = (s.TextScale + 1) % 3);
            Row("UI_SETTINGS_MOTION", s.ReducedMotion ? "UI_SETTINGS_ON" : "UI_SETTINGS_OFF", () => s.ReducedMotion = !s.ReducedMotion);

            // Changing the age band is a grown-up decision (docs/10).
            var age = Ui.Card(FlexDirection.Row);
            age.Add(Ui.Button(T("UI_SETTINGS_AGE"), () => RequireParent(() => ShowAgeGate(band =>
            {
                Profile.AgeBand = band;
                Persist();
                ShowSettings();
            }))));
            list.Add(age);
        }

        /// <summary>Runs <paramref name="then"/> after a grown-up answers the multiplication (docs/08 "Ebeveyn kapısı").</summary>
        void RequireParent(Action then)
        {
            var gate = new ParentalGate(_rng);
            var overlay = OpenOverlay(0.75f);
            var card = Ui.Card();
            card.style.alignItems = Align.Center;
            card.Add(Ui.Label(T("UI_GATE_TITLE"), 1.2f, Ui.Accent, bold: true));
            card.Add(Ui.Label(_loc.Get("UI_GATE_QUESTION", ("a", T(gate.KeyA)), ("b", T(gate.KeyB))), 1.1f));
            var entered = Ui.Label("", 1.4f, Ui.Accent, bold: true);
            entered.style.minHeight = 70f;
            card.Add(entered);

            var keypad = Ui.Box(FlexDirection.Row, passThrough: false);
            keypad.style.flexWrap = Wrap.Wrap;
            keypad.style.justifyContent = Justify.Center;
            keypad.style.width = 720f;
            foreach (int d in gate.Keypad)
            {
                int digit = d;
                var key = Ui.Button(digit.ToString(), () =>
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
                });
                key.style.width = 200f;
                keypad.Add(key);
            }
            card.Add(keypad);
            var row = Ui.Box(FlexDirection.Row);
            row.Add(Ui.Button(T("UI_GATE_CLEAR"), () => { gate.Clear(); entered.text = ""; }));
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            card.Add(row);
            overlay.Add(card);
        }

        // ------------------------------------------------------------------------------------------------------
        // Frame

        void Update()
        {
            if (_toast != null && _toast.style.display == DisplayStyle.Flex && Time.unscaledTime > _toastUntil)
                _toast.style.display = DisplayStyle.None;

            if (_view != View.Level || _session == null) return;

            if (Screen.width != _screenW || Screen.height != _screenH)
            {
                _screenW = Screen.width;
                _screenH = Screen.height;
                FitBoard();
            }

            int delta = Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f);
            if (_overlay == null) _session.Tick(delta);

            var pointer = Pointer.current;
            if (pointer != null && pointer.press.wasPressedThisFrame && _overlay == null)
            {
                Vector2 screen = pointer.position.ReadValue();
                var panel = _root.panel;
                var panelPos = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
                if (panel.Pick(panelPos) == null) HandleBoardTap(screen);
            }

            if (_session.Solved)
            {
                _solvedFor += delta;
                if (!_resultShown && _solvedFor >= SolvedPauseMs) ShowResult();
            }
            else
            {
                if (_tutorial.HasValue && !_idleBubbleShown && _session.MoveCount == 0 && _session.IdleMs >= StoryCatalog.TutorialIdleMs)
                {
                    _idleBubbleShown = true;
                    Bubble(_tutorial.Value.idle);
                }
                if (_session.AutoHintDue)
                {
                    _session.AutoHintShown();
                    Hint();
                }
            }

            UpdateHud();
            bool animate = (_hintPiece >= 0 || _selected >= 0) && !_save.Settings.ReducedMotion;
            float pulse = animate ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : (_hintPiece >= 0 || _selected >= 0 ? 1f : 0f);
            _board.Refresh(_hintPiece, _selected, pulse);
        }

    }
}
