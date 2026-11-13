using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>The workshop table (docs/v3/01 "Atölye"): the context button opens the workshop panel, where the mixing happens.</summary>
    public sealed class CraftTable : MonoBehaviour, IInteractable
    {
        ExploreDirector _director;

        public Vector3 Position => transform.position;
        public bool CanUse => _director != null && _director.State != null;
        public UseKind Kind => UseKind.Mix;
        public string Subject => null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 2f;

        public void Bind(ExploreDirector director) => _director = director;

        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void Use() => _director.OpenTable();
    }
}
