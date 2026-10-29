using System.Collections.Generic;
using UnityEngine;

namespace Lumo.Game.Fx
{
    /// <summary>Easing curves (t in 0..1).</summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = 1f - t;
            return 1f - t * t * t;
        }

        /// <summary>Overshoots a little and settles: pieces snapping into place.</summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            t -= 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        /// <summary>0 → 1 → 0 with a soft top: a pop that returns to rest.</summary>
        public static float Pop(float t) => Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
    }

    /// <summary>
    /// A small allocation-free tween runner for board presentation (no third-party SDK, docs/10). Each transform has at
    /// most one move, one turn and one pop at a time; starting a new one replaces the old. The owner calls Tick.
    /// </summary>
    public sealed class TweenSet
    {
        enum Kind { Move, Turn, Pop }

        struct Item
        {
            public Transform Target;
            public Kind Kind;
            public Vector3 FromPos, ToPos;
            public Quaternion FromRot, ToRot;
            public Vector3 Rest;
            public float Amount;
            public float Time, Duration;
        }

        readonly List<Item> _items = new List<Item>(32);

        public bool Busy => _items.Count > 0;

        /// <summary>Slides a transform to a local position.</summary>
        public void Move(Transform t, Vector3 to, float duration)
        {
            int i = Find(t, Kind.Move);
            if (i >= 0 ? _items[i].ToPos == to : t.localPosition == to) return;
            Add(new Item { Target = t, Kind = Kind.Move, FromPos = t.localPosition, ToPos = to, Duration = duration });
        }

        /// <summary>Turns a transform to a local rotation.</summary>
        public void Turn(Transform t, Quaternion to, float duration)
        {
            int i = Find(t, Kind.Turn);
            if (Quaternion.Angle(i >= 0 ? _items[i].ToRot : t.localRotation, to) < 0.01f) return;
            Add(new Item { Target = t, Kind = Kind.Turn, FromRot = t.localRotation, ToRot = to, Duration = duration });
        }

        int Find(Transform t, Kind kind)
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Target == t && _items[i].Kind == kind) return i;
            return -1;
        }

        /// <summary>Forgets every tween without applying it (the transforms are about to be destroyed).</summary>
        public void Clear() => _items.Clear();

        /// <summary>Scales up by <paramref name="amount"/> (0.2 = 20 %) and back to the scale it has now.</summary>
        public void Pop(Transform t, float amount, float duration)
        {
            int i = Find(t, Kind.Pop);
            var rest = i >= 0 ? _items[i].Rest : t.localScale;
            Add(new Item { Target = t, Kind = Kind.Pop, Rest = rest, Amount = amount, Duration = duration });
        }

        void Add(Item item)
        {
            int i = Find(item.Target, item.Kind);
            if (i >= 0) _items[i] = item;
            else _items.Add(item);
        }

        /// <summary>Jumps every tween to its end (reduced motion, or before the board is rebuilt).</summary>
        public void Finish()
        {
            for (int i = 0; i < _items.Count; i++) Apply(_items[i], 1f);
            _items.Clear();
        }

        public void Tick(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var item = _items[i];
                if (item.Target == null)
                {
                    _items.RemoveAt(i);
                    continue;
                }
                item.Time += dt;
                float t = item.Duration > 0f ? Mathf.Clamp01(item.Time / item.Duration) : 1f;
                Apply(item, t);
                if (t >= 1f) _items.RemoveAt(i);
                else _items[i] = item;
            }
        }

        static void Apply(Item item, float t)
        {
            if (item.Target == null) return;
            switch (item.Kind)
            {
                case Kind.Move:
                    item.Target.localPosition = Vector3.LerpUnclamped(item.FromPos, item.ToPos, Ease.OutBack(t));
                    break;
                case Kind.Turn:
                    item.Target.localRotation = Quaternion.SlerpUnclamped(item.FromRot, item.ToRot, Ease.OutBack(t));
                    break;
                case Kind.Pop:
                    item.Target.localScale = item.Rest * (1f + item.Amount * (t >= 1f ? 0f : Ease.Pop(t)));
                    break;
            }
        }
    }
}
