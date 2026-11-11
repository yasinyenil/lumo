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
        public bool CanUse => _director != null && _director.State != null && _director.CanMixCarried;

        public void Bind(ExploreDirector director) => _director = director;

        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void Use() => _director.MixCarried();
    }
}
