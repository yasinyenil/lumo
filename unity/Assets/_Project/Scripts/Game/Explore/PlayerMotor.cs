using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Walks and runs Lumo with a CharacterController (docs/v3/01). Movement is relative to the camera, so "up" on the
    /// stick is always away from the player. There is no falling: stepping below the water line puts Lumo back on the
    /// last safe spot. Presentation only; nothing here touches the saved state (docs/v3/04).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] ExploreInput input;
        [SerializeField] Transform view;
        [SerializeField] Transform body;
        [SerializeField] float waterLine = -0.6f;

        CharacterController _cc;
        float _speed, _fall, _safeTimer;
        Vector3 _heading = Vector3.forward, _safe, _steer;
        float _steerPush;
        int _steerFrame = -10;

        public float Speed => _speed;
        public bool Running => _speed > Locomotion.WalkSpeed + 0.2f;
        /// <summary>The way Lumo faces, flat on the ground.</summary>
        public Vector3 Heading => _heading;

        public void Setup(ExploreInput exploreInput, Transform cameraView, Transform visual)
        {
            input = exploreInput;
            view = cameraView;
            body = visual;
        }

        /// <summary>
        /// Walks Lumo this frame without the stick (tap-to-walk): a flat world direction and a push of 0..1.
        /// Call it every frame of the walk; the stick, when touched, wins.
        /// </summary>
        public void Steer(Vector3 direction, float push)
        {
            _steer = Flat(direction);
            _steerPush = Mathf.Clamp01(push);
            _steerFrame = Time.frameCount;
        }

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _safe = transform.position;
            if (transform.forward.sqrMagnitude > 0f) _heading = Flat(transform.forward);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var stick = input != null ? input.Move : Vector2.zero;
            float push = stick.magnitude;

            if (push >= Locomotion.DeadZone)
            {
                var fwd = view != null ? Flat(view.forward) : Vector3.forward;
                var right = new Vector3(fwd.z, 0f, -fwd.x);
                var want = (right * stick.x + fwd * stick.y).normalized;
                _heading = Vector3.RotateTowards(_heading, want, 12f * dt, 0f);
            }
            // This frame or the last: the walker and the motor update in no fixed order.
            else if (_steerFrame >= Time.frameCount - 1)
            {
                push = _steerPush;
                _heading = Vector3.RotateTowards(_heading, _steer, 12f * dt, 0f);
            }
            _speed = Locomotion.Approach(_speed, Locomotion.TargetSpeed(push), dt);

            _fall = _cc.isGrounded ? -2f : _fall - 20f * dt;
            _cc.Move((_heading * _speed + Vector3.up * _fall) * dt);

            if (body != null)
            {
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(_heading), 14f * dt);
                // A little hop while moving stands in for the walk cycle until there is an animation.
                float hop = _speed > 0.1f ? Mathf.Abs(Mathf.Sin(Time.time * (Running ? 14f : 9f))) * (Running ? 0.16f : 0.08f) : 0f;
                body.localPosition = new Vector3(0f, hop, 0f);
            }

            if (transform.position.y < waterLine) Respawn();
            else if (_cc.isGrounded && (_safeTimer += dt) > 0.5f)
            {
                _safeTimer = 0f;
                _safe = transform.position;
            }
        }

        void Respawn()
        {
            _cc.enabled = false;
            transform.position = _safe + Vector3.up * 0.2f;
            _cc.enabled = true;
            _speed = 0f;
            _fall = 0f;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }
    }
}
