using Unity.Cinemachine;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// The walking camera (docs/v3/01): a fixed three-quarter view that follows Lumo by itself and looks a little
    /// ahead of where Lumo is going. The player never steers it. It places a Cinemachine camera, so the brain can
    /// blend to a puzzle room or a scene shot later.
    /// </summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] CinemachineCamera cam;
        [SerializeField] PlayerMotor target;
        [SerializeField] float pitch = 50f;
        [SerializeField] float yaw;
        [SerializeField] float distance = 17f;
        [SerializeField] float lookAhead = 1.6f;
        [SerializeField] float smoothTime = 0.25f;

        Vector3 _focus, _velocity;

        public bool ReducedMotion { get; set; }

        public void Setup(CinemachineCamera vcam, PlayerMotor player)
        {
            cam = vcam;
            target = player;
        }

        void Start()
        {
            if (target != null) _focus = target.transform.position;
            Place();
        }

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            var want = target.transform.position;
            if (!ReducedMotion) want += target.Heading * (lookAhead * Mathf.Clamp01(target.Speed / 3f));
            _focus = Vector3.SmoothDamp(_focus, want, ref _velocity, smoothTime);
            Place();
        }

        void Place()
        {
            if (cam == null) return;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.SetPositionAndRotation(_focus + Vector3.up * 0.6f - rot * Vector3.forward * distance, rot);
        }
    }
}
