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
    public sealed partial class GameApp : MonoBehaviour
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
            // First launch (nobody has played yet): start with the phone's own text size (docs/08).
            if (_save.Profiles.Count == 0 && _save.Settings.TextScale == 0) _save.Settings.TextScale = TextSize.StepFor(DeviceText.Scale());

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
            world.SetColorVision(_save.Settings.ColorVision);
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
