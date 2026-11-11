using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>Picks the nearest usable thing around Lumo for the context button (docs/v3/03 "Bağlam düğmesi") and uses it.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] ExploreInput input;
        [SerializeField] float reach = 2.2f;

        /// <summary>What the context button would use now, or null: the button shows only when this is set.</summary>
        public IInteractable Current { get; private set; }

        public void Setup(ExploreInput exploreInput) => input = exploreInput;

        void Update()
        {
            Current = null;
            float best = reach * reach;
            foreach (var item in LightField.Interactables)
            {
                if (!item.CanUse) continue;
                var d = item.Position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > best) continue;
                best = d.sqrMagnitude;
                Current = item;
            }
            if (Current != null && input != null && input.UsePressed) Current.Use();
        }
    }
}
