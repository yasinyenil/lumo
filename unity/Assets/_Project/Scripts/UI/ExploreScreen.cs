using System;
using System.Collections.Generic;
using Lumo.Core.Explore;
using Lumo.Game.Explore;
using Lumo.Game.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Lumo.UI
{
    /// <summary>
    /// The walking HUD (docs/v3/03 "HUD"): the goal card, the bag, the stick, the Light, context and help buttons,
    /// a marker over everything Lumo can use, short notices and what an islander says. It only shows: touches are
    /// read by <see cref="ExploreInput"/> at the same places, so nothing here takes a tap away from walking.
    /// Look: UI/Lumo.uss ("Explore HUD"). Every text is a loc key.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class ExploreScreen : MonoBehaviour
    {
        [SerializeField] TextAsset[] tables = new TextAsset[0];
        [SerializeField] StyleSheet styleSheet;
        [SerializeField] ExploreInput input;
        [SerializeField] ExploreDirector director;
        [SerializeField] Lantern lantern;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] Camera view;

        /// <summary>Markers of things this far from Lumo are shown; the nearest usable one is always shown.</summary>
        const float MarkRange = 15f;
        const float NoticeSeconds = 2.6f;
        const float SaySeconds = 5f;

        sealed class Mark
        {
            public VisualElement Root;
            public Glyph Glyph;
            public Icon Icon;
            public Label Name;
            public string Shown;
            public bool Seen;
        }

        LocTable _loc;
        VisualElement _root;
        /// <summary>Everything of the walking HUD that steps aside inside a Lantern Room.</summary>
        VisualElement _walk;
        VisualElement _marks;
        VisualElement _goal, _goalRow, _bag, _stick, _knob, _light, _use, _help, _notice, _say, _keys;
        Label _goalTitle, _goalText, _useLabel, _noticeText, _sayName, _sayText;
        Glyph _goalGlyph, _useGlyph, _noticeGlyph;
        Icon _useIcon;
        readonly Dictionary<IInteractable, Mark> _marksBy = new Dictionary<IInteractable, Mark>();
        readonly List<IInteractable> _gone = new List<IInteractable>();
        float _noticeUntil, _sayUntil;
        string _bagShown, _goalShown;

        public void Setup(TextAsset[] stringTables, StyleSheet sheet, ExploreInput exploreInput, ExploreDirector exploreDirector,
            Lantern light, PlayerInteractor use, Camera camera)
        {
            tables = stringTables;
            styleSheet = sheet;
            input = exploreInput;
            director = exploreDirector;
            lantern = light;
            interactor = use;
            view = camera;
        }

        string T(string key) => _loc.Get(key);

        void Start()
        {
            _loc = LocTable.Parse(Array.ConvertAll(tables, t => t.text));
            // The language setting arrives with the save (docs/v3/05 paket L); until then the device decides.
            _loc.Language = Application.systemLanguage == SystemLanguage.Turkish ? LocTable.Turkish : LocTable.English;

            _root = GetComponent<UIDocument>().rootVisualElement;
            if (_root == null)
            {
                Debug.LogError("[Explore] UIDocument has no root; run Lumo > Graybox > Create Explore Scene (v3) again.");
                enabled = false;
                return;
            }
            _root.style.position = Position.Absolute;
            _root.style.left = _root.style.right = _root.style.top = _root.style.bottom = 0f;
            _root.pickingMode = PickingMode.Ignore;
            _root.AddToClassList("lumo");
            if (styleSheet != null) _root.styleSheets.Add(styleSheet);

            Build();
            if (director != null)
            {
                director.Changed += OnChanged;
                director.Asked += OnAsked;
                director.TableOpened += OpenWorkshop;
            }
            ListenToRooms();
        }

        void OnDestroy()
        {
            ForgetRooms();
            if (director == null) return;
            director.Changed -= OnChanged;
            director.Asked -= OnAsked;
            director.TableOpened -= OpenWorkshop;
        }

        // ---------------------------------------------------------------------------------------------------- Layout

        void Build()
        {
            _walk = Ui.Box("screen");
            _root.Add(_walk);
            _marks = Ui.Box("screen");
            _walk.Add(_marks);

            _goal = Ui.Box("hud-goal");
            _goalTitle = Ui.Text("", "hud-goal__title");
            _goalRow = Ui.Box("row");
            _goalGlyph = new Glyph(null);
            _goalText = Ui.Text("", "hud-goal__text");
            _goalRow.Add(_goalGlyph);
            _goalRow.Add(_goalText);
            _goal.Add(_goalTitle);
            _goal.Add(_goalRow);
            _walk.Add(_goal);

            _bag = Ui.Box("hud-bag");
            _walk.Add(_bag);

            _help = Ui.Box("hud-btn", "hud-btn--help");
            _help.Add(new Icon(IconKind.Hint, Palette.Ink));
            _walk.Add(_help);

            _light = Ui.Box("hud-btn", "hud-btn--light");
            _light.Add(new Icon(IconKind.SunBright, Palette.Ink));
            _light.Add(Ui.Text(T("UI_EXPLORE_LIGHT"), "hud-btn__label"));
            _walk.Add(_light);

            _use = Ui.Box("hud-btn", "hud-btn--use", "hud-btn--hidden");
            _useGlyph = new Glyph(null);
            _useIcon = new Icon(IconKind.Reset, Palette.White);
            _useLabel = Ui.Text("", "hud-btn__label", "hud-btn__label--on-accent");
            _use.Add(_useGlyph);
            _use.Add(_useIcon);
            _use.Add(_useLabel);
            _walk.Add(_use);

            _stick = Ui.Box("hud-stick");
            _knob = Ui.Box("hud-stick__knob");
            _stick.Add(_knob);
            _stick.style.display = DisplayStyle.None;
            _walk.Add(_stick);

            _keys = Ui.Text(T("UI_EXPLORE_KEYS"), "hud-keys");
            _walk.Add(_keys);

            _say = Ui.Box("hud-say", "hud-say--hidden");
            _sayName = Ui.Text("", "dialogue__name");
            _sayText = Ui.Text("", "t-body");
            _say.Add(_sayName);
            _say.Add(_sayText);
            _root.Add(_say);

            _notice = Ui.Box("hud-notice", "hud-notice--hidden");
            _noticeGlyph = new Glyph(null);
            _noticeText = Ui.Text("", "hud-notice__text");
            _notice.Add(_noticeGlyph);
            _notice.Add(_noticeText);
            _root.Add(_notice);
        }

        // ---------------------------------------------------------------------------------------------------- Frame

        void Update()
        {
            if (_root == null) return;
            if (Time.unscaledTime > _noticeUntil) _notice.AddToClassList("hud-notice--hidden");
            if (Time.unscaledTime > _sayUntil) _say.AddToClassList("hud-say--hidden");
            if (InRoom)
            {
                UpdateRoom();
                return;
            }
            float unit = ExploreInput.Unit;
            float height = Screen.height / unit;

            // Buttons sit exactly where ExploreInput listens (it works in pixels from the bottom left).
            Place(_light, ExploreInput.LightCenter, ExploreInput.LightRadius, unit, height);
            Place(_use, ExploreInput.UseCenter, ExploreInput.UseRadius, unit, height);
            Place(_help, ExploreInput.HelpCenter, ExploreInput.HelpRadius, unit, height);
            Ui.SetClass(_light, "hud-btn--on", lantern != null && lantern.On);

            bool stick = input != null && input.StickActive;
            _stick.style.display = stick ? DisplayStyle.Flex : DisplayStyle.None;
            if (stick)
            {
                Place(_stick, input.StickOrigin, ExploreInput.StickRadius, unit, height);
                var push = (input.StickKnob - input.StickOrigin) / unit;
                _knob.style.translate = new Translate(push.x, -push.y);
            }
            // The key line is for a keyboard; a touch screen shows the buttons themselves.
            _keys.style.display = Keyboard.current != null && Touchscreen.current == null ? DisplayStyle.Flex : DisplayStyle.None;

            var current = interactor != null ? interactor.Current : null;
            if (WorkshopOpen) current = null;
            Ui.SetClass(_use, "hud-btn--hidden", current == null);
            if (current != null) ShowUse(current);

            if (director != null && director.State != null)
            {
                ShowGoal();
                ShowBag();
            }
            ShowMarks(current);
        }

        static void Place(VisualElement e, Vector2 pixelCenter, float pixelRadius, float unit, float panelHeight)
        {
            float r = pixelRadius / unit;
            e.style.left = pixelCenter.x / unit - r;
            e.style.top = panelHeight - pixelCenter.y / unit - r;
            e.style.width = e.style.height = r * 2f;
        }

        void ShowUse(IInteractable target)
        {
            bool turn = target.Kind == UseKind.Turn;
            _useIcon.style.display = turn ? DisplayStyle.Flex : DisplayStyle.None;
            _useGlyph.style.display = turn ? DisplayStyle.None : DisplayStyle.Flex;
            _useGlyph.Id = VerbGlyph(target.Kind);
            _useLabel.text = T(VerbKey(target.Kind));
        }

        static string VerbGlyph(UseKind kind)
        {
            switch (kind)
            {
                case UseKind.Pick: return Glyph.Pick;
                case UseKind.Talk: return Glyph.Talk;
                case UseKind.Give: return Glyph.Give;
                case UseKind.Mix: return Glyph.Mix;
                case UseKind.Enter: return Glyph.Room;
                default: return Glyph.Trail;
            }
        }

        static string VerbKey(UseKind kind)
        {
            switch (kind)
            {
                case UseKind.Pick: return "UI_EXPLORE_USE_PICK";
                case UseKind.Talk: return "UI_EXPLORE_USE_TALK";
                case UseKind.Give: return "UI_EXPLORE_USE_GIVE";
                case UseKind.Mix: return "UI_EXPLORE_USE_MIX";
                case UseKind.Turn: return "UI_EXPLORE_USE_TURN";
                case UseKind.Enter: return "UI_EXPLORE_USE_ENTER";
                default: return "UI_EXPLORE_USE_READ";
            }
        }

        void ShowGoal()
        {
            var goal = ExploreGuide.Goal(director.Island, director.State);
            string signature = goal.Kind + "|" + goal.Quest + "|" + goal.Item;
            if (signature == _goalShown) return;
            _goalShown = signature;

            _goalTitle.text = goal.Quest != null ? T(ExploreGuide.QuestKey(goal.Quest)) : T("UI_EXPLORE_GOAL_TITLE");
            string item = goal.Item != null ? T(ExploreGuide.ItemKey(goal.Item)) : null;
            switch (goal.Kind)
            {
                case ExploreGoalKind.Trail: _goalText.text = T(goal.Quest != null ? "UI_EXPLORE_GOAL_LIGHT" : "UI_EXPLORE_GOAL_TRAIL"); break;
                case ExploreGoalKind.Room: _goalText.text = T("UI_EXPLORE_GOAL_ROOM"); break;
                case ExploreGoalKind.Pick: _goalText.text = _loc.Get("UI_EXPLORE_GOAL_PICK", ("item", item)); break;
                case ExploreGoalKind.Craft: _goalText.text = _loc.Get("UI_EXPLORE_GOAL_CRAFT", ("item", item)); break;
                case ExploreGoalKind.Give:
                    // With nothing to hand over, the islander just has to be told.
                    _goalText.text = _loc.Get(item != null ? "UI_EXPLORE_GOAL_GIVE" : "UI_EXPLORE_GOAL_TALK", ("item", item), ("who", T(ExploreGuide.QuestKey(goal.Quest, "WHO"))));
                    break;
                default: _goalText.text = T("UI_EXPLORE_GOAL_DONE"); break;
            }
            _goalGlyph.Id = goal.Kind == ExploreGoalKind.Trail ? Glyph.Trail : goal.Kind == ExploreGoalKind.Room ? Glyph.Room
                : goal.Kind == ExploreGoalKind.Done ? Glyph.Give : goal.Item ?? Glyph.Talk;
        }

        void ShowBag()
        {
            var bag = director.State.Bag();
            string signature = "";
            foreach (var pair in bag) signature += pair.Key + pair.Value + ";";
            if (signature == _bagShown) return;
            _bagShown = signature;

            _bag.Clear();
            foreach (var pair in bag)
            {
                var chip = Ui.Box("chip", "hud-bag__chip");
                chip.Add(new Glyph(pair.Key));
                chip.Add(Ui.Text(pair.Value.ToString(), "chip__label"));
                _bag.Add(chip);
            }
            if (bag.Count == 0) _bag.Add(Ui.Text(T("UI_EXPLORE_BAG_EMPTY"), "hud-bag__empty"));
        }

        // ---------------------------------------------------------------------------------------------------- Markers

        void ShowMarks(IInteractable current)
        {
            foreach (var m in _marksBy.Values) m.Seen = false;
            if (view != null && interactor != null)
            {
                var lumo = interactor.transform.position;
                foreach (var item in LightField.Interactables)
                {
                    if (!item.CanUse) continue;
                    bool near = item == current;
                    // A mirror or a readable clue shows its marker only when Lumo stands at it; things to find show from afar.
                    bool far = item.Kind != UseKind.Turn && item.Kind != UseKind.Read;
                    var to = item.Position - lumo;
                    to.y = 0f;
                    if (!near && (!far || to.sqrMagnitude > MarkRange * MarkRange)) continue;
                    var point = item.MarkPoint;
                    if (view.WorldToViewportPoint(point).z <= 0f) continue;

                    if (!_marksBy.TryGetValue(item, out var mark)) _marksBy[item] = mark = NewMark();
                    mark.Seen = true;
                    Fill(mark, item);
                    Ui.SetClass(mark.Root, "mark--near", near);
                    var at = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, point, view);
                    mark.Root.style.translate = new Translate(at.x, at.y);
                }
            }
            _gone.Clear();
            foreach (var pair in _marksBy)
                if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (var item in _gone)
            {
                _marksBy[item].Root.RemoveFromHierarchy();
                _marksBy.Remove(item);
            }
        }

        Mark NewMark()
        {
            var mark = new Mark { Root = Ui.Box("mark") };
            var disc = Ui.Box("mark__disc");
            mark.Glyph = new Glyph(null);
            mark.Icon = new Icon(IconKind.Reset, Palette.Ink);
            disc.Add(mark.Glyph);
            disc.Add(mark.Icon);
            mark.Name = Ui.Text("", "mark__name");
            mark.Root.Add(disc);
            mark.Root.Add(Ui.Box("mark__tail"));
            mark.Root.Add(mark.Name);
            mark.Root.usageHints = UsageHints.DynamicTransform;
            _marks.Add(mark.Root);
            return mark;
        }

        void Fill(Mark mark, IInteractable item)
        {
            string subject = item.Subject;
            string signature = item.Kind + "|" + subject;
            if (signature == mark.Shown) return;
            mark.Shown = signature;

            bool turn = item.Kind == UseKind.Turn;
            mark.Icon.style.display = turn ? DisplayStyle.Flex : DisplayStyle.None;
            mark.Glyph.style.display = turn ? DisplayStyle.None : DisplayStyle.Flex;
            Ui.SetClass(mark.Root, "mark--give", item.Kind == UseKind.Give);
            switch (item.Kind)
            {
                case UseKind.Pick:
                    mark.Glyph.Id = subject;
                    mark.Name.text = T(ExploreGuide.ItemKey(subject));
                    break;
                case UseKind.Talk:
                case UseKind.Give:
                    // The islander's marker shows what they are waiting for.
                    mark.Glyph.Id = subject ?? Glyph.Talk;
                    mark.Name.text = subject != null ? T(ExploreGuide.ItemKey(subject)) : T(VerbKey(item.Kind));
                    break;
                case UseKind.Mix:
                    mark.Glyph.Id = Glyph.Mix;
                    mark.Name.text = T("UI_EXPLORE_TABLE");
                    break;
                case UseKind.Turn:
                    mark.Name.text = T("UI_EXPLORE_MIRROR");
                    break;
                case UseKind.Enter:
                    mark.Glyph.Id = Glyph.Room;
                    mark.Name.text = T("UI_EXPLORE_ROOM");
                    break;
                default:
                    mark.Glyph.Id = Glyph.Trail;
                    mark.Name.text = T(VerbKey(item.Kind));
                    break;
            }
        }

        // ---------------------------------------------------------------------------------------------------- Notices

        void OnChanged(WorldChange change)
        {
            // The table shows what it made itself.
            if (WorkshopOpen && (change.Kind == WorldChangeKind.ItemGained || change.Kind == WorldChangeKind.Crafted || change.Kind == WorldChangeKind.OddMix)) return;
            switch (change.Kind)
            {
                case WorldChangeKind.ClueFound: Notice(Glyph.Trail, T("UI_EXPLORE_NOTE_CLUE")); break;
                case WorldChangeKind.ZoneOpened: Notice(Glyph.Trail, T("UI_EXPLORE_NOTE_OPEN")); break;
                case WorldChangeKind.ZoneEntered: Notice(null, T(ExploreGuide.ZoneKey(change.Id))); break;
                case WorldChangeKind.ItemGained:
                    Notice(change.Id, _loc.Get("UI_EXPLORE_NOTE_ITEM", ("item", T(ExploreGuide.ItemKey(change.Id)))));
                    break;
                case WorldChangeKind.Crafted:
                    var recipe = director.Island.Recipe(change.Id);
                    string made = recipe != null ? recipe.Output : change.Id;
                    Notice(made, _loc.Get("UI_EXPLORE_NOTE_MADE", ("item", T(ExploreGuide.ItemKey(made)))));
                    break;
                case WorldChangeKind.OddMix: Notice(change.Id, T("UI_EXPLORE_NOTE_ODD")); break;
                case WorldChangeKind.RoomSolved: Notice(Glyph.Room, T("UI_EXPLORE_NOTE_ROOM")); break;
                case WorldChangeKind.QuestDone:
                    Say(T(ExploreGuide.QuestKey(change.Id, "WHO")), T(ExploreGuide.QuestKey(change.Id, "DONE")));
                    break;
            }
        }

        void OnAsked(QuestData quest) => Say(T(ExploreGuide.QuestKey(quest.Id, "WHO")), T(ExploreGuide.QuestKey(quest.Id, "ASK")));

        void Notice(string glyph, string text)
        {
            _noticeGlyph.Id = glyph;
            _noticeGlyph.style.display = glyph == null ? DisplayStyle.None : DisplayStyle.Flex;
            _noticeText.text = text;
            _notice.RemoveFromClassList("hud-notice--hidden");
            _noticeUntil = Time.unscaledTime + NoticeSeconds;
        }

        void Say(string who, string text)
        {
            _sayName.text = who;
            _sayText.text = text;
            _say.RemoveFromClassList("hud-say--hidden");
            _sayUntil = Time.unscaledTime + SaySeconds;
        }
    }
}
