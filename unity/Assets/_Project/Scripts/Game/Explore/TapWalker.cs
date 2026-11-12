using System.Collections.Generic;
using Lumo.Game.Flow;
using UnityEngine;
using UnityEngine.AI;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Tap-to-walk (docs/v3/01): tap the ground and Lumo walks there around whatever is in the way; tap a thing Lumo
    /// can use and Lumo walks up to it and uses it. The stick always wins: touching it ends the walk. The path comes
    /// from the NavMesh (<see cref="ExploreNav"/>), the steering from <see cref="PathFollower"/>, the walking itself
    /// from <see cref="PlayerMotor"/>, so a tapped walk feels the same as a stick walk.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class TapWalker : MonoBehaviour
    {
        [SerializeField] ExploreInput input;
        [SerializeField] Camera view;
        [SerializeField] Transform marker;
        [Tooltip("A tap this close to something usable means that thing.")]
        [SerializeField] float pickRadius = 1.4f;
        [Tooltip("How close Lumo walks to a thing before using it; inside PlayerInteractor's reach.")]
        [SerializeField] float useDistance = 1.7f;

        readonly PathFollower _follower = new PathFollower();
        readonly List<float> _corners = new List<float>();
        NavMeshPath _path;
        PlayerMotor _motor;
        IInteractable _target;
        Vector3 _markerScale = Vector3.one;

        public bool Walking => _follower.Active;

        public void Setup(ExploreInput exploreInput, Camera camera, Transform goalMarker)
        {
            input = exploreInput;
            view = camera;
            marker = goalMarker;
        }

        void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _path = new NavMeshPath();
            if (marker != null)
            {
                _markerScale = marker.localScale;
                marker.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (input == null) return;
            if (input.Blocked || input.Move.magnitude >= Locomotion.DeadZone) Stop();
            else if (input.Tapped) Go(input.TapPosition);

            if (_follower.Active)
            {
                var p = transform.position;
                if (_follower.Step(p.x, p.z, Time.deltaTime, out float dx, out float dz, out float push))
                    _motor.Steer(new Vector3(dx, 0f, dz), push);
                else
                {
                    if (_follower.Arrived && _target != null && _target.CanUse) _target.Use();
                    Stop();
                }
            }

            if (marker != null && marker.gameObject.activeSelf)
                marker.localScale = _markerScale * (1f + 0.12f * Mathf.Sin(Time.time * 7f));
        }

        void Go(Vector2 screen)
        {
            if (view == null) return;
            if (!Physics.Raycast(view.ScreenPointToRay(screen), out var hit, 300f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;

            var here = transform.position;
            var goal = hit.point;
            _target = Nearest(goal);
            float stopAt = 0.15f;
            if (_target != null)
            {
                goal = _target.Position;
                stopAt = useDistance;
                var away = goal - here;
                away.y = 0f;
                if (away.magnitude <= stopAt)
                {
                    // Already standing at it.
                    if (_target.CanUse) _target.Use();
                    Stop();
                    return;
                }
            }
            // A tap on top of a wall or a rock means "over there", on the ground.
            if (goal.y > here.y + 1f) goal.y = here.y;

            if (!NavMesh.SamplePosition(here, out var from, 2f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(goal, out var to, 3f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, _path) ||
                _path.status == NavMeshPathStatus.PathInvalid || _path.corners.Length < 2)
            {
                Stop();
                return;
            }

            // A partial path is fine: Lumo goes as far as the way is open (up to a closed gate).
            var corners = _path.corners;
            _corners.Clear();
            for (int i = 1; i < corners.Length; i++)
            {
                _corners.Add(corners[i].x);
                _corners.Add(corners[i].z);
            }
            bool whole = _path.status == NavMeshPathStatus.PathComplete;
            if (!whole) _target = null;
            // When the goal is a thing with a body, the path ends at its edge, already closer than the stop distance.
            _follower.Start(_corners, whole && _target != null ? Mathf.Max(0.15f, stopAt - Flat(to.position - goal).magnitude) : 0.15f);

            if (marker != null)
            {
                marker.position = corners[corners.Length - 1] + Vector3.up * 0.03f;
                marker.gameObject.SetActive(_follower.Active);
            }
        }

        void Stop()
        {
            _follower.Cancel();
            _target = null;
            if (marker != null && marker.gameObject.activeSelf) marker.gameObject.SetActive(false);
        }

        IInteractable Nearest(Vector3 point)
        {
            IInteractable best = null;
            float bestSqr = pickRadius * pickRadius;
            foreach (var item in LightField.Interactables)
            {
                if (!item.CanUse) continue;
                float d = Flat(item.Position - point).sqrMagnitude;
                if (d > bestSqr) continue;
                bestSqr = d;
                best = item;
            }
            return best;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
