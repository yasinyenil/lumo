using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// A mirror standing in the world (docs/v3/01 "Yansıt"): while light falls on it, it sends a straight beam the
    /// way it faces. The context button turns it 45°. The beam lights receivers the lantern cannot reach. The beam
    /// grows out from the mirror, its end is marked with a glow on whatever it reaches, and the camera is asked to
    /// keep that end in view.
    /// </summary>
    public sealed class WorldMirror : MonoBehaviour, ILightReceiver, IInteractable
    {
        [SerializeField] LineRenderer beam;
        [SerializeField] Transform endMark;
        [SerializeField] float range = 14f;
        [SerializeField] float width = 0.7f;
        [SerializeField] float growSpeed = 40f;

        int _litFrame = -1;
        LightHit _hit;
        Quaternion _target;
        float _shown;
        Vector3 _markScale = Vector3.one;

        public Vector3 LightPoint => transform.position;
        public Vector3 Position => transform.position;
        public bool CanUse => true;
        public UseKind Kind => UseKind.Turn;
        public string Subject => null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 2.5f;

        public void Setup(LineRenderer line, Transform mark)
        {
            beam = line;
            endMark = mark;
        }

        void Awake()
        {
            _target = transform.rotation;
            if (endMark != null) _markScale = endMark.localScale;
        }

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
            if (endMark != null) endMark.gameObject.SetActive(lit);
            if (!lit)
            {
                _shown = 0f;
                return;
            }

            var dir = transform.forward;
            dir.y = 0f;
            dir.Normalize();
            var end = LightField.ShineBeam(transform.position, dir, range, width, new LightHit(Time.deltaTime, _hit.Color, _hit.Intensity, transform.position), this);

            // The drawn beam runs out to its end, so the eye follows it there.
            float length = (end - transform.position).magnitude;
            _shown = Mathf.Min(length, _shown + growSpeed * Time.deltaTime);
            var tip = transform.position + dir * _shown;
            if (beam != null)
            {
                beam.SetPosition(0, transform.position + Vector3.up * 0.6f);
                beam.SetPosition(1, tip + Vector3.up * 0.6f);
            }
            if (endMark != null)
            {
                endMark.position = tip + Vector3.up * 0.08f;
                endMark.localScale = _markScale * (1f + 0.15f * Mathf.Sin(Time.time * 6f));
            }
            FollowCamera.KeepInView(tip);
        }
    }
}
