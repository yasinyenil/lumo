using System.Collections.Generic;
using Lumo.Core;
using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>Light arriving at a receiver this frame.</summary>
    public readonly struct LightHit
    {
        public readonly float Seconds;
        public readonly LightColor Color;
        public readonly Intensity Intensity;
        public readonly Vector3 From;

        public LightHit(float seconds, LightColor color, Intensity intensity, Vector3 from)
        {
            Seconds = seconds;
            Color = color;
            Intensity = intensity;
            From = from;
        }
    }

    /// <summary>Something in the world that reacts to light: a hidden track, a mirror, a sleeping coral.</summary>
    public interface ILightReceiver
    {
        Vector3 LightPoint { get; }
        void Lit(LightHit hit);
    }

    /// <summary>What the context button would do, so the HUD can show the right icon and word.</summary>
    public enum UseKind { Turn, Read, Pick, Talk, Give, Mix, Enter }

    /// <summary>Something the context button can use: a mirror to turn, a sign to read.</summary>
    public interface IInteractable
    {
        Vector3 Position { get; }
        bool CanUse { get; }
        UseKind Kind { get; }
        /// <summary>What it is about, for the HUD: the item picked up or wanted, else null.</summary>
        string Subject { get; }
        /// <summary>Where its marker floats: just above it.</summary>
        Vector3 MarkPoint { get; }
        void Use();
    }

    /// <summary>
    /// Every light receiver and interactable in the loaded island, and the two ways light reaches them: the lantern's
    /// cone and a mirror's straight beam. Walls (non-trigger colliders) block light.
    /// </summary>
    public static class LightField
    {
        public static readonly List<ILightReceiver> Receivers = new List<ILightReceiver>();
        public static readonly List<IInteractable> Interactables = new List<IInteractable>();

        const float EyeHeight = 0.6f;

        /// <summary>Lights every receiver inside a flat cone from <paramref name="origin"/> along <paramref name="dir"/>.</summary>
        public static void ShineCone(Vector3 origin, Vector3 dir, float range, float halfAngle, LightHit hit, ILightReceiver except = null)
        {
            for (int i = Receivers.Count - 1; i >= 0; i--)
            {
                var r = Receivers[i];
                if (r == except) continue;
                var to = r.LightPoint - origin;
                to.y = 0f;
                float dist = to.magnitude;
                float off = dist < 0.01f ? 0f : Vector3.Angle(dir, to);
                if (!Locomotion.InCone(dist, off, range, halfAngle) || Blocked(origin, r)) continue;
                r.Lit(hit);
            }
        }

        /// <summary>
        /// A straight beam: goes until a wall stops it and lights every receiver within <paramref name="width"/> of it.
        /// Returns where it ends, for drawing.
        /// </summary>
        public static Vector3 ShineBeam(Vector3 origin, Vector3 dir, float range, float width, LightHit hit, ILightReceiver except = null)
        {
            var eye = origin + Vector3.up * EyeHeight;
            float length = Physics.Raycast(eye, dir, out var wall, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? wall.distance : range;
            for (int i = Receivers.Count - 1; i >= 0; i--)
            {
                var r = Receivers[i];
                if (r == except) continue;
                var to = r.LightPoint - origin;
                to.y = 0f;
                float along = Vector3.Dot(to, dir);
                if (along < 0f || along > length + width) continue;
                if ((to - dir * along).magnitude <= width) r.Lit(hit);
            }
            return origin + dir * length;
        }

        static bool Blocked(Vector3 from, ILightReceiver receiver)
        {
            var a = from + Vector3.up * EyeHeight;
            var b = receiver.LightPoint + Vector3.up * EyeHeight;
            // Stop a little short: a receiver may sit right on the thing it is painted on.
            var d = b - a;
            float len = d.magnitude - 0.35f;
            if (len <= 0f || !Physics.Raycast(a, d.normalized, out var hit, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            // Its own body is not a wall in front of it: a mirror's collider is wider than that margin.
            return !(receiver is Component c && hit.collider.transform.IsChildOf(c.transform));
        }
    }
}
