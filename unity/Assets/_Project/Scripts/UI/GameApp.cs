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
    /// <summary>
    /// The game: title → age gate → map → story scenes → level → result, plus players, settings and the parent gate
    /// (docs/08 "Ekran akışı"). Landscape. The world is the low-poly archipelago in the scene (Lumo.Game.World): the
    /// title and the map look at it through Cinemachine, and a level is played on its island's plateau. This class
    /// builds the UI Toolkit screens (look: UI/Lumo.uss) and wires them to the rules in Lumo.Core and Lumo.Game.Flow.
    /// Works fully offline. Build the scene with Lumo → Game → Create Game Scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameApp : MonoBehaviour
    {
        [SerializeField] TextAsset[] levels = new TextAsset[0];
        [SerializeField] TextAsset[] tables = new TextAsset[0];
        [SerializeField] StyleSheet styleSheet;
        [SerializeField] WorldDirector world;
        [SerializeField] MobileCameraController cameras;
        [SerializeField] PuzzleManager puzzle;

        [Header("Developer (Editor and development builds only)")]
        [Tooltip("Acts as if the \"Tüm Adalar\" purchase were made, so islands 3-7 open.")]
        [SerializeField] bool devAllIslands;
        [Tooltip("Opens every level and island regardless of progress, stars or purchase.")]
        [SerializeField] bool devOpenAllLevels;

        const int SolvedPauseMs = 1100;

        enum View { None, Title, Map, Players, Level, Settings, AgeGate, Shore, Workshop }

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
        View _view;

        // Map
        VisualElement _sheet;
        VisualElement _mapBar;
        readonly List<(int island, VisualElement tag)> _tags = new List<(int, VisualElement)>();
        List<IslandInfo> _islands;

        // Level
        VisualElement _boardSlot;
        Label _moves;
        Label _time;
        VisualElement _bubble;
        Label _bubbleText;
        LumoArt _avatar;
        Tap _hintButton;
        Tap _skipButton;
        Tap _dimButton;
        int _solvedFor;
        bool _resultShown;
        bool _idleBubbleShown;
        (string start, string idle, string success)? _tutorial;
        int _screenW;
        int _screenH;
        Rect _safeArea;

        ProfileData Profile => _save.ActiveProfile;
        LevelSession Session => puzzle != null ? puzzle.Session : null;

        // Developer switches never apply to a release build.
        static bool DevAllowed => Application.isEditor || Debug.isDebugBuild;
        bool AllIslands =>
            MapModel.AllIslandsOpen(_save.AllIslands, _config.Get(ConfigKeys.StoreEnabled, ConfigKeys.StoreEnabledDefault)) ||
            (DevAllowed && (devAllIslands || devOpenAllLevels));
        bool OpenAll => DevAllowed && devOpenAllLevels;

        Exception _startupError;
        AudioDirector _audio;
        PuzzleFeedback _feedback;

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

            if (world == null) world = FindAnyObjectByType<WorldDirector>();
            if (cameras == null) cameras = FindAnyObjectByType<MobileCameraController>();
            if (puzzle == null) puzzle = FindAnyObjectByType<PuzzleManager>();
            if (world == null || cameras == null || puzzle == null)
                throw new InvalidOperationException("The scene has no 3D world. Run Lumo > Game > Create Game Scene again.");
            if (GetComponent<FramePacer>() == null) gameObject.AddComponent<FramePacer>();
            _audio = GetComponent<AudioDirector>();
            if (_audio == null) _audio = gameObject.AddComponent<AudioDirector>();
            _feedback = new PuzzleFeedback(puzzle, _audio, cameras);
            Tap.Pressed += _audio.UiPop;
            puzzle.Changed += OnPuzzleChanged;
            puzzle.Notice += Bubble;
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
                Debug.LogWarning("[Lumo] GameApp has no style sheet; run Lumo > Game > Create Game Scene again.");
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font != null) _root.style.unityFontDefinition = FontDefinition.FromFont(font);
            }
            ApplySettings();

            _screen = Ui.Box("screen");
            _root.Add(_screen);

            _toast = Ui.Text("", "toast", "t-body", "toast--hidden");
            _root.Add(_toast);

            ApplySafeArea();
            RefreshWorld(animate: false);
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

        /// <summary>Title, map and menus play the map theme, calm (two layers).</summary>
        void MenuMusic()
        {
            _audio.Theme(0);
            _audio.SetLayers(2);
        }

        string T(string key) => _loc.Get(key);

        void ApplySettings()
        {
            _loc.Language = _save.Settings.Language == LocTable.English ? LocTable.English : LocTable.Turkish;
            int scale = Mathf.Clamp(_save.Settings.TextScale, 0, 2);
            Ui.SetClass(_root, "text-large", scale == 1);
            Ui.SetClass(_root, "text-xlarge", scale == 2);
            Ui.SetClass(_root, "reduced-motion", _save.Settings.ReducedMotion);
            puzzle.ReducedMotion = _save.Settings.ReducedMotion;
            cameras.ReducedMotion = _save.Settings.ReducedMotion;
            if (world.Shore != null) world.Shore.ReducedMotion = _save.Settings.ReducedMotion;
            _audio.SoundOn = _save.Settings.Sound;
            _audio.MusicOn = _save.Settings.Music;
            _feedback.Haptics = _save.Settings.Haptics && !_save.Settings.ReducedMotion;
        }

        /// <summary>Islands whose last level is solved burn their lighthouse again (docs/02).</summary>
        void RefreshWorld(bool animate)
        {
            world.ApplyProgress(island => _save.Profiles.Count > 0 && Profile.Levels.TryGetValue(
                Progression.LevelId(island, Progression.LevelsPerIsland), out var r) && r.Solved, animate);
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

        /// <summary>An element's rectangle in screen pixels (origin bottom left), for camera framing.</summary>
        Rect ScreenRect(VisualElement e)
        {
            var wb = e.worldBound;
            float pw = _root.panel.visualTree.layout.width, ph = _root.panel.visualTree.layout.height;
            if (pw <= 0f || ph <= 0f || float.IsNaN(wb.width)) return new Rect(0, 0, Screen.width, Screen.height);
            float sx = Screen.width / pw, sy = Screen.height / ph;
            return new Rect(wb.x * sx, Screen.height - wb.yMax * sy, wb.width * sx, wb.height * sy);
        }

        /// <summary>The screen with a band at the top (and optionally the right) kept for UI, in pixels.</summary>
        Rect Free(float topUnits, float rightUnits = 0f, float bottomUnits = 0f)
        {
            float ph = _root.panel?.visualTree.layout.height ?? 1080f;
            if (float.IsNaN(ph) || ph < 1f) ph = 1080f; // before the first layout pass
            float k = Screen.height / ph;
            return new Rect(0f, bottomUnits * k, Screen.width - rightUnits * k, Screen.height - (topUnits + bottomUnits) * k);
        }

        void Clear()
        {
            _screen.Clear();
            CloseOverlay();
            if (_view == View.Level) LeaveLevel();
            if (_view == View.Workshop)
            {
                puzzle.End();
                _boardSlot = null;
            }
            _sheet = null;
            _mapBar = null;
            _tags.Clear();
            _tagsKey = default;
            _view = View.None;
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
            _toastShown = true;
        }

        bool _toastShown;

        /// <summary>A paper page over a softly dimmed world, with a back button and a title.</summary>
        VisualElement Page(string title, Action back)
        {
            var page = Ui.Solid("screen", "page");
            var bar = Ui.Box("topbar");
            if (back != null) bar.Add(Ui.IconButton(IconKind.Back, back, "btn--round"));
            bar.Add(Ui.Text(title, "t-title", "topbar__title"));
            page.Add(bar);
            _screen.Add(page);
            return page;
        }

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

        // ------------------------------------------------------------------------------------------------------
        // Günlük Işık (docs/04 "Günlük Bulmaca"): one puzzle a day, made on the device, offline.

        Task<LevelData> _daily;
        DateTime _dailyFor;

        /// <summary>Today's puzzle; the generator runs off the main thread once per day.</summary>
        Task<LevelData> DailyLevel()
        {
            var today = DateTime.Today;
            if (_daily == null || _dailyFor != today || _daily.IsFaulted)
            {
                _dailyFor = today;
                _daily = Task.Run(() => DailyPuzzle.Generate(today));
            }
            return _daily;
        }

        /// <summary>"30 Ekim" / "October 30".</summary>
        string DailyDate(DateTime day) => _loc.Get("UI_DAILY_DATE", ("day", day.Day), ("month", T($"UI_MONTH_{day.Month}")));

        void OpenDaily()
        {
            var today = DateTime.Today;
            var (_, card) = OpenModal("sheet");
            card.AddToClassList("daily-card");
            card.Add(Ui.Text(T("UI_DAILY_TITLE"), "t-title", "t-accent", "t-center"));
            card.Add(Ui.Text(_loc.Get("UI_DAILY_SUBTITLE", ("date", DailyDate(today)), ("level", T($"UI_DAILY_LEVEL_{DailyPuzzle.Difficulty(today)}"))), "t-body", "t-center"));

            // The last seven days: filled where solved, today ringed.
            var week = Ui.Box("daily-week");
            var days = DailyProgress.Week(Profile, today);
            for (int i = 0; i < days.Length; i++)
            {
                var dot = Ui.Box("daily-day");
                if (days[i]) dot.AddToClassList("daily-day--done");
                if (i == days.Length - 1) dot.AddToClassList("daily-day--today");
                if (days[i]) dot.Add(new Icon(IconKind.Check, Palette.White));
                week.Add(dot);
            }
            card.Add(week);

            int streak = DailyProgress.Streak(Profile, today);
            card.Add(Ui.Text(streak > 0 ? _loc.Get("UI_DAILY_STREAK", ("days", streak)) : T("UI_DAILY_STREAK_NONE"), "t-heading", "t-center"));

            bool done = Profile.Dailies.TryGetValue(DailyPuzzle.Key(today), out var record);
            if (done)
            {
                card.Add(Ui.Text(T("UI_DAILY_DONE"), "t-small", "t-center"));
                if (Profile.Mode != PlayMode.Explore)
                    card.Add(new StarsView(record.Stars, 40f) { style = { alignSelf = Align.Center, marginTop = 10f } });
            }

            var row = Ui.Box("row");
            row.style.marginTop = 24f;
            row.style.justifyContent = Justify.Center;
            row.Add(Ui.Button(T("UI_COMMON_CLOSE"), CloseOverlay));
            row.Add(Ui.Button(T(done ? "UI_DAILY_REPLAY" : "UI_DAILY_PLAY"), PlayDaily, IconKind.Play, "btn--primary", "btn--big"));
            card.Add(row);
        }

        async void PlayDaily()
        {
            LevelData level;
            try
            {
                level = await DailyLevel();
            }
            catch (Exception e)
            {
                // Never a stuck screen (CLAUDE.md rule 3): say so and stay on the map.
                Debug.LogException(e);
                Toast(T("UI_DAILY_ERROR"));
                return;
            }
            if (_view != View.Map) return;
            CloseOverlay();
            StartLevel(level);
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
            var layer = Ui.Solid("screen", "dialogue-layer");

            var panel = Ui.Solid("card", "dialogue");
            var portraitSlot = Ui.Box();
            panel.Add(portraitSlot);
            var col = Ui.Box("col", "grow");
            var speaker = Ui.Text("", "dialogue__name");
            var text = Ui.Text("", "dialogue__text");
            col.Add(speaker);
            col.Add(text);
            panel.Add(col);
            var next = new Icon(IconKind.Next, Palette.Accent);
            next.AddToClassList("dialogue__next");
            panel.Add(next);
            layer.Add(panel);

            var skip = Ui.Button(T("UI_COMMON_SKIP"), null, IconKind.Skip, "skip", "btn--paper");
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

        // ------------------------------------------------------------------------------------------------------
        // Settings and parent gate

        void ShowSettings()
        {
            Clear();
            _view = View.Settings;
            Action back = _save.Profiles.Count > 0 ? (Action)ShowMap : ShowTitle;
            var page = Page(T("UI_SETTINGS_TITLE"), back);
            var s = _save.Settings;

            var body = Ui.Box("row");
            body.style.justifyContent = Justify.Center;
            body.style.flexGrow = 1f;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.width = 1400f;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            var card = Ui.Solid("sheet");
            scroll.Add(card);
            body.Add(scroll);
            page.Add(body);

            void Changed()
            {
                Persist();
                ApplySettings();
                ShowSettings();
            }

            VisualElement OnOff(bool value, Action<bool> set) =>
                Ui.Segmented(new[] { T("UI_SETTINGS_OFF"), T("UI_SETTINGS_ON") }, value ? 1 : 0, i =>
                {
                    set(i == 1);
                    Changed();
                });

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

            Row("UI_SETTINGS_SOUND", null, OnOff(s.Sound, on => s.Sound = on));
            Row("UI_SETTINGS_MUSIC", null, OnOff(s.Music, on => s.Music = on));
            Row("UI_SETTINGS_HAPTICS", T("UI_SETTINGS_HAPTICS_DESC"), OnOff(s.Haptics, on => s.Haptics = on));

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
            card.Add(Ui.Text(T("UI_GATE_TITLE"), "t-title", "t-accent"));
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

        bool OverUi(Vector2 screen)
        {
            var panel = _root.panel;
            var panelPos = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            return panel.Pick(panelPos) != null;
        }

        void Update()
        {
            if (_root == null) return;
            if (_toastShown && Time.unscaledTime > _toastUntil)
            {
                _toastShown = false;
                _toast.AddToClassList("toast--hidden");
            }
            if (Screen.safeArea != _safeArea) ApplySafeArea();

            var pointer = Pointer.current;
            if (_view == View.Map)
            {
                PlaceTags();
                if (pointer != null && pointer.press.wasReleasedThisFrame && _overlay == null && _sheet == null)
                {
                    var screen = pointer.position.ReadValue();
                    if (!OverUi(screen) && world.Shore != null && world.Shore.Contains(cameras.Camera, screen))
                        ShowShore();
                    else if (!OverUi(screen))
                    {
                        int island = world.Pick(cameras.Camera, screen);
                        var info = _islands?.Find(i => i.Island == island);
                        if (info != null) OnIsland(info);
                    }
                }
            }

            if (_view == View.Workshop && pointer != null && pointer.press.wasReleasedThisFrame && _overlay == null && !cameras.Gesturing)
            {
                var screen = pointer.position.ReadValue();
                if (!OverUi(screen) && puzzle.CellAt(screen, out int x, out int y)) EditCell(x, y);
            }

            if (_view == View.Shore && pointer != null && pointer.press.wasReleasedThisFrame && _overlay == null)
            {
                var screen = pointer.position.ReadValue();
                int slot = OverUi(screen) ? -1 : world.Shore.SlotAt(cameras.Camera, screen);
                if (slot >= 0) OpenShoreSlot(slot);
            }

            if (_view != View.Level || Session == null) return;

            if (Screen.width != _screenW || Screen.height != _screenH)
            {
                _screenW = Screen.width;
                _screenH = Screen.height;
                FrameBoard();
            }

            int delta = Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f);
            if (_overlay == null) Session.Tick(delta);

            if (pointer != null && _overlay == null && !cameras.Gesturing)
            {
                var screen = pointer.position.ReadValue();
                if (pointer.press.wasPressedThisFrame && !OverUi(screen)) puzzle.Press(screen);
                if (pointer.press.wasReleasedThisFrame) puzzle.Release(screen);
            }

            if (Session.Solved)
            {
                _solvedFor += delta;
                if (!_resultShown && _solvedFor >= SolvedPauseMs) ShowResult();
            }
            else
            {
                if (_tutorial.HasValue && !_idleBubbleShown && Session.MoveCount == 0 && Session.IdleMs >= StoryCatalog.TutorialIdleMs)
                {
                    _idleBubbleShown = true;
                    Bubble(_tutorial.Value.idle);
                }
                if (Session.AutoHintDue)
                {
                    Session.AutoHintShown();
                    Hint(automatic: true);
                }
            }
            UpdateHud();
        }
    }
}
