using Unity.Cinemachine;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// The walking camera (docs/v3/01): a fixed three-quarter view that follows Lumo by itself and looks a little
    /// ahead of where Lumo is going. The player never steers it. When something far away matters right now (where a
    /// mirror's beam ends), it pulls back and shifts so that point and Lumo are both on screen. It places a
    /// Cinemachine camera, so the brain can blend to a puzzle room or a scene shot later.
    /// </summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] CinemachineCamera cam;
        [SerializeField] PlayerMotor target;
        [SerializeField] float pitch = 50f;
        [SerializeField] float yaw;
        [SerializeField] float distance = 17f;
        [SerializeField] float maxDistance = 34f;
        [SerializeField] float lookAhead = 1.6f;
        [SerializeField] float smoothTime = 0.25f;

        static Vector3 _interest;
        static int _interestFrame = -10;

        Vector3 _focus, _velocity;
        float _distance, _distanceVelocity;

        public bool ReducedMotion { get; set; }

        /// <summary>Call every frame a far point should stay on screen together with Lumo; stop calling and the camera returns.</summary>
        public static void KeepInView(Vector3 point)
        {
            _interest = point;
            _interestFrame = Time.frameCount;
        }

        public void Setup(CinemachineCamera vcam, PlayerMotor player)
        {
            cam = vcam;
            target = player;
        }

        void Start()
        {
            if (target != null) _focus = target.transform.position;
            _distance = distance;
            _interestFrame = -10; // statics outlive a play session when domain reload is off
            Place();
        }

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            var player = target.transform.position;
            var want = player;
            float wantDistance = distance;

            if (_interestFrame >= Time.frameCount - 1)
            {
                // Frame the box around Lumo and the point, with room to spare.
                var rot = Quaternion.Euler(0f, yaw, 0f);
                var span = Quaternion.Inverse(rot) * (_interest - player);
                float tanV = Mathf.Tan(cam.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
                float tanH = tanV * Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height);
                float halfW = Mathf.Abs(span.x) * 0.5f + 3f;
                float halfD = Mathf.Abs(span.z) * 0.5f * Mathf.Sin(pitch * Mathf.Deg2Rad) + 3f;
                wantDistance = Mathf.Clamp(Mathf.Max(halfW / tanH, halfD / tanV), distance, maxDistance);
                want = (player + _interest) * 0.5f;
            }
            else if (!ReducedMotion) want += target.Heading * (lookAhead * Mathf.Clamp01(target.Speed / 3f));

            _focus = Vector3.SmoothDamp(_focus, want, ref _velocity, smoothTime);
            _distance = Mathf.SmoothDamp(_distance, wantDistance, ref _distanceVelocity, 0.35f);
            Place();
        }

        void Place()
        {
            if (cam == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(_focus + Vector3.up * 0.6f - rot * Vector3.forward * _distance, rot);
        }
    }
}
