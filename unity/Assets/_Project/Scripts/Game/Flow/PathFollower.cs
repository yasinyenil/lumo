using System;
using System.Collections.Generic;

namespace Lumo.Game.Flow
{
    /// <summary>
    /// Tap-to-walk (docs/v3/01 "Kamera ve kontroller"): follows the corners of a path on the ground and says, each
    /// frame, which way to push the stick and how hard. Far from the goal it runs, close to it it walks, and it gives
    /// up quietly when Lumo stops getting nearer (something is in the way). Engine free: x and z are meters.
    /// </summary>
    public sealed class PathFollower
    {
        /// <summary>A corner is passed when Lumo is this close to it.</summary>
        public const float CornerReach = 0.35f;
        /// <summary>With more than this left to go, Lumo runs.</summary>
        public const float RunFrom = 4f;
        public const float RunPush = 1f;
        public const float WalkPush = 0.6f;
        /// <summary>No progress for this long ends the walk.</summary>
        public const float StuckSeconds = 1.2f;

        readonly List<float> _x = new List<float>();
        readonly List<float> _z = new List<float>();
        int _next;
        float _stopAt, _best, _stuck;

        public bool Active { get; private set; }
        /// <summary>The walk ended at its goal (not cancelled, not stuck). Read after <see cref="Step"/> returns false.</summary>
        public bool Arrived { get; private set; }

        /// <summary>Starts a walk along <paramref name="corners"/> (x, z pairs); it ends within <paramref name="stopAt"/> of the last one.</summary>
        public void Start(IReadOnlyList<float> corners, float stopAt)
        {
            _x.Clear();
            _z.Clear();
            for (int i = 0; i + 1 < corners.Count; i += 2)
            {
                _x.Add(corners[i]);
                _z.Add(corners[i + 1]);
            }
            _next = 0;
            _stopAt = Math.Max(0.05f, stopAt);
            _best = float.MaxValue;
            _stuck = 0f;
            Arrived = false;
            Active = _x.Count > 0;
        }

        public void Cancel() => Active = false;

        /// <summary>
        /// One frame at position (<paramref name="x"/>, <paramref name="z"/>). True while walking, with the unit
        /// direction and the stick push to use; false when the walk is over.
        /// </summary>
        public bool Step(float x, float z, float dt, out float dirX, out float dirZ, out float push)
        {
            dirX = dirZ = push = 0f;
            if (!Active) return false;

            // Pass every corner already reached; the last one ends the walk.
            while (true)
            {
                bool last = _next == _x.Count - 1;
                float d = Distance(x, z, _x[_next], _z[_next]);
                if (d > (last ? _stopAt : CornerReach)) break;
                if (last)
                {
                    Active = false;
                    Arrived = true;
                    return false;
                }
                _next++;
            }

            float left = Distance(x, z, _x[_next], _z[_next]);
            for (int i = _next; i + 1 < _x.Count; i++) left += Distance(_x[i], _z[i], _x[i + 1], _z[i + 1]);

            if (left < _best - 0.05f)
            {
                _best = left;
                _stuck = 0f;
            }
            else if ((_stuck += dt) >= StuckSeconds)
            {
                Active = false;
                return false;
            }

            float dx = _x[_next] - x, dz = _z[_next] - z;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            dirX = dx / len;
            dirZ = dz / len;
            push = left - _stopAt > RunFrom ? RunPush : WalkPush;
            return true;
        }

        static float Distance(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
    }
}
