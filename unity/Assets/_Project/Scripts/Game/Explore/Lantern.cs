using Lumo.Core;
using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Lumo's lantern, the game's one verb (docs/v3/01 "Fener"). On or off; it points where Lumo faces, or where the
    /// player aims by dragging the Light button, locked to 45° steps. Whatever is inside the cone and not behind a
    /// wall gets lit every frame. It is the only real-time light in the scene.
    /// </summary>
    public sealed class Lantern : MonoBehaviour
    {
        [SerializeField] ExploreInput input;
        [SerializeField] PlayerMotor motor;
        [SerializeField] Transform view;
        [SerializeField] Light spot;
        [SerializeField] MeshFilter cone;
        [SerializeField] float range = 7f;
        [SerializeField] float halfAngle = 25f;

        Vector3 _aim = Vector3.forward;
        bool _aimHeld;

        public bool On { get; private set; }
        public Vector3 Direction => _aim;
        public LightColor Tint { get; set; } = LightColor.White;
        public Intensity Intensity { get; set; } = Intensity.Bright;

        public void Setup(ExploreInput exploreInput, PlayerMotor player, Transform cameraView, Light spotLight, MeshFilter coneMesh)
        {
            input = exploreInput;
            motor = player;
            view = cameraView;
            spot = spotLight;
            cone = coneMesh;
        }

        void Start()
        {
            if (cone != null) cone.sharedMesh = Fan(range, halfAngle);
            Show();
        }

        void Update()
        {
            if (input != null && input.LightPressed) On = !On;

            // Aiming holds its direction while Lumo stands; walking points the lantern ahead again.
            if (input != null && input.Aim != Vector2.zero)
            {
                var fwd = view != null ? view.forward : Vector3.forward;
                fwd.y = 0f;
                fwd.Normalize();
                var right = new Vector3(fwd.z, 0f, -fwd.x);
                _aim = Snap(right * input.Aim.x + fwd * input.Aim.y);
                _aimHeld = true;
                On = true;
            }
            else if (motor != null && (motor.Speed > 0.1f || !_aimHeld))
            {
                _aim = Snap(motor.Heading);
                _aimHeld = false;
            }

            Show();
            if (On) LightField.ShineCone(transform.position, _aim, range, halfAngle, new LightHit(Time.deltaTime, Tint, Intensity, transform.position));
        }

        void Show()
        {
            var rot = Quaternion.LookRotation(_aim);
            if (spot != null)
            {
                spot.enabled = On;
                spot.transform.rotation = rot * Quaternion.Euler(18f, 0f, 0f);
            }
            if (cone != null)
            {
                cone.gameObject.SetActive(On);
                cone.transform.rotation = rot;
            }
        }

        static Vector3 Snap(Vector3 dir)
        {
            float deg = Locomotion.SnapAim(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            return Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
        }

        /// <summary>A flat fan on the ground, bright at Lumo and fading to nothing at the cone's reach.</summary>
        static Mesh Fan(float radius, float half)
        {
            const int steps = 12;
            var verts = new Vector3[steps + 2];
            var colors = new Color[steps + 2];
            var tris = new int[steps * 3];
            verts[0] = Vector3.zero;
            colors[0] = new Color(1f, 0.93f, 0.7f, 0.45f);
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)steps) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
                colors[i + 1] = new Color(1f, 0.93f, 0.7f, 0f);
            }
            for (int i = 0; i < steps; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            var mesh = new Mesh { name = "Lantern Cone", vertices = verts, colors = colors, triangles = tris };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
