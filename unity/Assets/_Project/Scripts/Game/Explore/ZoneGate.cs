using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>The way into a zone: closed until the rules open the zone, then it sinks into the ground and stays open.</summary>
    public sealed class ZoneGate : MonoBehaviour
    {
        [SerializeField] string zoneId;
        [SerializeField] float sink = 3f;

        Vector3 _closed;
        bool _open;

        public string ZoneId => zoneId;

        public void Setup(string zone) => zoneId = zone;

        void Awake() => _closed = transform.localPosition;

        public void SetOpen(bool open, bool instant)
        {
            _open = open;
            if (instant) transform.localPosition = Target;
        }

        Vector3 Target => _open ? _closed + Vector3.down * sink : _closed;

        void Update()
        {
            if (transform.localPosition != Target)
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, Target, sink / 0.8f * Time.deltaTime);
        }
    }
}
