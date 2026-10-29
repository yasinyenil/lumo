using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// An island's transformation (docs/02 "Dünyayı iyileştir"): under the Gray Fog its colors are faded, the lamp is
    /// dark and fog drifts around it; once its last level is solved the lighthouse burns, colors return, flowers open and
    /// fish come back. Presentation only: whether an island is restored comes from Progression.
    /// </summary>
    public sealed class IslandProgress : MonoBehaviour
    {
        [SerializeField] int island;
        [SerializeField] WorldKit kit;
        [Tooltip("Static island meshes that swap between the color and the faded atlas.")]
        [SerializeField] Renderer[] environment = new Renderer[0];
        [SerializeField] Renderer lampRoom;
        [SerializeField] Light lighthouseLight;
        [SerializeField] GameObject life;
        [SerializeField] GameObject fog;
        [SerializeField] Transform puzzleAnchor;
        [SerializeField] Transform spinner;

        float _glow;
        bool _restored;
        Material _lamp;

        public int Island => island;
        public Transform PuzzleAnchor => puzzleAnchor;
        public bool Restored => _restored;

        public void Setup(int islandNumber, WorldKit worldKit, Renderer[] env, Renderer lamp, Light light, GameObject lifeRoot,
            GameObject fogRoot, Transform anchor, Transform spinning)
        {
            island = islandNumber;
            kit = worldKit;
            environment = env;
            lampRoom = lamp;
            lighthouseLight = light;
            life = lifeRoot;
            fog = fogRoot;
            puzzleAnchor = anchor;
            spinner = spinning;
        }

        /// <summary>Shows the island as restored or still in the fog; with <paramref name="animate"/> the lamp fades in.</summary>
        public void Apply(bool restored, bool animate)
        {
            _restored = restored;
            if (kit != null)
                foreach (var r in environment)
                    if (r != null) r.sharedMaterial = restored ? kit.atlas : kit.atlasFaded;
            if (life != null) life.SetActive(restored);
            if (fog != null) fog.SetActive(!restored);
            if (!animate) _glow = restored ? 1f : 0f;
            UpdateLamp();
        }

        void UpdateLamp()
        {
            if (lampRoom != null && kit != null)
            {
                var c = Color.Lerp(new Color(0.35f, 0.33f, 0.4f), new Color(1f, 0.86f, 0.45f), _glow);
                if (_lamp == null) lampRoom.sharedMaterial = _lamp = kit.Own(kit.glow, c);
                else WorldKit.SetColor(_lamp, c);
            }
            if (lighthouseLight != null)
            {
                lighthouseLight.enabled = _glow > 0.01f;
                lighthouseLight.intensity = 2.5f * _glow;
            }
        }

        void Update()
        {
            float target = _restored ? 1f : 0f;
            if (!Mathf.Approximately(_glow, target))
            {
                _glow = Mathf.MoveTowards(_glow, target, Time.deltaTime * 0.6f);
                UpdateLamp();
            }
            if (spinner != null && _restored) spinner.Rotate(0f, 0f, Time.deltaTime * 25f, Space.Self);
        }
    }
}
