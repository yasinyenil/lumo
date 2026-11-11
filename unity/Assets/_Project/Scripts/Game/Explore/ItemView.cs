using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>A place where an ingredient is picked up with the context button (docs/v3/01 "Topla"). It never runs out.</summary>
    public sealed class ItemView : MonoBehaviour, IInteractable
    {
        [SerializeField] string spawnId;

        ExploreDirector _director;
        Vector3 _rest;

        public string SpawnId => spawnId;
        public Vector3 Position => transform.position;
        public bool CanUse => _director != null && _director.State != null && _director.State.CanPick(spawnId);

        public void Setup(string id) => spawnId = id;
        public void Bind(ExploreDirector director) => _director = director;

        void Awake() => _rest = transform.localPosition;
        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void Use() => _director.Report(WorldEvent.Pick(spawnId));

        void Update() => transform.localPosition = _rest + Vector3.up * (0.08f * Mathf.Sin(Time.time * 2.5f + _rest.x));
    }
}
