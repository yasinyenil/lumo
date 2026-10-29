using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// The low-poly prop library (docs/09 "Low-poly kit"): every island piece and puzzle piece as a generated mesh.
    /// Sizes are in grid cells (1 unit). Budgets from the asset brief: island ground &lt; 2000 triangles, coral &lt; 300,
    /// lighthouse &lt; 800. Random shapes take a seed, so the same call always gives the same mesh.
    /// </summary>
    public static class Props
    {
        /// <summary>Radius of an island's flat top; the 11×8 board fits inside with a margin.</summary>
        public const float PlateauRadius = 8.2f;
        public const float IslandRadius = 11f;

        // ------------------------------------------------------------------------------------------------ Islands

        /// <summary>
        /// An island: a flat plateau for the board, a hilly rim, rocky cliffs and a sloping beach into the sea.
        /// <paramref name="top"/> colors the plateau, <paramref name="rim"/> the hills.
        /// </summary>
        public static Mesh Ground(int seed, int top, int rim, int cliff, int beach)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            const int n = 28;
            var inner = new Vector3[n];
            var hill = new Vector3[n];
            var edge = new Vector3[n];
            var low = new Vector3[n];
            var shore = new Vector3[n];
            var seaFloor = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float wobble = 1f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
                // Hills rise behind the board (north, +z) and stay low in front, so the camera sees over them.
                float back = Mathf.Clamp01(d.z * 0.8f + 0.35f);
                inner[i] = d * PlateauRadius;
                hill[i] = d * (PlateauRadius + 1.3f * wobble) + Vector3.up * (0.15f + back * (0.6f + (float)rng.NextDouble() * 1.1f));
                edge[i] = d * IslandRadius * wobble + Vector3.up * (0.05f + back * 0.25f);
                low[i] = d * (IslandRadius * wobble + 0.4f) + Vector3.down * 0.9f;
                shore[i] = d * (IslandRadius * wobble + 2.6f) + Vector3.down * 1.25f;
                seaFloor[i] = d * (IslandRadius * wobble + 3.6f) + Vector3.down * 2.4f;
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                k.Tri(Vector3.zero, inner[j], inner[i], top);
                k.Quad(inner[i], inner[j], hill[j], hill[i], (i % 3 == 0) ? rim : top);
                k.Quad(hill[i], hill[j], edge[j], edge[i], rim);
                k.Quad(edge[i], edge[j], low[j], low[i], cliff);
                k.Quad(low[i], low[j], shore[j], shore[i], beach);
                k.Quad(shore[i], shore[j], seaFloor[j], seaFloor[i], beach);
            }
            return k.Build("Ground");
        }

        public static Mesh Rock(int seed, float size, int color, int topColor = -1)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            k.Blob(Vector3.up * size * 0.35f, new Vector3(size, size * 0.75f, size * 0.9f), topColor >= 0 ? topColor : color, rng, 0.22f, 0,
                Quaternion.Euler(0f, rng.Next(360), 0f), color);
            return k.Build("Rock");
        }

        // ------------------------------------------------------------------------------------------------ Lighthouse

        /// <summary>A striped lighthouse on a rock base; the lamp room is a separate mesh (it glows).</summary>
        public static Mesh Lighthouse(int band)
        {
            var k = new MeshKit();
            const int s = 8;
            k.Prism(Vector3.zero, 1.5f, 1.3f, 0.5f, s, Pal.Rock, Pal.RockDark);
            float y = 0.5f, r = 1.0f;
            for (int i = 0; i < 5; i++)
            {
                float r1 = r - 0.09f;
                k.Prism(new Vector3(0f, y, 0f), r, r1, 0.8f, s, i % 2 == 0 ? Pal.White : band);
                y += 0.8f;
                r = r1;
            }
            k.Prism(new Vector3(0f, y, 0f), r + 0.35f, r + 0.35f, 0.15f, s, Pal.Roof);          // gallery
            for (int i = 0; i < s; i++)
            {
                float a = i * Mathf.PI * 2f / s;
                k.Box(new Vector3(Mathf.Cos(a) * (r + 0.3f), y + 0.4f, Mathf.Sin(a) * (r + 0.3f)), new Vector3(0.06f, 0.5f, 0.06f), Pal.Roof);
            }
            k.Prism(new Vector3(0f, y + 1.25f, 0f), r + 0.15f, r - 0.2f, 0.12f, s, Pal.Roof);    // lamp room roof base
            k.Cone(new Vector3(0f, y + 1.37f, 0f), r + 0.05f, 0.9f, s, band);
            k.Blob(new Vector3(0f, y + 2.35f, 0f), Vector3.one * 0.14f, Pal.Gold);
            // A door and two windows face the board (south, -z).
            k.Box(new Vector3(0f, 0.95f, -0.98f), new Vector3(0.45f, 0.75f, 0.1f), Pal.Wood);
            k.Box(new Vector3(0f, 2.6f, -0.86f), new Vector3(0.25f, 0.35f, 0.08f), Pal.Navy);
            k.Box(new Vector3(0f, 3.9f, -0.78f), new Vector3(0.22f, 0.3f, 0.08f), Pal.Navy);
            return k.Build("Lighthouse");
        }

        /// <summary>Height of the lamp room above the lighthouse base.</summary>
        public const float LampHeight = 4.55f;

        public static Mesh LampRoom()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.55f, 0.55f, 1.1f, 8, Pal.White);
            return k.Build("LampRoom");
        }

        // ------------------------------------------------------------------------------------------------ Island props

        public static Mesh Coral(int variant, int color)
        {
            var k = new MeshKit();
            var rng = new System.Random(100 + variant);
            int branches = 3 + variant;
            k.Blob(Vector3.up * 0.1f, new Vector3(0.35f, 0.18f, 0.35f), color, rng, 0.15f);
            for (int b = 0; b < branches; b++)
            {
                float a = b * Mathf.PI * 2f / branches + (float)rng.NextDouble();
                var dir = new Vector3(Mathf.Cos(a) * 0.35f, 1f, Mathf.Sin(a) * 0.35f).normalized;
                var p = Vector3.up * 0.15f;
                float r = 0.13f;
                int segs = 2 + rng.Next(2);
                for (int s = 0; s < segs; s++)
                {
                    float len = 0.35f + (float)rng.NextDouble() * 0.25f;
                    var q = Quaternion.FromToRotation(Vector3.up, dir);
                    AddTube(k, p, q, r, r * 0.75f, len, 5, color);
                    p += dir * len;
                    r *= 0.75f;
                    dir = (dir + new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 0.2f, ((float)rng.NextDouble() - 0.5f) * 0.6f)).normalized;
                }
                k.Blob(p, Vector3.one * r * 1.2f, color);
            }
            return k.Build("Coral" + variant);
        }

        static void AddTube(MeshKit k, Vector3 at, Quaternion q, float r0, float r1, float len, int sides, int color)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 P(float a, float r, float y) => at + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                k.Quad(P(a0, r0, 0f), P(a0, r1, len), P(a1, r1, len), P(a1, r0, 0f), color);
                k.Tri(at + q * (Vector3.up * len), P(a1, r1, len), P(a0, r1, len), color);
            }
        }

        public static Mesh Palm(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            var p = Vector3.zero;
            var dir = new Vector3(0.25f, 1f, 0.1f).normalized;
            float r = 0.18f;
            for (int i = 0; i < 5; i++)
            {
                AddTube(k, p, Quaternion.FromToRotation(Vector3.up, dir), r, r * 0.92f, 0.6f, 6, i % 2 == 0 ? Pal.Wood : Pal.Bark);
                p += dir * 0.6f;
                r *= 0.92f;
                dir = (dir + new Vector3(0.05f, 0f, 0f)).normalized;
            }
            for (int l = 0; l < 6; l++)
            {
                float a = l * Mathf.PI * 2f / 6 + (float)rng.NextDouble() * 0.3f;
                var outward = new Vector3(Mathf.Cos(a), -0.35f, Mathf.Sin(a)).normalized;
                var side = Vector3.Cross(outward, Vector3.up).normalized * 0.28f;
                var tip = p + outward * 1.7f;
                var mid = p + outward * 0.85f + Vector3.up * 0.25f;
                k.Tri(p, mid + side, mid - side, Pal.Leaf);
                k.Tri(mid - side, mid + side, tip, Pal.LeafDark);
                k.Tri(p, mid - side, mid + side, Pal.Leaf);
                k.Tri(mid + side, mid - side, tip, Pal.LeafDark);
            }
            k.Blob(p + Vector3.down * 0.15f, Vector3.one * 0.14f, Pal.Wood);
            return k.Build("Palm");
        }

        public static Mesh RoundTree(int seed, int leaf)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            k.Prism(Vector3.zero, 0.18f, 0.13f, 1f, 6, Pal.Bark);
            k.Blob(new Vector3(0f, 1.5f, 0f), new Vector3(0.95f, 0.85f, 0.95f), leaf, rng, 0.15f, 1);
            return k.Build("RoundTree");
        }

        public static Mesh Pine(int seed)
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.16f, 0.12f, 0.6f, 6, Pal.Bark);
            for (int i = 0; i < 3; i++) k.Cone(new Vector3(0f, 0.5f + i * 0.55f, 0f), 0.85f - i * 0.2f, 1.0f, 7, i == 1 ? Pal.LeafDark : Pal.Pine, i * 0.4f);
            return k.Build("Pine");
        }

        public static Mesh Pumpkin(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                k.Blob(new Vector3(Mathf.Cos(a) * 0.18f, 0.3f, Mathf.Sin(a) * 0.18f), new Vector3(0.24f, 0.3f, 0.24f), Pal.Pumpkin, rng, 0.05f);
            }
            k.Prism(new Vector3(0f, 0.55f, 0f), 0.06f, 0.04f, 0.22f, 5, Pal.Stem);
            return k.Build("Pumpkin");
        }

        public static Mesh Windmill()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.9f, 0.6f, 2.8f, 6, Pal.White, Pal.Roof);
            k.Cone(new Vector3(0f, 2.8f, 0f), 0.8f, 0.9f, 6, Pal.CoralRed);
            k.Box(new Vector3(0f, 0.5f, -0.82f), new Vector3(0.45f, 0.8f, 0.1f), Pal.Wood);
            return k.Build("Windmill");
        }

        public static Mesh WindmillBlades()
        {
            var k = new MeshKit();
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 0f, i * 90f);
                k.Box(q * new Vector3(0f, 1f, 0f), new Vector3(0.1f, 2f, 0.06f), Pal.Wood, Pal.Wood, q);
                k.Box(q * new Vector3(0.22f, 1.2f, 0f), new Vector3(0.38f, 1.4f, 0.03f), Pal.Wheat, Pal.Wheat, q);
            }
            k.Blob(Vector3.zero, Vector3.one * 0.18f, Pal.Wood);
            return k.Build("Blades");
        }

        public static Mesh Cactus(int seed)
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.22f, 0.2f, 1.4f, 7, Pal.Cactus);
            k.Blob(new Vector3(0f, 1.4f, 0f), Vector3.one * 0.2f, Pal.Cactus);
            k.Prism(new Vector3(0.35f, 0.6f, 0f), 0.13f, 0.12f, 0.5f, 6, Pal.Cactus);
            k.Box(new Vector3(0.2f, 0.62f, 0f), new Vector3(0.3f, 0.18f, 0.18f), Pal.Cactus);
            k.Blob(new Vector3(0.35f, 1.1f, 0f), Vector3.one * 0.12f, Pal.Cactus);
            k.Blob(new Vector3(0f, 1.62f, 0f), Vector3.one * 0.08f, Pal.FlowerPink);
            return k.Build("Cactus");
        }

        public static Mesh Dune(int seed)
        {
            var k = new MeshKit();
            k.Blob(Vector3.zero, new Vector3(1.8f, 0.55f, 1.2f), Pal.Dune, new System.Random(seed), 0.12f, 1);
            return k.Build("Dune");
        }

        public static Mesh IceChunk(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            k.Blob(Vector3.up * 0.5f, new Vector3(0.6f, 0.9f, 0.55f), Pal.Ice, rng, 0.25f, 0, Quaternion.Euler(0f, rng.Next(360), 8f), Pal.IceDeep);
            return k.Build("Ice");
        }

        public static Mesh SnowMound(int seed)
        {
            var k = new MeshKit();
            k.Blob(Vector3.zero, new Vector3(1.2f, 0.5f, 1.0f), Pal.Snow, new System.Random(seed), 0.1f, 1);
            return k.Build("Snow");
        }

        public static Mesh Crystal(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                var q = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 40f, a * 57f, ((float)rng.NextDouble() - 0.5f) * 40f);
                float h = 0.7f + (float)rng.NextDouble() * 0.9f;
                var at = new Vector3(Mathf.Cos(a) * 0.2f, 0f, Mathf.Sin(a) * 0.2f);
                AddTube(k, at, q, 0.16f, 0.16f, h, 5, i % 2 == 0 ? Pal.Crystal : Pal.CrystalLight);
                k.Tri(at + q * new Vector3(0.16f, h, 0f), at + q * new Vector3(0f, h + 0.3f, 0f), at + q * new Vector3(-0.08f, h, 0.14f), Pal.CrystalLight);
            }
            return k.Build("Crystal");
        }

        public static Mesh ClockTower()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 1.6f, 0f), new Vector3(1.6f, 3.2f, 1.6f), Pal.Lavender, Pal.Purple);
            k.Box(new Vector3(0f, 3.5f, 0f), new Vector3(1.8f, 0.3f, 1.8f), Pal.Purple);
            k.Cone(new Vector3(0f, 3.65f, 0f), 1.25f, 1.6f, 4, Pal.Purple, Mathf.PI / 4f);
            k.Pane(new Vector3(0f, 2.5f, -0.83f), 0.55f, 0.55f, 12, Pal.Clock, Quaternion.identity);
            k.Box(new Vector3(0f, 2.65f, -0.86f), new Vector3(0.07f, 0.35f, 0.03f), Pal.Ink);
            k.Box(new Vector3(0.1f, 2.5f, -0.86f), new Vector3(0.25f, 0.06f, 0.03f), Pal.Ink);
            k.Box(new Vector3(0f, 0.55f, -0.82f), new Vector3(0.5f, 1.1f, 0.06f), Pal.Wood);
            return k.Build("ClockTower");
        }

        public static Mesh Flower(int seed, int petal)
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.03f, 0.03f, 0.35f, 4, Pal.Stem);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                k.Blob(new Vector3(Mathf.Cos(a) * 0.1f, 0.38f, Mathf.Sin(a) * 0.1f), new Vector3(0.09f, 0.04f, 0.09f), petal);
            }
            k.Blob(new Vector3(0f, 0.4f, 0f), Vector3.one * 0.05f, Pal.FlowerYellow);
            return k.Build("Flower");
        }

        public static Mesh Shell(int seed)
        {
            var k = new MeshKit();
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, -40f + i * 20f, 0f);
                k.Box(q * new Vector3(0f, 0.05f, 0.12f), new Vector3(0.08f, 0.08f, 0.3f), i % 2 == 0 ? Pal.Shell : Pal.CoralPink, -1, q);
            }
            return k.Build("Shell");
        }

        public static Mesh Fish(int color)
        {
            var k = new MeshKit();
            k.Blob(Vector3.zero, new Vector3(0.35f, 0.18f, 0.12f), color);
            k.Tri(new Vector3(-0.3f, 0f, 0f), new Vector3(-0.55f, 0.15f, 0f), new Vector3(-0.55f, -0.15f, 0f), color);
            k.Tri(new Vector3(-0.3f, 0f, 0f), new Vector3(-0.55f, -0.15f, 0f), new Vector3(-0.55f, 0.15f, 0f), color);
            return k.Build("Fish");
        }

        public static Mesh Mailbox()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f), Pal.Wood);
            k.Box(new Vector3(0f, 1.1f, 0f), new Vector3(0.45f, 0.3f, 0.3f), Pal.Mail);
            return k.Build("Mailbox");
        }

        // ------------------------------------------------------------------------------------------------ Characters

        /// <summary>
        /// Lumo from the character sheet: a round yellow spirit with little arms and feet. Body and limbs only;
        /// the face is a separate mesh so it can stay unlit-dark and blink.
        /// </summary>
        public static Mesh LumoBody()
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 0.42f, 0f), new Vector3(0.36f, 0.34f, 0.34f), Pal.LumoYellow, null, 0f, 2);
            k.Blob(new Vector3(-0.36f, 0.36f, -0.02f), new Vector3(0.1f, 0.07f, 0.08f), Pal.LumoYellow, null, 0f, 1, Quaternion.Euler(0f, 0f, 30f));
            k.Blob(new Vector3(0.36f, 0.36f, -0.02f), new Vector3(0.1f, 0.07f, 0.08f), Pal.LumoYellow, null, 0f, 1, Quaternion.Euler(0f, 0f, -30f));
            k.Blob(new Vector3(-0.13f, 0.07f, 0f), new Vector3(0.1f, 0.07f, 0.12f), Pal.LumoYellow, null, 0f, 1);
            k.Blob(new Vector3(0.13f, 0.07f, 0f), new Vector3(0.1f, 0.07f, 0.12f), Pal.LumoYellow, null, 0f, 1);
            return k.Build("LumoBody");
        }

        /// <summary>Eyes with highlights, rosy cheeks and a small smile on the -z side of the body.</summary>
        public static Mesh LumoFace()
        {
            var k = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            {
                k.Blob(new Vector3(s * 0.12f, 0.48f, -0.3f), new Vector3(0.06f, 0.075f, 0.03f), Pal.Ink);
                k.Blob(new Vector3(s * 0.12f + 0.02f, 0.51f, -0.325f), Vector3.one * 0.022f, Pal.White);
                k.Blob(new Vector3(s * 0.21f, 0.39f, -0.27f), new Vector3(0.05f, 0.03f, 0.02f), Pal.Cheek);
            }
            k.Box(new Vector3(0f, 0.38f, -0.33f), new Vector3(0.08f, 0.025f, 0.02f), Pal.Ink);
            return k.Build("LumoFace");
        }

        public static Mesh Crab()
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.22f, 0.3f), Pal.Crab, null, 0f, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Prism(new Vector3(s * 0.12f, 0.4f, -0.12f), 0.025f, 0.025f, 0.16f, 4, Pal.Crab);
                k.Blob(new Vector3(s * 0.12f, 0.6f, -0.12f), Vector3.one * 0.07f, Pal.White);
                k.Blob(new Vector3(s * 0.12f, 0.6f, -0.18f), Vector3.one * 0.035f, Pal.Ink);
                k.Blob(new Vector3(s * 0.45f, 0.35f, -0.2f), new Vector3(0.16f, 0.12f, 0.1f), Pal.Crab);
                for (int l = 0; l < 3; l++)
                    k.Box(new Vector3(s * 0.4f, 0.12f, 0.12f - l * 0.12f), new Vector3(0.3f, 0.05f, 0.05f), Pal.Crab, -1, Quaternion.Euler(0f, 0f, s * -30f));
            }
            return k.Build("Crab");
        }

        // ------------------------------------------------------------------------------------------------ Puzzle pieces

        /// <summary>All board tiles in one mesh (one draw call): soft paving stones on the plateau.</summary>
        public static Mesh Tiles(int width, int height, int colorA, int colorB)
        {
            var k = new MeshKit();
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var c = new Vector3(x - (width - 1) * 0.5f, 0f, y - (height - 1) * 0.5f);
                k.Slab(c, 0.94f, 0.94f, 0.12f, 0.04f, Pal.StoneDark, (x + y) % 2 == 0 ? colorA : colorB);
            }
            return k.Build("Tiles");
        }

        /// <summary>The mossy oval mirror from the art: a frame of moss and stone around a glass face, on a rock foot.</summary>
        public static Mesh MirrorFrame(bool movable)
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.12f, 0.22f), Pal.Rock, null, 0f, 0, null, Pal.RockDark);
            k.Hoop(new Vector3(0f, 0.6f, 0f), 0.3f, 0.42f, 0.09f, 0.12f, 12, movable ? Pal.Moss : Pal.StoneDark, Quaternion.identity);
            if (movable)
            {
                k.Blob(new Vector3(-0.25f, 0.85f, -0.04f), Vector3.one * 0.06f, Pal.FlowerPink);
                k.Blob(new Vector3(0.28f, 0.45f, -0.05f), Vector3.one * 0.05f, Pal.FlowerYellow);
            }
            return k.Build("MirrorFrame");
        }

        public static Mesh MirrorGlass()
        {
            var k = new MeshKit();
            k.Pane(new Vector3(0f, 0.6f, 0f), 0.26f, 0.38f, 12, Pal.Mirror, Quaternion.identity);
            return k.Build("MirrorGlass");
        }

        public static Mesh WallRock(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            k.Blob(new Vector3(0f, 0.35f, 0f), new Vector3(0.48f, 0.42f, 0.46f), Pal.Rock, rng, 0.15f, 0, Quaternion.Euler(0f, rng.Next(360), 0f), Pal.RockDark);
            k.Blob(new Vector3(0.18f, 0.72f, 0.05f), new Vector3(0.18f, 0.12f, 0.18f), Pal.Moss, rng, 0.2f);
            return k.Build("WallRock");
        }

        public static Mesh LampPost()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.28f, 0.22f, 0.12f, 6, Pal.Stone, Pal.StoneDark);
            k.Prism(new Vector3(0f, 0.12f, 0f), 0.06f, 0.05f, 0.35f, 6, Pal.Roof);
            k.Prism(new Vector3(0f, 0.85f, 0f), 0.22f, 0.04f, 0.18f, 6, Pal.Roof);
            return k.Build("LampPost");
        }

        public static Mesh Orb()
        {
            var k = new MeshKit();
            k.Blob(Vector3.zero, Vector3.one * 0.2f, Pal.White, null, 0f, 1);
            return k.Build("Orb");
        }

        public static Mesh PrismPiece()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.3f, 0.26f, 0.1f, 6, Pal.Stone, Pal.StoneDark);
            // A T of glass: the bar across x, the stem towards -z (rotated to the piece's stem direction).
            k.Box(new Vector3(0f, 0.45f, 0.08f), new Vector3(0.8f, 0.4f, 0.16f), Pal.CrystalLight, Pal.White);
            k.Box(new Vector3(0f, 0.45f, -0.18f), new Vector3(0.18f, 0.4f, 0.4f), Pal.CrystalLight, Pal.White);
            return k.Build("Prism");
        }

        public static Mesh GlassStand()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.06f, 0f), new Vector3(0.6f, 0.12f, 0.3f), Pal.Wood);
            k.Box(new Vector3(-0.3f, 0.45f, 0f), new Vector3(0.08f, 0.8f, 0.12f), Pal.Wood);
            k.Box(new Vector3(0.3f, 0.45f, 0f), new Vector3(0.08f, 0.8f, 0.12f), Pal.Wood);
            return k.Build("GlassStand");
        }

        public static Mesh GlassPane()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.48f, 0f), new Vector3(0.52f, 0.66f, 0.04f), Pal.White);
            return k.Build("GlassPane");
        }

        public static Mesh Pedestal()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.42f, 0.38f, 0.1f, 8, Pal.Stone, Pal.TileB);
            return k.Build("Pedestal");
        }

        public static Mesh IceBlock()
        {
            var k = new MeshKit();
            k.Slab(Vector3.zero, 0.86f, 0.86f, 0.8f, 0.08f, Pal.IceDeep, Pal.Ice);
            return k.Build("IceBlock");
        }

        public static Mesh PortalRing()
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 0.06f, 0f), new Vector3(0.42f, 0.1f, 0.2f), Pal.Stone);
            k.Hoop(new Vector3(0f, 0.55f, 0f), 0.36f, 0.42f, 0.11f, 0.14f, 10, Pal.Stone, Quaternion.identity);
            return k.Build("PortalRing");
        }

        public static Mesh Rotor()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.25f, 0.2f, 0.1f, 6, Pal.Wood);
            k.Prism(new Vector3(0f, 0.1f, 0f), 0.05f, 0.05f, 0.5f, 5, Pal.Wood);
            return k.Build("Rotor");
        }

        /// <summary>A stone arch: the order is shown by gold studs on its lintel (added at runtime).</summary>
        public static Mesh GateArch()
        {
            var k = new MeshKit();
            k.Box(new Vector3(-0.32f, 0.42f, 0f), new Vector3(0.18f, 0.84f, 0.3f), Pal.Lavender, Pal.PurpleLight);
            k.Box(new Vector3(0.32f, 0.42f, 0f), new Vector3(0.18f, 0.84f, 0.3f), Pal.Lavender, Pal.PurpleLight);
            k.Box(new Vector3(0f, 0.92f, 0f), new Vector3(0.9f, 0.18f, 0.34f), Pal.Purple, Pal.PurpleLight);
            return k.Build("Gate");
        }

        public static Mesh GateDoor()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.46f, 0.8f, 0.08f), Pal.White);
            return k.Build("GateDoor");
        }

        /// <summary>Sisli: a big soft grey cloud creature with two kind eyes (docs/02).</summary>
        public static Mesh SisliBody()
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 0.42f, 0f), new Vector3(0.38f, 0.36f, 0.34f), Pal.White, null, 0f, 1);
            k.Blob(new Vector3(-0.3f, 0.25f, 0.02f), new Vector3(0.22f, 0.2f, 0.22f), Pal.White, null, 0f, 1);
            k.Blob(new Vector3(0.3f, 0.25f, 0.02f), new Vector3(0.22f, 0.2f, 0.22f), Pal.White, null, 0f, 1);
            k.Blob(new Vector3(0.05f, 0.75f, 0.05f), new Vector3(0.2f, 0.16f, 0.2f), Pal.White, null, 0f, 1);
            return k.Build("Sisli");
        }

        public static Mesh SisliFace()
        {
            var k = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            {
                k.Blob(new Vector3(s * 0.12f, 0.48f, -0.31f), new Vector3(0.05f, 0.06f, 0.03f), Pal.Ink);
                k.Blob(new Vector3(s * 0.12f + 0.015f, 0.5f, -0.33f), Vector3.one * 0.018f, Pal.White);
            }
            return k.Build("SisliFace");
        }

        /// <summary>A dark patch where someone sleeps, with a crescent moon stone.</summary>
        public static Mesh ShadePatch()
        {
            var k = new MeshKit();
            k.Disc(new Vector3(0f, 0.125f, 0f), 0.46f, 10, Pal.White);
            return k.Build("Shade");
        }

        public static Mesh Moon()
        {
            var k = new MeshKit();
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-1.2f, 1.2f, i / 6f);
                float r = Mathf.Lerp(0.06f, 0.035f, Mathf.Abs(i - 3) / 3f);
                k.Blob(new Vector3(Mathf.Sin(a) * 0.2f, 0.45f + Mathf.Cos(a) * 0.2f, 0f), Vector3.one * r, Pal.White);
            }
            return k.Build("Moon");
        }

        public static Mesh FogPuff(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            for (int i = 0; i < 4; i++)
                k.Blob(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, 0.25f + (float)rng.NextDouble() * 0.3f, ((float)rng.NextDouble() - 0.5f) * 0.6f),
                    Vector3.one * (0.22f + (float)rng.NextDouble() * 0.12f), Pal.White, rng, 0.1f, 1);
            return k.Build("Fog");
        }

        /// <summary>A flat ring on the ground used for hint and selection marks.</summary>
        public static Mesh MarkRing()
        {
            var k = new MeshKit();
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var i0 = new Vector3(Mathf.Cos(a0) * 0.4f, 0.14f, Mathf.Sin(a0) * 0.4f);
                var i1 = new Vector3(Mathf.Cos(a1) * 0.4f, 0.14f, Mathf.Sin(a1) * 0.4f);
                var o0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.14f, Mathf.Sin(a0) * 0.5f);
                var o1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.14f, Mathf.Sin(a1) * 0.5f);
                k.Quad(i0, i1, o1, o0, Pal.White);
            }
            return k.Build("Mark");
        }
    }
}
