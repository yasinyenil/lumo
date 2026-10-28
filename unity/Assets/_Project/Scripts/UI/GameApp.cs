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
    /// The game: title → age gate → map → story scenes → level → result, plus players, settings and the parent gate
    /// (docs/08 "Ekran akışı"). Landscape, built in code with UI Toolkit; the look is UI/Lumo.uss. Rules live in
    /// Lumo.Core and Lumo.Game.Flow, this class only wires them to the screen. Works fully offline.
    /// Build the scene with Lumo → Game → Create Game Scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameApp : MonoBehaviour
    {
        [SerializeField] TextAsset[] levels = new TextAsset[0];
        [SerializeField] TextAsset[] tables = new TextAsset[0];
        [SerializeField] StyleSheet styleSheet;

        [Header("Developer (Editor and development builds only)")]
        [Tooltip("Acts as if the \"Tüm Adalar\" purchase were made, so islands 3-7 open.")]
        [SerializeField] bool devAllIslands;
        [Tooltip("Opens every level and island regardless of progress, stars or purchase.")]
        [SerializeField] bool devOpenAllLevels;

        const int SolvedPauseMs = 1100;

        enum View { None, Title, Map, Players, Level, Settings, AgeGate }

        readonly Dictionary<string, LevelData> _levels = new Dictionary<string, LevelData>();
        readonly System.Random _rng = new System.Random();

        UIDocument _doc;
        VisualElement _root;
        Backdrop _backdrop;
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

        // Map
        VisualElement _sheet;
        int _sheetIsland;

        // Level
        LevelSession _session;
        VisualElement _boardSlot;
        Label _moves;
        Label _time;
        VisualElement _bubble;
        Label _bubbleText;
        LumoArt _avatar;
        Tap _hintButton;
        Tap _skipButton;
        Tap _dimButton;
        int _dimTarget = -1;
        int _hintPiece = -1;
        int _selected = -1;
        int _solvedFor;
        bool _resultShown;
        bool _idleBubbleShown;
        (string start, string idle, string success)? _tutorial;
        int _screenW;
        int _screenH;
        Rect _safeArea;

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

            // Offline first (CLAUDE.md rule 3). Online features are off in v2 (docs/07): these stay the services.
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

#if UNITY_EDITOR
        const string StylePath = "Assets/_Project/UI/Lumo.uss";

        // A scene built before the style sheet existed still gets it in the Editor; Create Game Scene saves it for builds.
        void OnValidate()
        {
            if (styleSheet == null) styleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
        }
#endif

        void BuildRoot()
        {
#if UNITY_EDITOR
            if (styleSheet == null) styleSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
#endif
            if (_doc.panelSettings == null)
                throw new InvalidOperationException("UIDocument has no Panel Settings. Run Lumo > Game > Create Game Scene again.");

            _root = _doc.rootVisualElement ?? throw new InvalidOperationException("UIDocument has no root element.");
            _root.style.position = Position.Absolute;
            _root.style.left = _root.style.right = _root.style.top = _root.style.bottom = 0f;
            _root.pickingMode = PickingMode.Ignore;
            _root.AddToClassList("lumo");
            if (styleSheet != null) _root.styleSheets.Add(styleSheet);
            else
            {
                // Without the stylesheet the game still runs, with Unity's built-in font and plain boxes.
                Debug.LogWarning("[Lumo] GameApp has no style sheet; run Lumo > Game > Create Game Scene again.");
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null) _root.style.unityFontDefinition = FontDefinition.FromFont(font);
            }
            ApplySettings();

            _backdrop = new Backdrop();
            _root.Add(_backdrop);

            _screen = Ui.Box("screen");
            _root.Add(_screen);

            _toast = Ui.Text("", "toast", "t-body", "toast--hidden");
            _root.Add(_toast);

            ApplySafeArea();
            ShowTitle();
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
            int scale = Mathf.Clamp(_save.Settings.TextScale, 0, 2);
            Ui.SetClass(_root, "text-large", scale == 1);
            Ui.SetClass(_root, "text-xlarge", scale == 2);
            Ui.SetClass(_root, "reduced-motion", _save.Settings.ReducedMotion);
        }

        /// <summary>Keeps everything out of notches and rounded corners (Screen.safeArea, in panel units).</summary>
        void ApplySafeArea()
        {
            _safeArea = Screen.safeArea;
            if (_root?.panel == null || Screen.width <= 0 || Screen.height <= 0) return;
            float w = _root.panel.visualTree.layout.width, h = _root.panel.visualTree.layout.height;
            if (float.IsNaN(w) || w <= 0f) return;
            float sx = w / Screen.width, sy = h / Screen.height;
            _screen.style.left = _safeArea.xMin * sx;
            _screen.style.right = (Screen.width - _safeArea.xMax) * sx;
            _screen.style.top = (Screen.height - _safeArea.yMax) * sy;
            _screen.style.bottom = _safeArea.yMin * sy;
        }

        void Clear()
        {
            _screen.Clear();
            CloseOverlay();
            if (_view == View.Level) LeaveLevel();
            _sheet = null;
            _view = View.None;
            _backdrop.style.display = DisplayStyle.Flex;
            _backdrop.SetGlow(Palette.Gold);
        }

        VisualElement Overlay(VisualElement layer)
        {
            CloseOverlay();
            _overlay = layer;
            _root.Insert(_root.IndexOf(_toast), _overlay);
            return _overlay;
        }

        (VisualElement scrim, VisualElement card) OpenModal(string cardClass = "card")
        {
            var (scrim, card) = Ui.Modal(cardClass);
            Overlay(scrim);
            return (scrim, card);
        }

        void CloseOverlay()
        {
            _overlay?.RemoveFromHierarchy();
            _overlay = null;
        }

        void Toast(string text)
        {
            _toast.text = text;
            _toast.RemoveFromClassList("toast--hidden");
            _toastUntil = Time.unscaledTime + 2.6f;
        }

        /// <summary>A top bar with an optional back button and a title; returns the bar so callers can add to its right.</summary>
        VisualElement TopBar(string title, Action back, IconKind backIcon = IconKind.Back)
        {
            var bar = Ui.Box("topbar");
            if (back != null) bar.Add(Ui.IconButton(backIcon, back));
            var t = Ui.Text(title, "t-title", "topbar__title");
            bar.Add(t);
            return bar;
        }

        // ------------------------------------------------------------------------------------------------------
        // Title

        void ShowTitle()
        {
            Clear();
            _view = View.Title;

            var column = Ui.Box("screen", "center");
            var lumo = new LumoArt();
            lumo.style.width = lumo.style.height = 300f;
            column.Add(lumo);
            column.Add(Ui.Text(T("UI_TITLE_GAME"), "t-display"));
            var sub = Ui.Text(T("UI_TITLE_SUB"), "t-title", "t-gold", "t-center");
            sub.style.marginTop = -6f;
            sub.style.marginBottom = 48f;
            column.Add(sub);
            column.Add(Ui.Button(T("UI_TITLE_PLAY"), () =>
            {
                if (_save.Profiles.Count == 0) ShowAgeGate(StartNewProfile, null);
                else ShowMap();
            }, IconKind.Play, "btn--primary", "btn--big"));
            _screen.Add(column);

            if (_save.Profiles.Count > 0)
            {
                var corner = Ui.Box("row");
                corner.style.position = Position.Absolute;
                corner.style.right = 32f;
                corner.style.bottom = 28f;
                corner.Add(Ui.IconButton(IconKind.Players, ShowPlayers));
                corner.Add(Ui.IconButton(IconKind.Settings, ShowSettings));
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

            var page = Ui.Box("screen", "center");
            var sheet = Ui.Solid("sheet");
            sheet.style.width = 1240f;
            sheet.style.alignItems = Align.Center;
            page.Add(sheet);
            _screen.Add(page);

            var header = Ui.Box("row");
            header.style.alignSelf = Align.Stretch;
            var title = Ui.Text(T("UI_AGE_TITLE"), "t-title", "grow");
            header.Add(title);
            if (back != null) header.Add(Ui.IconButton(IconKind.Close, back));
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
            Profiles.Create(_save, band, _rng);
            Persist();
            ShowMap();
        }

        void ShowPlayers()
        {
            Clear();
            _view = View.Players;
            _screen.Add(TopBar(T("UI_PROFILE_TITLE"), ShowMap));

            var row = Ui.Box("row");
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 40f;

            foreach (var p in _save.Profiles)
            {
                var profile = p;
                bool active = p == Profile;
                var card = Ui.Solid("card");
                card.style.width = 400f;
                card.style.marginLeft = card.style.marginRight = card.style.marginTop = card.style.marginBottom = 16f;
                card.style.alignItems = Align.Center;
                if (active) card.style.borderTopColor = card.style.borderBottomColor = card.style.borderLeftColor = card.style.borderRightColor = Palette.Gold;
                var name = Nicknames.Display(_loc, p.Nickname);
                card.Add(Portrait.For(null, name));
                var label = Ui.Text(name, "t-heading", "t-center");
                label.style.marginTop = 16f;
                card.Add(label);
                card.Add(Ui.Chip(IconKind.None, ModeName(p.Mode)));
                card.Add(Ui.Button(T("UI_PROFILE_PLAY"), () =>
                {
                    _save.ActiveProfileId = profile.Id;
                    Persist();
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

            var add = Ui.Solid("card", "center");
            add.style.width = 400f;
            add.style.marginLeft = add.style.marginRight = add.style.marginTop = add.style.marginBottom = 16f;
            add.Add(Ui.Button(T("UI_PROFILE_ADD"), () => ShowAgeGate(StartNewProfile, ShowPlayers), IconKind.Players));
            row.Add(add);
            _screen.Add(row);
        }

        string ModeName(PlayMode mode) =>
            T(mode == PlayMode.Master ? "UI_MODE_MASTER" : mode == PlayMode.Adventure ? "UI_MODE_ADVENTURE" : "UI_MODE_EXPLORE");

        // ------------------------------------------------------------------------------------------------------
        // Map: the seven islands across the sea; tapping one opens its levels in a side sheet.

        void ShowMap()
        {
            Clear();
            _view = View.Map;
            var islands = MapModel.Build(Profile, AllIslands, id => _levels.ContainsKey(id), OpenAll);

            var bar = Ui.Box("topbar");
            var who = Ui.Button(Nicknames.Display(_loc, Profile.Nickname), ShowPlayers, IconKind.Players);
            bar.Add(who);
            bar.Add(Ui.Box("grow"));
            bar.Add(Ui.Chip(IconKind.Star, Progression.TotalStars(Profile).ToString()));
            bar.Add(Ui.Chip(IconKind.Dust, Profile.Dust.ToString(), Palette.Hex(0x9BE7FF)));
            bar.Add(Ui.IconButton(IconKind.Settings, ShowSettings));
            _screen.Add(bar);

            var track = Ui.Box("map-track");
            track.style.position = Position.Absolute;
            track.style.left = track.style.right = 0f;
            track.style.top = 130f;
            track.style.bottom = 120f;
            var route = new RouteArt();
            track.Add(route);

            foreach (var island in islands)
            {
                var info = island;
                var stop = new Tap(() => OnIsland(info));
                stop.AddToClassList("stop");
                if (!info.Open) stop.AddToClassList("stop--locked");
                // Islands bob up and down along the route, like stepping stones.
                stop.style.translate = new Translate(0f, info.Island % 2 == 0 ? 70f : -50f);
                stop.Add(new IslandArt(info.Island, !info.Open, info.Finished));
                stop.Add(Ui.Text(T($"UI_ISLAND_{info.Island}"), "stop__name"));
                int solved = info.Levels.FindAll(n => n.State == NodeState.Solved).Count;
                stop.Add(Ui.Text(info.Open ? _loc.Get("UI_MAP_ISLAND_PROGRESS", ("done", solved), ("total", info.Levels.Count)) : T("UI_COMMON_LOCKED"), "stop__meta"));
                track.Add(stop);
                route.Stops.Add(stop);
            }
            _screen.Add(track);

            var next = MapModel.NextLevel(islands);
            if (next != null)
            {
                var play = Ui.Button(T("UI_MAP_PLAY"), () => OpenLevel(next), IconKind.Play, "btn--primary", "btn--big");
                play.style.position = Position.Absolute;
                play.style.right = 36f;
                play.style.bottom = 24f;
                _screen.Add(play);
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
            _sheetIsland = island.Island;
            _backdrop.SetGlow(Palette.Island(island.Island));

            // A clear layer behind the sheet: tapping the sea closes it.
            var catcher = Ui.Solid("screen");
            catcher.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target != catcher) return;
                CloseIslandSheet();
            });

            var sheet = Ui.Solid("sheet", "island-sheet", "island-sheet--hidden");
            var header = Ui.Box("row");
            var dot = Ui.Box();
            dot.style.width = dot.style.height = 28f;
            dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 14f;
            dot.style.backgroundColor = Palette.Island(island.Island);
            dot.style.marginRight = 18f;
            header.Add(dot);
            header.Add(Ui.Text(T($"UI_ISLAND_{island.Island}"), "t-title", "grow"));
            header.Add(Ui.Chip(IconKind.Star, island.Stars.ToString()));
            header.Add(Ui.IconButton(IconKind.Close, CloseIslandSheet));
            sheet.Add(header);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            sheet.Add(scroll);
            scroll.Add(LevelGrid(island, island.Levels, master: false));

            if (island.Master.Exists(n => n.State != NodeState.Locked))
            {
                var m = Ui.Text(T("UI_MAP_MASTER"), "t-heading", "t-gold");
                m.style.marginTop = 24f;
                scroll.Add(m);
                scroll.Add(LevelGrid(island, island.Master, master: true));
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
            _backdrop.SetGlow(Palette.Gold);
        }

        VisualElement LevelGrid(IslandInfo island, List<LevelNode> nodes, bool master)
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
                if (node.State == NodeState.Locked) n.Add(new Icon(IconKind.Lock, Palette.Locked));
                else n.Add(Ui.Text(master ? $"M{node.Number}" : node.Number.ToString(), "node__number"));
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
            var layer = Ui.Solid("screen");
            layer.style.backgroundColor = new Color(0.02f, 0.03f, 0.1f, 0.55f);

            var panel = Ui.Solid("card", "dialogue");
            var portraitSlot = Ui.Box();
            panel.Add(portraitSlot);
            var col = Ui.Box("col", "grow");
            var speaker = Ui.Text("", "dialogue__name");
            var text = Ui.Text("", "dialogue__text");
            col.Add(speaker);
            col.Add(text);
            panel.Add(col);
            var next = new Icon(IconKind.Next, Palette.Gold);
            next.AddToClassList("dialogue__next");
            panel.Add(next);
            layer.Add(panel);

            var skip = Ui.Button(T("UI_COMMON_SKIP"), null, IconKind.Skip, "skip");
            layer.Add(skip);

            void Finish()
            {
                Profile.SeenScenes.Add(scene);
                Persist();
                CloseOverlay();
                then();
            }

            void Show()
            {
                var who = _loc.SpeakerOf(queue.Current);
                speaker.text = T(who);
                text.text = T(queue.Current);
                portraitSlot.Clear();
                portraitSlot.Add(Portrait.For(who, T(who)));
            }

            skip.clicked += Finish;
            layer.RegisterCallback<ClickEvent>(evt =>
            {
                if (skip.Contains(evt.target as VisualElement)) return;
                if (queue.Next()) Show();
                else Finish();
            });
            Overlay(layer);
            Show();
        }

        // ------------------------------------------------------------------------------------------------------
        // Level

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
            var number = Progression.TryParseLevelId(level.Id, out int island, out int n)
                ? _loc.Get("UI_LEVEL_NUMBER", ("island", island), ("number", n))
                : Progression.TryParseMasterId(level.Id, out island, out n)
                    ? _loc.Get("UI_LEVEL_MASTER_NUMBER", ("island", island), ("number", n))
                    : level.Id;
            return _loc.Has(level.TitleKey) ? _loc.Get("UI_LEVEL_TITLE", ("number", number), ("title", T(level.TitleKey))) : number;
        }

        void StartLevel(LevelData level)
        {
            Clear();
            _view = View.Level;
            _backdrop.style.display = DisplayStyle.None;
            _session = new LevelSession(level, Profile, _config.Get(ConfigKeys.AutoHintSeconds, ConfigKeys.AutoHintSecondsDefault));
            _hintPiece = _selected = -1;
            _solvedFor = 0;
            _resultShown = false;
            _idleBubbleShown = false;
            _tutorial = StoryCatalog.Tutorial(_loc, level.Id);
            _dimTarget = -1;
            for (int i = 0; i < level.Pieces.Count; i++)
                if (level.Pieces[i].CanDim) { _dimTarget = i; break; }
            _board.SetIslandTint(Palette.Island(level.Island));
            _board.Show(_session.Board);

            // Where the board goes: whatever the HUD leaves free. The board fits itself into this element's rectangle.
            _boardSlot = Ui.Box();
            _boardSlot.style.position = Position.Absolute;
            _boardSlot.style.left = 250f;
            _boardSlot.style.right = 60f;
            _boardSlot.style.top = 140f;
            _boardSlot.style.bottom = 190f;
            _boardSlot.RegisterCallback<GeometryChangedEvent>(_ => FitBoard());
            _screen.Add(_boardSlot);

            var bar = Ui.Box("topbar");
            bar.Add(Ui.IconButton(IconKind.Home, ShowMap));
            var titles = Ui.Box("col", "topbar__title");
            var island = Ui.Text(T($"UI_ISLAND_{level.Island}"), "t-small");
            island.style.color = Palette.Island(level.Island);
            titles.Add(island);
            titles.Add(Ui.Text(LevelTitle(level), "t-heading"));
            bar.Add(titles);
            _moves = Ui.Text("", "chip__label");
            _time = Ui.Text("", "chip__label");
            if (_session.CountsMoves)
            {
                var m = Ui.Box("meter");
                m.Add(_moves);
                bar.Add(m);
            }
            if (_session.IsMaster)
            {
                var t = Ui.Box("meter");
                t.Add(new Icon(IconKind.Clock, Palette.Muted));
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
            tools.Add(Ui.Button(T("UI_LEVEL_UNDO"), () => { if (_session.Undo()) Changed(); }, IconKind.Undo, "btn--tool"));
            tools.Add(Ui.Button(T("UI_LEVEL_RESET"), () => { _session.Reset(); Changed(); }, IconKind.Reset, "btn--tool"));
            if (level.HasClock) tools.Add(Ui.Button(T("UI_LEVEL_WAIT"), () => TryMove(Move.Wait()), IconKind.Clock, "btn--tool"));
            _dimButton = null;
            if (_dimTarget >= 0)
            {
                _dimButton = Ui.Button(T("UI_INTENSITY_BRIGHT"), () => TryMove(Move.Dim(_dimTarget)), IconKind.SunBright, "btn--tool");
                tools.Add(_dimButton);
            }
            _hintButton = Ui.Button(T("UI_LEVEL_HINT"), Hint, IconKind.Hint, "btn--tool", "btn--hint");
            tools.Add(_hintButton);
            _skipButton = Ui.Button(T("UI_LEVEL_SKIP"), AskSkip, IconKind.Skip, "btn--tool");
            _skipButton.style.display = DisplayStyle.None;
            tools.Add(_skipButton);
            dock.Add(tools);
            _screen.Add(dock);

            if (_tutorial.HasValue) Bubble(_tutorial.Value.start);
            UpdateHud();
            _board.Refresh(_hintPiece, _selected, 0f);
        }

        void LeaveLevel()
        {
            _board.Clear();
            _session = null;
            _moves = _time = null;
            _bubble = null;
            _bubbleText = null;
            _boardSlot = null;
            _avatar = null;
            _dimButton = null;
        }

        /// <summary>Fits the board into the board slot's rectangle, converted from panel units to screen pixels.</summary>
        void FitBoard()
        {
            if (_boardSlot?.panel == null) return;
            var wb = _boardSlot.worldBound;
            float pw = _root.panel.visualTree.layout.width, ph = _root.panel.visualTree.layout.height;
            if (pw <= 0f || ph <= 0f || float.IsNaN(wb.width)) return;
            float sx = Screen.width / pw, sy = Screen.height / ph;
            _board.Fit(new Rect(wb.x * sx, Screen.height - wb.yMax * sy, wb.width * sx, wb.height * sy));
            _board.Refresh(_hintPiece, _selected, 0f);
        }

        void Bubble(string key)
        {
            if (_bubble == null) return;
            _bubbleText.text = T(key);
            _bubble.RemoveFromClassList("bubble--hidden");
        }

        void HideBubble() => _bubble?.AddToClassList("bubble--hidden");

        void Changed()
        {
            _hintPiece = -1;
            _selected = -1;
            _dimButton?.RemoveFromClassList("btn--primary");
            if (!_tutorial.HasValue) HideBubble();
            UpdateHud();
            _board.Refresh(_hintPiece, _selected, 0f);
        }

        void UpdateHud()
        {
            if (_session == null) return;
            if (_moves != null) _moves.text = _loc.Get("UI_LEVEL_MOVES", ("moves", _session.MoveCount), ("par", _session.Level.Par));
            if (_time != null) _time.text = _loc.Get("UI_LEVEL_TIME", ("time", _session.ElapsedMs / 1000));

            _hintButton.text = _session.FreeHintLeft ? T("UI_LEVEL_HINT") : _loc.Get("UI_LEVEL_HINT_COST", ("cost", Progression.DustHint));

            if (_dimButton != null)
            {
                var level = SourceState.Intensity(_session.Board.GetState(_dimTarget));
                _dimButton.text = T(level == Intensity.Bright ? "UI_INTENSITY_BRIGHT" : level == Intensity.Soft ? "UI_INTENSITY_SOFT" : "UI_INTENSITY_DIM");
                _dimButton.Q<Icon>("icon")?.Set(level == Intensity.Bright ? IconKind.SunBright : level == Intensity.Soft ? IconKind.SunSoft : IconKind.Moon, Palette.Text);
                if (_avatar != null) _avatar.Mood = level == Intensity.Bright ? Palette.Gold : level == Intensity.Soft ? Palette.Hex(0xFFE3A3) : Palette.Hex(0xA8C8FF);
            }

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
                if (_avatar != null) _avatar.Mood = Palette.Gold;
            }
        }

        async void Hint()
        {
            if (_session == null || _session.Solved) return;
            var access = _session.RequestHint();
            if (access == HintAccess.NotEnoughDust)
            {
                Toast(T("UI_LEVEL_NO_DUST"));
                return;
            }
            if (access == HintAccess.Paid) Persist();
            var session = _session;
            var move = await session.ComputeHint();
            if (session != _session || !move.HasValue) return;
            _hintPiece = move.Value.PieceIndex;
            if (move.Value.Kind == MoveKind.Dim) _dimButton?.AddToClassList("btn--primary");
            UpdateHud();
        }

        void AskSkip()
        {
            var (_, card) = OpenModal();
            int left = Progression.SkipsLeft(Profile, _session.Level.Island) - 1;
            card.Add(Ui.Text(_loc.Get("UI_LEVEL_SKIP_CONFIRM", ("left", left)), "t-body", "t-center"));
            var row = Ui.Box("row");
            row.style.marginTop = 28f;
            row.Add(Ui.Button(T("UI_COMMON_CANCEL"), CloseOverlay));
            row.Add(Ui.Button(T("UI_LEVEL_SKIP"), () =>
            {
                var id = _session.Level.Id;
                if (Progression.Skip(Profile, AllIslands, id)) Persist();
                CloseOverlay();
                GoNext(id);
            }, IconKind.Skip, "btn--primary"));
            card.Add(row);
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

            // A source that can be dimmed but not turned: tapping it dims it, like the dock button.
            if (piece >= 0 && board.Level.Pieces[piece].CanDim)
            {
                _dimTarget = piece;
                if (!board.Level.Pieces[piece].CanTouch)
                {
                    TryMove(Move.Dim(piece));
                    return;
                }
            }

            if (piece >= 0) TryMove(Move.Rotate(piece));
        }

        void ShowResult()
        {
            _resultShown = true;
            var outcome = _session.Outcome;
            var level = _session.Level;
            var (_, card) = OpenModal("sheet");

            var lumo = new LumoArt();
            lumo.style.width = lumo.style.height = 170f;
            lumo.style.marginTop = -110f;
            card.Add(lumo);
            card.Add(Ui.Text(T("UI_RESULT_TITLE"), "t-title", "t-gold", "t-center"));
            var stars = new StarsView(_session.CountsMoves ? outcome.Stars : 3, 76f);
            stars.style.marginTop = stars.style.marginBottom = 24f;
            card.Add(stars);

            var chips = Ui.Box("row");
            chips.style.flexWrap = Wrap.Wrap;
            chips.style.justifyContent = Justify.Center;
            if (_session.CountsMoves)
                chips.Add(Ui.Chip(IconKind.Check, _loc.Get("UI_RESULT_MOVES", ("moves", _session.MoveCount), ("time", _session.ElapsedMs / 1000))));
            if (outcome.DustEarned > 0) chips.Add(Ui.Chip(IconKind.Dust, _loc.Get("UI_RESULT_DUST", ("dust", outcome.DustEarned)), Palette.Hex(0x9BE7FF)));
            if (_session.IsMaster && outcome.NewBest) chips.Add(Ui.Chip(IconKind.Star, T("UI_RESULT_BEST")));
            foreach (var ach in outcome.NewAchievements)
                chips.Add(Ui.Chip(IconKind.Star, _loc.Get("UI_RESULT_ACHIEVEMENT", ("name", T("UI_" + ach)))));
            card.Add(chips);
            if (_session.IsMaster && outcome.ScoreQueued && !ServiceLocator.Get<IConnectivity>().IsOnline)
                card.Add(Ui.Text(T("UI_RESULT_SYNC"), "t-small", "t-center"));

            var row = Ui.Box("row");
            row.style.marginTop = 28f;
            row.Add(Ui.Button(T("UI_RESULT_MAP"), () => AfterLevel(level.Id, ShowMap), IconKind.Map));
            row.Add(Ui.Button(T("UI_RESULT_RETRY"), () => StartLevel(level), IconKind.Reset));
            row.Add(Ui.Button(T("UI_RESULT_NEXT"), () => AfterLevel(level.Id, () => GoNext(level.Id)), IconKind.Next, "btn--primary", "btn--big"));
            card.Add(row);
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
            Action back = _save.Profiles.Count > 0 ? (Action)ShowMap : ShowTitle;
            _screen.Add(TopBar(T("UI_SETTINGS_TITLE"), back));
            var s = _save.Settings;

            var page = Ui.Box("row");
            page.style.justifyContent = Justify.Center;
            page.style.flexGrow = 1f;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.width = 1400f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var card = Ui.Solid("card");
            scroll.Add(card);
            page.Add(scroll);
            _screen.Add(page);

            void Changed()
            {
                Persist();
                ApplySettings();
                ShowSettings();
            }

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
            card.Add(Ui.Text(T("UI_GATE_TITLE"), "t-title", "t-gold"));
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

        // ------------------------------------------------------------------------------------------------------
        // Frame

        void Update()
        {
            if (_root == null) return;
            if (Time.unscaledTime > _toastUntil) _toast.AddToClassList("toast--hidden");
            if (Screen.safeArea != _safeArea) ApplySafeArea();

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
            bool marked = _hintPiece >= 0 || _selected >= 0;
            float pulse = marked && !_save.Settings.ReducedMotion ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f) : marked ? 1f : 0f;
            _board.Refresh(_hintPiece, _selected, pulse);
        }
    }

    /// <summary>The dotted sea route that links the islands on the map, drawn through the stops' centers.</summary>
    sealed class RouteArt : VisualElement
    {
        public readonly List<VisualElement> Stops = new List<VisualElement>();

        public RouteArt()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0f;
            generateVisualContent += Draw;
            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                foreach (var s in Stops) s.RegisterCallback<GeometryChangedEvent>(__ => MarkDirtyRepaint());
            });
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (Stops.Count < 2) return;
            var p = ctx.painter2D;
            p.fillColor = new Color(1f, 0.96f, 0.86f, 0.35f);
            for (int i = 0; i + 1 < Stops.Count; i++)
            {
                var a = Center(Stops[i]);
                var b = Center(Stops[i + 1]);
                var mid = (a + b) * 0.5f + new Vector2(0f, 40f);
                for (int k = 2; k <= 14; k++)
                {
                    float t = k / 16f;
                    var pt = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
                    p.BeginPath();
                    p.Arc(pt, 5f, Icon.Deg(0f), Icon.Deg(360f));
                    p.Fill();
                }
            }
        }

        Vector2 Center(VisualElement stop)
        {
            var art = stop.Q(className: "stop__art") ?? stop;
            var r = art.worldBound;
            return this.WorldToLocal(r.center);
        }
    }
}
