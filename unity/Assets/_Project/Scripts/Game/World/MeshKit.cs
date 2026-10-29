using System.Collections.Generic;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Builds flat-shaded low-poly meshes whose faces take a palette swatch (Pal). Each triangle has its own vertices,
    /// so lighting shows facets, the look of the reference art (docs/09). Shapes are added in local space and the
    /// result is one mesh, one material.
    /// </summary>
    public sealed class MeshKit
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _t = new List<int>();

        public int Triangles => _t.Count / 3;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, int color)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            var uv = Pal.Uv(color);
            int i = _v.Count;
            _v.Add(a);
            _v.Add(b);
            _v.Add(c);
            _n.Add(n);
            _n.Add(n);
            _n.Add(n);
            _uv.Add(uv);
            _uv.Add(uv);
            _uv.Add(uv);
            _t.Add(i);
            _t.Add(i + 1);
            _t.Add(i + 2);
        }

        /// <summary>Quad a-b-c-d in clockwise order seen from the front (Unity's winding).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetUVs(0, _uv);
            m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------------------------------------------------------
        // Primitives

        static Vector3 Ring(float angle, float radius, float y) => new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);

        /// <summary>A prism or frustum around the Y axis; sides faceted, caps optional.</summary>
        public void Prism(Vector3 c, float r0, float r1, float h, int sides, int color, int capColor = -1, float twist = 0f, bool bottomCap = false)
        {
            if (capColor < 0) capColor = color;
            for (int i = 0; i < sides; i++)
            {
                float a0 = twist + i * Mathf.PI * 2f / sides, a1 = twist + (i + 1) * Mathf.PI * 2f / sides;
                var b0 = c + Ring(a0, r0, 0f);
                var b1 = c + Ring(a1, r0, 0f);
                var t0 = c + Ring(a0, r1, h);
                var t1 = c + Ring(a1, r1, h);
                if (r1 > 1e-4f) Quad(b0, t0, t1, b1, color);
                else Tri(b0, t0, b1, color);
                if (r1 > 1e-4f) Tri(c + Vector3.up * h, t1, t0, capColor);
                if (bottomCap) Tri(c, b0, b1, capColor);
            }
        }

        public void Cone(Vector3 c, float r, float h, int sides, int color, float twist = 0f) => Prism(c, r, 0f, h, sides, color, color, twist);

        public void Box(Vector3 c, Vector3 size, int color, int topColor = -1, Quaternion? rot = null)
        {
            if (topColor < 0) topColor = color;
            var q = rot ?? Quaternion.identity;
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), topColor);   // top
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), color);  // bottom
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), color);  // front (-z)
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), color);      // back
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), color);  // left
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), color);      // right
        }

        /// <summary>A box with its top edges cut at 45°: a soft paving stone.</summary>
        public void Slab(Vector3 c, float w, float d, float h, float bevel, int color, int topColor)
        {
            float x0 = -w / 2, x1 = w / 2, z0 = -d / 2, z1 = d / 2, y0 = 0f, y1 = h - bevel;
            Vector3 P(float x, float y, float z) => c + new Vector3(x, y, z);
            var t = new[] { P(x0 + bevel, h, z0 + bevel), P(x0 + bevel, h, z1 - bevel), P(x1 - bevel, h, z1 - bevel), P(x1 - bevel, h, z0 + bevel) };
            var m = new[] { P(x0, y1, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y1, z0) };
            var b = new[] { P(x0, y0, z0), P(x0, y0, z1), P(x1, y0, z1), P(x1, y0, z0) };
            Quad(t[0], t[1], t[2], t[3], topColor);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Quad(m[j], t[j], t[i], m[i], topColor);
                Quad(b[j], m[j], m[i], b[i], color);
            }
        }

        /// <summary>A lumpy rock or blob: an icosahedron (optionally subdivided once), scaled and jittered.</summary>
        public void Blob(Vector3 c, Vector3 scale, int color, System.Random rng = null, float jitter = 0f, int subdiv = 0, Quaternion? rot = null, int bottomColor = -1)
        {
            var (verts, tris) = Icosphere(subdiv);
            var q = rot ?? Quaternion.identity;
            var p = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                float k = 1f + (rng != null ? ((float)rng.NextDouble() * 2f - 1f) * jitter : 0f);
                var v = verts[i] * k;
                p[i] = c + q * Vector3.Scale(v, scale);
            }
            for (int i = 0; i < tris.Length; i += 3)
            {
                int col = bottomColor >= 0 && (verts[tris[i]].y + verts[tris[i + 1]].y + verts[tris[i + 2]].y) < -0.6f ? bottomColor : color;
                Tri(p[tris[i]], p[tris[i + 1]], p[tris[i + 2]], col);
            }
        }

        static readonly Dictionary<int, (Vector3[], int[])> Spheres = new Dictionary<int, (Vector3[], int[])>();

        static (Vector3[] verts, int[] tris) Icosphere(int subdiv)
        {
            if (Spheres.TryGetValue(subdiv, out var cached)) return cached;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int m)) return m;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized);
                    mid[key] = v.Count - 1;
                    return v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            // Unity's front faces are those whose Cross(b - a, c - a) points outward: fix each triangle to that.
            for (int i = 0; i < f.Count; i += 3)
            {
                Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (f[i + 1], f[i + 2]) = (f[i + 2], f[i + 1]);
            }
            var result = (v.ToArray(), f.ToArray());
            Spheres[subdiv] = result;
            return result;
        }

        /// <summary>A flat disc lying on XZ, facing up.</summary>
        public void Disc(Vector3 c, float r, int sides, int color, float twist = 0f)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = twist + i * Mathf.PI * 2f / sides, a1 = twist + (i + 1) * Mathf.PI * 2f / sides;
                Tri(c, c + Ring(a1, r, 0f), c + Ring(a0, r, 0f), color);
            }
        }

        /// <summary>A flat ring of boxes standing upright in the XY plane (a mirror or portal frame).</summary>
        public void Hoop(Vector3 c, float rx, float ry, float thick, float depth, int segments, int color, Quaternion rot)
        {
            for (int i = 0; i < segments; i++)
            {
                float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                var p0 = new Vector3(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry, 0f);
                var p1 = new Vector3(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry, 0f);
                var mid = (p0 + p1) * 0.5f;
                float len = (p1 - p0).magnitude + thick * 0.4f;
                float ang = Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg;
                Box(c + rot * mid, new Vector3(len, thick, depth), color, color, rot * Quaternion.Euler(0f, 0f, ang));
            }
        }

        /// <summary>An upright ellipse face (mirror glass or clock face) in the XY plane, both sides.</summary>
        public void Pane(Vector3 c, float rx, float ry, int sides, int color, Quaternion rot)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = c + rot * new Vector3(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry, 0f);
                var p1 = c + rot * new Vector3(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry, 0f);
                Tri(c, p0, p1, color);
                Tri(c, p1, p0, color);
            }
        }
    }
}
