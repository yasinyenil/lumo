using System.Collections.Generic;
using Lumo.Core.Explore;
using UnityEngine;
using UnityEngine.AI;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// The walkable ground for tap-to-walk (docs/v3/04): a NavMesh built at load from the island's colliders, so there
    /// is nothing to bake or to forget to rebake when a scene changes. A gray-box island builds in a few
    /// milliseconds. It is built again when a zone opens, because the gate that stood in the way is gone.
    /// Uses the engine's own AI module; no package and no SDK.
    /// </summary>
    public sealed class ExploreNav : MonoBehaviour
    {
        [SerializeField] ExploreDirector director;
        [SerializeField] float agentRadius = 0.45f;
        [SerializeField] float agentHeight = 1.2f;
        [SerializeField] float agentClimb = 0.3f;
        [Tooltip("Seconds after a zone opens before the ground is built again: the gate needs to get out of the way.")]
        [SerializeField] float reopenDelay = 1.2f;

        static readonly Bounds Everything = new Bounds(Vector3.zero, new Vector3(1000f, 200f, 1000f));

        NavMeshData _data;
        NavMeshDataInstance _instance;
        readonly List<NavMeshBuildSource> _sources = new List<NavMeshBuildSource>();

        public void Setup(ExploreDirector exploreDirector) => director = exploreDirector;

        void Start()
        {
            Build();
            if (director != null) director.Changed += OnChanged;
        }

        void OnDestroy()
        {
            if (director != null) director.Changed -= OnChanged;
            _instance.Remove();
        }

        void OnChanged(WorldChange change)
        {
            if (change.Kind != WorldChangeKind.ZoneOpened) return;
            CancelInvoke(nameof(Build));
            Invoke(nameof(Build), reopenDelay);
        }

        public void Build()
        {
            // Every layer: the invisible rails are on Ignore Raycast, and they are exactly what must fence the ground.
            NavMeshBuilder.CollectSources(Everything, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), _sources);
            // Triggers are zones, not ground; Lumo is not an obstacle to Lumo.
            _sources.RemoveAll(s => s.component is CharacterController || (s.component is Collider c && c.isTrigger));

            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = agentClimb;

            var data = NavMeshBuilder.BuildNavMeshData(settings, _sources, Everything, Vector3.zero, Quaternion.identity);
            if (data == null)
            {
                Debug.LogError("[Explore] The walkable ground could not be built; tap-to-walk is off.");
                return;
            }
            _instance.Remove();
            _data = data;
            _instance = NavMesh.AddNavMeshData(_data);
        }
    }
}
