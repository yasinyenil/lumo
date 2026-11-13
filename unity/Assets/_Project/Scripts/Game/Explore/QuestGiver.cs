using Lumo.Core.Explore;
using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>An islander with a quest: the context button hands it in, or has them say what they still need.</summary>
    public sealed class QuestGiver : MonoBehaviour, IInteractable
    {
        [SerializeField] string questId;

        ExploreDirector _director;

        public string QuestId => questId;
        public Vector3 Position => transform.position;
        public bool CanUse => _director != null && _director.State != null && !_director.State.IsDone(questId);

        public UseKind Kind => _director != null && _director.State != null && _director.State.CanFinish(questId) ? UseKind.Give : UseKind.Talk;
        public string Subject => _director != null && _director.Island != null ? ExploreGuide.FirstItem(_director.Island.Quest(questId)) : null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 2.3f;

        public void Setup(string id) => questId = id;
        public void Bind(ExploreDirector director) => _director = director;

        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void Use()
        {
            if (_director.State.CanFinish(questId)) _director.Report(WorldEvent.Quest(questId));
            else _director.Ask(questId);
        }
    }
}
