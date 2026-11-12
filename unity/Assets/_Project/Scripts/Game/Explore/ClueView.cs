using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// A clue in the world (docs/v3/01 "İpucu sistemi"). Hidden clues are not there. A ready clue that needs light
    /// shimmers only while light is on it and is found after a short moment in the light; one that does not is found
    /// with the context button. A found clue stays glowing and points on. The rules are in WorldState; this only shows.
    /// </summary>
    public sealed class ClueView : MonoBehaviour, ILightReceiver, IInteractable
    {
        [SerializeField] string clueId;
        [SerializeField] Renderer mark;
        [SerializeField] Color color = new Color(0.72f, 0.78f, 1f);
        [SerializeField] float seconds = 0.35f;

        ExploreDirector _director;
        Material _material;
        ClueStatus _status;
        bool _needsLight;
        float _progress, _hint;
        int _litFrame = -1;
        Vector3 _scale;

        public string ClueId => clueId;
        public Vector3 LightPoint => transform.position;
        public Vector3 Position => transform.position;
        public bool CanUse => _status == ClueStatus.Ready && !_needsLight;
        public UseKind Kind => UseKind.Read;
        public string Subject => null;
        public Vector3 MarkPoint => transform.position + Vector3.up * 0.9f;

        public void Setup(string id, Renderer renderer)
        {
            clueId = id;
            mark = renderer;
        }

        public void Bind(ExploreDirector director, bool needsLight)
        {
            _director = director;
            _needsLight = needsLight;
        }

        void Awake()
        {
            _scale = transform.localScale;
            if (mark != null) _material = mark.material;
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

        public void SetStatus(ClueStatus status)
        {
            _status = status;
            if (status != ClueStatus.Ready) _progress = 0f;
        }

        /// <summary>Help, step 1: the clue pulses for a few seconds even without light on it.</summary>
        public void Hint() => _hint = 4f;

        public void Lit(LightHit hit)
        {
            _litFrame = Time.frameCount;
            if (_status != ClueStatus.Ready || !_needsLight || _director == null) return;
            _progress += hit.Seconds;
            if (_progress >= seconds) _director.Report(WorldEvent.Light(clueId));
        }

        public void Use()
        {
            if (CanUse && _director != null) _director.Report(WorldEvent.Interact(clueId));
        }

        void LateUpdate()
        {
            bool lit = _litFrame >= Time.frameCount - 1;
            if (!lit && _status == ClueStatus.Ready) _progress = Mathf.Max(0f, _progress - Time.deltaTime);
            if (_hint > 0f) _hint -= Time.deltaTime;

            float alpha;
            if (_status == ClueStatus.Found) alpha = 0.9f;
            else if (_status == ClueStatus.Hidden) alpha = 0f;
            else if (!_needsLight) alpha = 0.7f;
            else alpha = lit ? Mathf.Lerp(0.25f, 0.9f, _progress / seconds) : 0f;

            float pulse = 1f;
            if (_hint > 0f && _status == ClueStatus.Ready)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
                alpha = Mathf.Max(alpha, 0.35f + 0.45f * wave);
                pulse = 1f + 0.25f * wave;
            }

            if (mark == null) return;
            mark.enabled = alpha > 0.01f;
            transform.localScale = _scale * pulse;
            if (_material != null) _material.SetColor(BaseColor, new Color(color.r, color.g, color.b, alpha));
        }

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }
}
