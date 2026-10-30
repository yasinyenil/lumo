using UnityEngine;
using UnityEngine.Rendering;

namespace Lumo.Game.World
{
    /// <summary>
    /// The archipelago in the scene: finds islands, shows which are restored, picks an island under a tap and keeps
    /// the small ambient motions going (fish circling, the sea breathing). Built by Lumo → Game → Create Game Scene.
    /// </summary>
    public sealed class WorldDirector : MonoBehaviour
    {
        [SerializeField] WorldKit kit;
        [SerializeField] IslandProgress[] islands = new IslandProgress[0];
        [SerializeField] Transform sea;
        [SerializeField] Transform[] swimmers = new Transform[0];
        [SerializeField] ShoreView shore;
        [Tooltip("Global volume with the night look (darker, bluer); its weight fades in for Gece Bulmacaları.")]
        [SerializeField] Volume night;
        [Tooltip("Color correction for protan, deutan and tritan vision (docs/08), in that order; weight 1 when chosen.")]
        [SerializeField] Volume[] colorVision = new Volume[0];

        float _nightTarget;

        public WorldKit Kit => kit;

        /// <summary>Lumo's shore; null in a scene built before it existed (the game then hides it).</summary>
        public ShoreView Shore => shore;

        public void Setup(WorldKit worldKit, IslandProgress[] islandList, Transform seaPlane, Transform[] fish, ShoreView shoreView, Volume nightVolume,
            Volume[] colorVisionVolumes)
        {
            colorVision = colorVisionVolumes;
            kit = worldKit;
            islands = islandList;
            sea = seaPlane;
            swimmers = fish;
            shore = shoreView;
            night = nightVolume;
        }

        /// <summary>Settings.ColorVision: 0 off, 1 protan, 2 deutan, 3 tritan. The 3D world only; the UI keeps shapes and icons.</summary>
        public void SetColorVision(int mode)
        {
            for (int i = 0; i < colorVision.Length; i++)
                if (colorVision[i] != null) colorVision[i].weight = mode == i + 1 ? 1f : 0f;
        }

        /// <summary>Night falls (Gece Bulmacaları) or the evening comes back; the look fades over about a second.</summary>
        public void SetNight(bool on) => _nightTarget = on ? 1f : 0f;

        public IslandProgress Island(int island)
        {
            foreach (var i in islands)
                if (i != null && i.Island == island) return i;
            return null;
        }

        public Vector3 IslandCenter(int island) => Island(island)?.transform.position ?? Vector3.zero;

        /// <summary>Restored islands from the profile: <paramref name="restored"/>[i] for island i + 1.</summary>
        public void ApplyProgress(System.Func<int, bool> restored, bool animate)
        {
            foreach (var i in islands)
                if (i != null) i.Apply(restored(i.Island), animate);
        }

        /// <summary>The island whose ground is under a screen point, or 0.</summary>
        public int Pick(Camera cam, Vector2 screen)
        {
            if (cam == null) return 0;
            var ray = cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 2000f)) return 0;
            var island = hit.collider.GetComponentInParent<IslandProgress>();
            return island != null ? island.Island : 0;
        }

        /// <summary>The bounds that hold every island, for the overview camera.</summary>
        public Bounds Extent()
        {
            var b = new Bounds(transform.position, Vector3.zero);
            foreach (var i in islands)
                if (i != null) b.Encapsulate(new Bounds(i.transform.position, new Vector3(28f, 6f, 28f)));
            if (shore != null) b.Encapsulate(new Bounds(shore.Center, new Vector3(28f, 6f, 28f)));
            return b;
        }

        void Update()
        {
            if (night != null && !Mathf.Approximately(night.weight, _nightTarget))
                night.weight = Mathf.MoveTowards(night.weight, _nightTarget, Time.unscaledDeltaTime);
            float t = Time.time;
            if (sea != null) sea.position = new Vector3(sea.position.x, -0.55f + Mathf.Sin(t * 0.6f) * 0.05f, sea.position.z);
            for (int i = 0; i < swimmers.Length; i++)
                if (swimmers[i] != null) swimmers[i].localRotation = Quaternion.Euler(0f, t * (12f + i * 3f) * (i % 2 == 0 ? 1f : -1f), 0f);
        }
    }
}
