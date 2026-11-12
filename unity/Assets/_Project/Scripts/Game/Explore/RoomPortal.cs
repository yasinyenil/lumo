using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// The door of a Lantern Room in the walking world (docs/v3/01 "Fener Odası"): the context button goes in. Its
    /// lamp is dark until the room's puzzle has been solved, then it stays lit; the room can be played again.
    /// </summary>
    public sealed class RoomPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] string roomId;
        [SerializeField] GameObject lamp;

        ExploreDirector _director;

        public string RoomId => roomId;
        public Vector3 Position => transform.position;
        public bool CanUse => _director != null && _director.State != null && _director.State.CanEnter(roomId);
        public UseKind Kind => UseKind.Enter;
        public string Subject => null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 3.4f;

        public void Setup(string id, GameObject lampLight)
        {
            roomId = id;
            lamp = lampLight;
        }

        public void Bind(ExploreDirector director) => _director = director;

        void OnEnable() => LightField.Interactables.Add(this);
        void OnDisable() => LightField.Interactables.Remove(this);

        public void SetSolved(bool solved)
        {
            if (lamp != null && lamp.activeSelf != solved) lamp.SetActive(solved);
        }

        public void Use() => _director.EnterRoom(roomId);
    }
}
