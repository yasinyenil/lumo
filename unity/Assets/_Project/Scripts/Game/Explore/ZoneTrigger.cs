using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>A trigger volume covering a zone: walking in reports "entered" to the rules.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ZoneTrigger : MonoBehaviour
    {
        [SerializeField] string zoneId;

        ExploreDirector _director;

        public void Setup(string zone) => zoneId = zone;

        public void Bind(ExploreDirector director) => _director = director;

        void OnTriggerEnter(Collider other)
        {
            if (_director != null && other.GetComponent<PlayerMotor>() != null) _director.Report(WorldEvent.Enter(zoneId));
        }
    }
}
