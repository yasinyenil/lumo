using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// A mirror standing in the world (docs/v3/01 "Yansıt"): while light falls on it, it sends a straight beam the
    /// way it faces. The context button turns it 45°. The beam lights receivers the lantern cannot reach.
    /// </summary>
    public sealed class WorldMirror : MonoBehaviour, ILightReceiver, IInteractable
    {
        [SerializeField] LineRenderer beam;
        [SerializeField] float range = 14f;
        [SerializeField] float width = 0.7f;

        int _litFrame = -1;
        LightHit _hit;
        Quaternion _target;

        public Vector3 LightPoint => transform.position;
        public Vector3 Position => transform.position;
        public bool CanUse => true;

        public void Setup(LineRenderer line) => beam = line;

        void Awake() => _target = transform.rotation;

        void OnEnable()
        {
            LightField.Receivers.Add(this);
            LightField.Interactables.Add(this);
        }

        void OnDisable()
        {
            LightField.Receivers.Remove(this);
            LightField.Interactables.Remove(this);
        }

        public void Lit(LightHit hit)
        {
            _litFrame = Time.frameCount;
            _hit = hit;
        }

        public void Use() => _target = Quaternion.Euler(0f, Mathf.Round(_target.eulerAngles.y / 45f) * 45f + 45f, 0f);

        void LateUpdate()
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _target, 360f * Time.deltaTime);

            // Lit this frame or the last one: lantern and mirrors update in no fixed order.
            bool lit = _litFrame >= Time.frameCount - 1;
            if (beam != null) beam.enabled = lit;
            if (!lit) return;

            var dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
            var end = LightField.ShineBeam(transform.position, dir, range, width, new LightHit(Time.deltaTime, _hit.Color, _hit.Intensity, transform.position), this);
            if (beam != null)
            {
                beam.SetPosition(0, transform.position + Vector3.up * 0.6f);
                beam.SetPosition(1, end + Vector3.up * 0.6f);
            }
        }
    }
}
