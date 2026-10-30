using Lumo.Game.Fx;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// "Lumo'nun Kıyısı" in the world (docs/12): the small beach west of Red Coral where Lumo was born (docs/02 CIN_00,
    /// the old broken lamp lies in the sand). Lumo stands in the middle in the costume the player chose; eight spots
    /// around hold the decorations. Presentation only: what stands where comes from Lumo.Core.Shore. The ground and the
    /// spots are built with the scene (Lumo → Game → Create Game Scene); decorations, markers and Lumo are made here.
    /// </summary>
    public sealed class ShoreView : MonoBehaviour
    {
        [SerializeField] WorldKit kit;
        [SerializeField] Transform[] slots = new Transform[0];
        [SerializeField] Transform lumoSpot;

        readonly TweenSet _tweens = new TweenSet();
        readonly RaycastHit[] _hits = new RaycastHit[16];
        string[] _shown = new string[0];
        GameObject[] _items = new GameObject[0];
        Renderer[] _markers = new Renderer[0];
        Transform _lumo;
        GameObject _accessory;
        string _costume;
        Material _markerIdle, _markerSelected;

        public int SlotCount => slots.Length;
        public Vector3 Center => transform.position;
        public bool ReducedMotion { get; set; }

        public void Setup(WorldKit worldKit, Transform[] spots, Transform lumo)
        {
            kit = worldKit;
            slots = spots;
            lumoSpot = lumo;
        }

        void Awake()
        {
            _shown = new string[slots.Length];
            _items = new GameObject[slots.Length];
            _markers = new Renderer[slots.Length];
            if (kit == null) return;
            _markerIdle = kit.Colored(kit.beam, new Color(1f, 0.9f, 0.6f, 0.35f));
            _markerSelected = kit.Colored(kit.beam, new Color(1f, 0.6f, 0.95f, 0.9f));
            for (int i = 0; i < slots.Length; i++)
                _markers[i] = Part(slots[i], "Marker", Props.MarkRing(), _markerIdle, 1.3f).GetComponent<Renderer>();

            if (lumoSpot != null)
            {
                _lumo = new GameObject("Lumo").transform;
                _lumo.SetParent(lumoSpot, false);
                Part(_lumo, "Body", Props.LumoBody(), kit.Colored(kit.glow, Pal.Of(Pal.LumoYellow)), 1f);
                Part(_lumo, "Face", Props.LumoFace(), kit.atlas, 1f);
            }
        }

        GameObject Part(Transform parent, string name, Mesh mesh, Material mat, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveGI = ReceiveGI.LightProbes;
            return go;
        }

        /// <summary>
        /// Shows <paramref name="layout"/> (Shore.Layout) and Lumo's costume; spots that changed pop in.
        /// <paramref name="selected"/> rings the spot the player is choosing for, or -1.
        /// </summary>
        public void Show(string[] layout, string costume, int selected)
        {
            if (kit == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                string id = i < layout.Length ? layout[i] ?? "" : "";
                if (id != (_shown[i] ?? ""))
                {
                    if (_items[i] != null) Destroy(_items[i]);
                    _items[i] = null;
                    var (mesh, scale) = Wearables.ShoreItem(id);
                    if (mesh != null)
                    {
                        _items[i] = Part(slots[i], "Item", mesh, kit.atlas, scale);
                        _items[i].transform.localRotation = Quaternion.Euler(0f, i * 47f % 360f, 0f);
                        if (!ReducedMotion && _shown[i] != null) _tweens.Pop(_items[i].transform, 0.35f, 0.4f);
                    }
                    _shown[i] = id;
                }
                _markers[i].enabled = id == "" || i == selected;
                _markers[i].sharedMaterial = i == selected ? _markerSelected : _markerIdle;
            }

            if (_lumo != null && costume != _costume)
            {
                if (_accessory != null) Destroy(_accessory);
                var mesh = Wearables.Costume(costume);
                _accessory = mesh != null ? Part(_lumo, "Costume", mesh, kit.atlas, 1f) : null;
                if (!ReducedMotion && _costume != null) _tweens.Pop(_lumo, 0.25f, 0.4f);
                _costume = costume;
            }
        }

        /// <summary>The spot under a screen point, or -1.</summary>
        public int SlotAt(Camera cam, Vector2 screen)
        {
            if (cam == null) return -1;
            int n = Physics.RaycastNonAlloc(cam.ScreenPointToRay(screen), _hits, 2000f);
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int h = 0; h < n; h++)
                for (int i = 0; i < slots.Length; i++)
                    if (_hits[h].collider.transform == slots[i] && _hits[h].distance < bestDistance)
                    {
                        best = i;
                        bestDistance = _hits[h].distance;
                    }
            return best;
        }

        /// <summary>Whether a screen point is on the beach at all (the map opens the shore from a tap on it).</summary>
        public bool Contains(Camera cam, Vector2 screen)
        {
            if (cam == null) return false;
            int n = Physics.RaycastNonAlloc(cam.ScreenPointToRay(screen), _hits, 2000f);
            for (int h = 0; h < n; h++)
                if (_hits[h].collider.transform.IsChildOf(transform)) return true;
            return false;
        }

        void Update()
        {
            _tweens.Tick(Time.unscaledDeltaTime);
            // Lumo bobs a little, the way it floats on the title screen.
            if (_lumo != null && !ReducedMotion) _lumo.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2f) * 0.06f, 0f);
        }
    }
}
