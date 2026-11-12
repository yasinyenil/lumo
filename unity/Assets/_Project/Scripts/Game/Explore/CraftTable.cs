using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// The workshop table, gray-box version (docs/v3/05 paket D): the context button makes the first recipe the bag
    /// can make, otherwise it mixes what is carried into an Odd Mix. The real table lets the player choose.
    /// </summary>
    public sealed class CraftTable : MonoBehaviour, IInteractable
    {
        ExploreDirector _director;

        public Vector3 Position => transform.position;
        // Always usable: with too little in the bag it says so, instead of being a silent piece of furniture.
        public bool CanUse => _director != null && _director.State != null;
        public UseKind Kind => UseKind.Mix;
        public string Subject => null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 2f;

        public void Bind(ExploreDirector director) => _director = director;

        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void Use() => _director.MixCarried();
    }
}
