using Lumo.Game.World;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Low-poly pieces of the walking world, built like <see cref="Props"/> from palette swatches (one atlas, one
    /// material): what Lumo picks up, uses and talks to must read at a glance from the three-quarter camera, so each
    /// has a clear silhouette and its own colors. Origin is on the ground; characters face -z like Lumo.
    /// </summary>
    public static class ExploreProps
    {
        /// <summary>A tuft of seaweed: tall wavy fronds on a pebble.</summary>
        public static Mesh Seaweed(int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            k.Blob(new Vector3(0f, 0.06f, 0f), new Vector3(0.32f, 0.1f, 0.28f), Pal.Rock, rng, 0.1f, 0, null, Pal.RockDark);
            for (int f = 0; f < 5; f++)
            {
                float a = f * Mathf.PI * 2f / 5f + (float)rng.NextDouble();
                var p = new Vector3(Mathf.Cos(a) * 0.14f, 0.08f, Mathf.Sin(a) * 0.14f);
                float lean = 6f + (float)rng.NextDouble() * 8f;
                int segments = 3 + f % 2;
                for (int i = 0; i < segments; i++)
                {
                    // Each piece leans the other way: a frond that sways.
                    var q = Quaternion.Euler(0f, a * Mathf.Rad2Deg, i % 2 == 0 ? lean : -lean);
                    float w = 0.15f - i * 0.025f;
                    k.Box(p + q * new Vector3(0f, 0.14f, 0f), new Vector3(w, 0.3f, 0.05f), i % 2 == 0 ? Pal.Teal : Pal.Pine, -1, q);
                    p += q * new Vector3(0f, 0.27f, 0f);
                }
                k.Blob(p, Vector3.one * 0.055f, Pal.Leaf);
            }
            return k.Build("Seaweed");
        }

        /// <summary>A hot spring: a ring of stones around steaming blue water.</summary>
        public static Mesh HotSpring()
        {
            var k = new MeshKit();
            var rng = new System.Random(7);
            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float a = i * Mathf.PI * 2f / stones;
                k.Blob(new Vector3(Mathf.Cos(a) * 0.82f, 0.1f, Mathf.Sin(a) * 0.82f), new Vector3(0.3f, 0.2f, 0.26f),
                    i % 3 == 0 ? Pal.StoneDark : Pal.Stone, rng, 0.12f, 0, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), Pal.RockDark);
            }
            k.Disc(new Vector3(0f, 0.14f, 0f), 0.8f, 12, Pal.IceDeep);
            k.Disc(new Vector3(0.1f, 0.15f, -0.05f), 0.45f, 9, Pal.Ice, 0.3f);
            // Steam: three puffs rising.
            k.Blob(new Vector3(-0.15f, 0.55f, 0.1f), Vector3.one * 0.16f, Pal.White, rng, 0.1f);
            k.Blob(new Vector3(0.12f, 0.95f, -0.05f), Vector3.one * 0.13f, Pal.White, rng, 0.1f);
            k.Blob(new Vector3(-0.04f, 1.3f, 0.04f), Vector3.one * 0.09f, Pal.White, rng, 0.1f);
            return k.Build("HotSpring");
        }

        /// <summary>The workshop table: a wooden bench with a cooking pot, a bowl, a jar and a spoon.</summary>
        public static Mesh WorkTable()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.86f, 0f), new Vector3(2.3f, 0.14f, 1.1f), Pal.Bark, Pal.Wood);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                k.Box(new Vector3(x * 1f, 0.4f, z * 0.42f), new Vector3(0.16f, 0.8f, 0.16f), Pal.Bark);
            k.Box(new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.08f, 0.9f), Pal.Bark, Pal.Wood);
            // Pot with tea-colored water and two handles.
            var pot = new Vector3(-0.5f, 0.93f, 0f);
            k.Prism(pot, 0.3f, 0.36f, 0.4f, 8, Pal.Navy, Pal.Teal);
            k.Box(pot + new Vector3(-0.42f, 0.3f, 0f), new Vector3(0.14f, 0.07f, 0.16f), Pal.Navy);
            k.Box(pot + new Vector3(0.42f, 0.3f, 0f), new Vector3(0.14f, 0.07f, 0.16f), Pal.Navy);
            // Bowl, jar, spoon.
            k.Prism(new Vector3(0.35f, 0.93f, 0.15f), 0.12f, 0.24f, 0.14f, 8, Pal.White, Pal.Orange);
            k.Prism(new Vector3(0.85f, 0.93f, -0.2f), 0.13f, 0.13f, 0.3f, 6, Pal.CoralPink, Pal.Wood);
            k.Box(new Vector3(0.3f, 0.95f, -0.3f), new Vector3(0.5f, 0.04f, 0.07f), Pal.Wood, -1, Quaternion.Euler(0f, 25f, 0f));
            return k.Build("WorkTable");
        }

        /// <summary>Nine Tüla (docs/v3/02): a small round islander in a shawl, a white bun of hair, kind eyes on the -z side.</summary>
        public static Mesh Granny()
        {
            var k = new MeshKit();
            k.Prism(Vector3.zero, 0.5f, 0.3f, 0.75f, 8, Pal.Lavender, Pal.PurpleLight);
            k.Prism(new Vector3(0f, 0.55f, 0f), 0.42f, 0.3f, 0.22f, 8, Pal.Purple, Pal.PurpleLight);
            k.Blob(new Vector3(0f, 1.05f, 0f), new Vector3(0.36f, 0.34f, 0.34f), Pal.CoralPink, null, 0f, 1);
            k.Blob(new Vector3(0f, 1.42f, 0.08f), Vector3.one * 0.17f, Pal.White);
            k.Blob(new Vector3(0f, 1.3f, 0.12f), new Vector3(0.34f, 0.16f, 0.26f), Pal.White);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Blob(new Vector3(s * 0.13f, 1.1f, -0.31f), new Vector3(0.05f, 0.06f, 0.03f), Pal.Ink);
                k.Blob(new Vector3(s * 0.22f, 1f, -0.28f), new Vector3(0.06f, 0.035f, 0.02f), Pal.Cheek);
                k.Blob(new Vector3(s * 0.4f, 0.62f, -0.12f), new Vector3(0.1f, 0.08f, 0.1f), Pal.CoralPink);
            }
            k.Box(new Vector3(0f, 0.97f, -0.34f), new Vector3(0.09f, 0.025f, 0.02f), Pal.Ink);
            // An empty cup in her hands: she is waiting for tea.
            k.Prism(new Vector3(0f, 0.56f, -0.42f), 0.08f, 0.11f, 0.14f, 6, Pal.White, Pal.Sand);
            return k.Build("Granny");
        }

        /// <summary>A pair of paw prints on the ground, walking towards +z. One color: the clue material tints it.</summary>
        public static Mesh Footprints()
        {
            var k = new MeshKit();
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new Vector3(s * 0.24f, 0f, s * 0.28f);
                Oval(k, c, 0.16f, 0.22f);
                for (int t = -1; t <= 1; t++)
                    Oval(k, c + new Vector3(t * 0.13f, 0f, 0.3f - Mathf.Abs(t) * 0.05f), 0.055f, 0.075f);
            }
            return k.Build("Footprints");
        }

        /// <summary>A flat eight-point glow-flower on the ground: something that wakes in the light. One color, like the prints.</summary>
        public static Mesh GlowFlower()
        {
            var k = new MeshKit();
            const int points = 8;
            for (int i = 0; i < points; i++)
            {
                float a = i * Mathf.PI * 2f / points, half = Mathf.PI / points;
                var tip = new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f);
                var left = new Vector3(Mathf.Cos(a + half) * 0.22f, 0f, Mathf.Sin(a + half) * 0.22f);
                var right = new Vector3(Mathf.Cos(a - half) * 0.22f, 0f, Mathf.Sin(a - half) * 0.22f);
                k.Tri(Vector3.zero, left, right, Pal.White);
                k.Tri(left, tip, right, Pal.White);
            }
            return k.Build("GlowFlower");
        }

        /// <summary>A flat arrow on the ground pointing to +z.</summary>
        public static Mesh Arrow(int color)
        {
            var k = new MeshKit();
            k.Quad(new Vector3(-0.16f, 0f, -0.5f), new Vector3(-0.16f, 0f, 0.1f), new Vector3(0.16f, 0f, 0.1f), new Vector3(0.16f, 0f, -0.5f), color);
            k.Tri(new Vector3(-0.42f, 0f, 0.1f), new Vector3(0f, 0f, 0.55f), new Vector3(0.42f, 0f, 0.1f), color);
            return k.Build("Arrow");
        }

        /// <summary>A standing signboard on a post: the board is on the -x side so the camera sees its face.</summary>
        public static Mesh SignPost()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.8f, 0f), new Vector3(0.16f, 1.6f, 0.16f), Pal.Bark);
            k.Box(new Vector3(0f, 1.45f, -0.12f), new Vector3(1.3f, 0.7f, 0.1f), Pal.Wood, Pal.Bark);
            k.Blob(new Vector3(0f, 1.45f, -0.19f), new Vector3(0.2f, 0.2f, 0.03f), Pal.Gold);
            return k.Build("SignPost");
        }

        /// <summary>A village hut: cream walls, a red roof, a door and a window on the -z side.</summary>
        public static Mesh Hut()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0f, 0.9f, 0f), new Vector3(3.4f, 1.8f, 2.6f), Pal.TileA, Pal.TileB);
            k.Prism(new Vector3(0f, 1.8f, 0f), 2.7f, 0f, 1.5f, 4, Pal.CoralRed, Pal.CoralRed, Mathf.PI / 4f);
            k.Box(new Vector3(-0.6f, 0.65f, -1.32f), new Vector3(0.8f, 1.3f, 0.08f), Pal.Bark, Pal.Wood);
            k.Box(new Vector3(0.8f, 1.05f, -1.32f), new Vector3(0.7f, 0.6f, 0.08f), Pal.Navy, Pal.Wood);
            k.Box(new Vector3(1.1f, 2.4f, 0.4f), new Vector3(0.4f, 0.9f, 0.4f), Pal.Stone, Pal.StoneDark);
            return k.Build("Hut");
        }

        /// <summary>A stretch of dry stone wall along x, <paramref name="length"/> long and 2.6 high.</summary>
        public static Mesh Wall(float length, int seed)
        {
            var k = new MeshKit();
            var rng = new System.Random(seed);
            const int rows = 4;
            const float rowHeight = 0.65f;
            for (int r = 0; r < rows; r++)
            {
                float x = -length / 2f - (r % 2 == 0 ? 0f : 0.6f);
                while (x < length / 2f)
                {
                    float w = 1f + (float)rng.NextDouble() * 0.6f;
                    float x0 = Mathf.Max(x, -length / 2f), x1 = Mathf.Min(x + w, length / 2f);
                    if (x1 - x0 > 0.05f)
                        k.Box(new Vector3((x0 + x1) / 2f, r * rowHeight + rowHeight / 2f, 0f),
                            new Vector3(x1 - x0 - 0.04f, rowHeight - 0.04f, 0.9f + (float)rng.NextDouble() * 0.12f),
                            rng.Next(3) == 0 ? Pal.StoneDark : Pal.Stone, r == rows - 1 ? Pal.Moss : -1);
                    x += w;
                }
            }
            return k.Build("Wall");
        }

        /// <summary>The village gate: a plank door with gold bands and a sun, 4 wide and 3 high.</summary>
        public static Mesh GateDoor()
        {
            var k = new MeshKit();
            for (int i = 0; i < 8; i++)
                k.Box(new Vector3(-1.75f + i * 0.5f, 1.5f, 0f), new Vector3(0.48f, 3f, 0.5f), i % 2 == 0 ? Pal.Purple : Pal.Lavender, Pal.PurpleLight);
            k.Box(new Vector3(0f, 0.6f, 0f), new Vector3(4f, 0.2f, 0.6f), Pal.Gold);
            k.Box(new Vector3(0f, 2.5f, 0f), new Vector3(4f, 0.2f, 0.6f), Pal.Gold);
            k.Blob(new Vector3(0f, 1.55f, -0.28f), new Vector3(0.45f, 0.45f, 0.08f), Pal.Gold, null, 0f, 1);
            return k.Build("VillageGate");
        }

        /// <summary>
        /// The door of a Lantern Room: a small stone house front with a dark doorway and a lamp bracket above it.
        /// The lamp itself is <see cref="RoomDoorLamp"/>, a separate piece that glows once the room is solved.
        /// </summary>
        public static Mesh RoomDoor()
        {
            var k = new MeshKit();
            k.Box(new Vector3(-0.95f, 1.2f, 0f), new Vector3(0.7f, 2.4f, 0.8f), Pal.Stone, Pal.StoneDark);
            k.Box(new Vector3(0.95f, 1.2f, 0f), new Vector3(0.7f, 2.4f, 0.8f), Pal.Stone, Pal.StoneDark);
            k.Box(new Vector3(0f, 2.55f, 0f), new Vector3(2.8f, 0.5f, 0.9f), Pal.Purple, Pal.PurpleLight);
            k.Box(new Vector3(0f, 1.15f, 0.1f), new Vector3(1.2f, 2.3f, 0.5f), Pal.Navy);
            k.Prism(new Vector3(0f, 2.8f, 0f), 0.34f, 0.26f, 0.12f, 6, Pal.Gold);
            k.Box(new Vector3(0f, 0.06f, -0.7f), new Vector3(1.6f, 0.12f, 0.7f), Pal.StoneDark, Pal.Stone);
            return k.Build("RoomDoor");
        }

        /// <summary>The lamp over a Lantern Room's door and the light in its doorway.</summary>
        public static Mesh RoomDoorLamp()
        {
            var k = new MeshKit();
            k.Blob(new Vector3(0f, 3.2f, 0f), Vector3.one * 0.32f, Pal.Gold, null, 0f, 1);
            k.Box(new Vector3(0f, 1.15f, -0.17f), new Vector3(1.1f, 2.2f, 0.05f), Pal.Gold);
            return k.Build("RoomDoorLamp");
        }

        /// <summary>The lantern Lumo carries: a small gold cage. The light inside is a separate glowing piece.</summary>
        public static Mesh LanternCage()
        {
            var k = new MeshKit();
            k.Prism(new Vector3(0f, 0f, 0f), 0.09f, 0.09f, 0.03f, 6, Pal.Gold, Pal.Gold, 0f, true);
            k.Prism(new Vector3(0f, 0.19f, 0f), 0.1f, 0.02f, 0.07f, 6, Pal.Gold);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                k.Box(new Vector3(Mathf.Cos(a) * 0.08f, 0.11f, Mathf.Sin(a) * 0.08f), new Vector3(0.02f, 0.18f, 0.02f), Pal.Gold);
            }
            return k.Build("LanternCage");
        }

        static void Oval(MeshKit k, Vector3 c, float rx, float rz)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                k.Tri(c, c + new Vector3(Mathf.Cos(a1) * rx, 0f, Mathf.Sin(a1) * rz), c + new Vector3(Mathf.Cos(a0) * rx, 0f, Mathf.Sin(a0) * rz), Pal.White);
            }
        }
    }
}
