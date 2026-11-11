using Lumo.Core.Explore;
using Lumo.Game.Explore;
using UnityEngine;

namespace Lumo.Game.Dev
{
    /// <summary>
    /// Gray-box HUD for the v3 walking prototype (docs/v3/05 V3-1): the stick, the Light, context and help buttons and
    /// a line of state. Dev-only, so its labels are not localized; the real HUD (docs/v3/03) replaces it.
    /// </summary>
    public sealed class ExploreHud : MonoBehaviour
    {
        [SerializeField] ExploreInput input;
        [SerializeField] ExploreDirector director;
        [SerializeField] Lantern lantern;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerInteractor interactor;

        Texture2D _disc;
        GUIStyle _label, _center;
        string _toast;
        float _toastUntil;

        public void Setup(ExploreInput exploreInput, ExploreDirector exploreDirector, Lantern light, PlayerMotor player, PlayerInteractor use)
        {
            input = exploreInput;
            director = exploreDirector;
            lantern = light;
            motor = player;
            interactor = use;
        }

        void Start()
        {
            if (director == null) return;
            director.Changed += OnChanged;
            director.Asked += OnAsked;
        }

        void OnAsked(QuestData quest) => Toast("\"Bring me: " + string.Join(", ", quest.Needs) + "\"");

        void OnDestroy()
        {
            if (director == null) return;
            director.Changed -= OnChanged;
            director.Asked -= OnAsked;
        }

        void OnChanged(WorldChange change)
        {
            switch (change.Kind)
            {
                case WorldChangeKind.ClueFound: Toast("Clue found: " + change.Id); break;
                case WorldChangeKind.ZoneOpened: Toast("The way to '" + change.Id + "' is open!"); break;
                case WorldChangeKind.ZoneEntered: Toast("Entered: " + change.Id); break;
                case WorldChangeKind.ItemGained: Toast("+ " + change.Id); break;
                case WorldChangeKind.Crafted: Toast("Made: " + change.Id + "!"); break;
                case WorldChangeKind.OddMix: Toast("Odd Mix! (" + change.Id + ")"); break;
                case WorldChangeKind.QuestDone: Toast("Quest done: " + change.Id); break;
            }
        }

        void Toast(string text)
        {
            _toast = text;
            _toastUntil = Time.time + 2.5f;
        }

        void OnGUI()
        {
            if (_disc == null) _disc = Disc(64);
            float u = ExploreInput.Unit;
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            }
            _label.fontSize = Mathf.RoundToInt(26 * u);
            _center.fontSize = Mathf.RoundToInt(30 * u);

            if (input != null && input.StickActive)
            {
                Circle(input.StickOrigin, ExploreInput.StickRadius, new Color(1f, 1f, 1f, 0.18f));
                Circle(input.StickKnob, ExploreInput.StickRadius * 0.4f, new Color(1f, 1f, 1f, 0.5f));
            }

            bool on = lantern != null && lantern.On;
            Circle(ExploreInput.LightCenter, ExploreInput.LightRadius, on ? new Color(1f, 0.78f, 0.25f, 0.9f) : new Color(1f, 1f, 1f, 0.35f), "LIGHT");
            if (interactor != null && interactor.Current != null)
                Circle(ExploreInput.UseCenter, ExploreInput.UseRadius, new Color(0.42f, 0.36f, 0.9f, 0.85f), "USE");
            Circle(ExploreInput.HelpCenter, ExploreInput.HelpRadius, new Color(1f, 1f, 1f, 0.35f), "?");

            if (director != null && director.State != null)
            {
                string gait = motor == null || motor.Speed < 0.1f ? "standing" : motor.Running ? "running" : "walking";
                string state = director.State.IsComplete ? "island complete!" : $"clues {director.State.Found.Count}/{director.Island.Clues.Count}";
                GUI.color = Color.white;
                GUI.Label(new Rect(30 * u, 24 * u, Screen.width, 40 * u), $"zone: {director.State.Zone}   {state}   {gait}", _label);
                var bag = director.State.Bag();
                string carried = bag.Count == 0 ? "empty" : string.Join("  ", bag.ConvertAll(p => p.Key + " x" + p.Value));
                GUI.Label(new Rect(30 * u, 100 * u, Screen.width, 40 * u), $"bag: {carried}   odd mixes: {director.State.OddMixes.Count}", _label);
                GUI.Label(new Rect(30 * u, 62 * u, Screen.width, 40 * u), "WASD move (Shift walk) · Space light · IJKL aim · E use · H help", _label);
            }

            if (_toast != null && Time.time < _toastUntil)
            {
                GUI.color = new Color(1f, 0.9f, 0.5f);
                GUI.Label(new Rect(0, 160 * u, Screen.width, 50 * u), _toast, _center);
            }
            GUI.color = Color.white;
        }

        void Circle(Vector2 center, float radius, Color color, string text = null)
        {
            // IMGUI's origin is top left; input uses bottom left.
            var rect = new Rect(center.x - radius, Screen.height - center.y - radius, radius * 2f, radius * 2f);
            GUI.color = color;
            GUI.DrawTexture(rect, _disc);
            if (text == null) return;
            GUI.color = new Color(0.12f, 0.1f, 0.2f);
            GUI.Label(rect, text, _center);
        }

        static Texture2D Disc(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
            tex.Apply();
            return tex;
        }
    }
}
