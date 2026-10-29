using System.Collections.Generic;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>What decorates an island's rim (docs/02 "Yedi ada", docs/09).</summary>
    public enum PropKind
    {
        Coral, Palm, Shell, Pumpkin, Windmill, RoundTree, Cactus, Dune, Mailbox, Pine, IceChunk, SnowMound,
        Crystal, CaveRock, ClockTower, Flower, Rock,
    }

    public readonly struct PropSpot
    {
        public readonly PropKind Kind;
        public readonly Vector3 Position;
        public readonly float Yaw;
        public readonly float Scale;
        public readonly int Variant;

        public PropSpot(PropKind kind, Vector3 position, float yaw, float scale, int variant)
        {
            Kind = kind;
            Position = position;
            Yaw = yaw;
            Scale = scale;
            Variant = variant;
        }
    }

    /// <summary>One island's look: ground colors, lighthouse band and what grows around the board.</summary>
    public sealed class IslandDesign
    {
        public int Island;
        public string Name;
        public int Top, Rim, Cliff, Beach;
        public (PropKind kind, int count)[] Props;
        /// <summary>Plants and animals that appear only once the island's lighthouse burns again.</summary>
        public (PropKind kind, int count)[] Life;
        public int TileA = Pal.Shell, TileB = Pal.TileB;

        public int Band => Pal.Band[Island];

        /// <summary>Where the archipelago puts this island: a gentle S across the sea, west to east.</summary>
        public Vector3 Position => new Vector3((Island - 4) * 36f, 0f, Island % 2 == 0 ? 10f : -8f);

        /// <summary>
        /// Deterministic spots for <paramref name="list"/> on the hilly rim around the board, kept off the front (south)
        /// so the camera always sees the board. The lighthouse stands behind the board, north.
        /// </summary>
        public List<PropSpot> Spots((PropKind kind, int count)[] list, int salt)
        {
            var rng = new System.Random(Island * 97 + salt);
            var spots = new List<PropSpot>();
            int total = 0;
            foreach (var (_, count) in list) total += count;
            int n = 0;
            foreach (var (kind, count) in list)
            {
                for (int i = 0; i < count; i++, n++)
                {
                    // Spread around the back and the sides: angles from 200° (west, front-left) through north to 340°.
                    float t = (n + (float)rng.NextDouble() * 0.6f) / Mathf.Max(1, total);
                    float deg = Mathf.Lerp(-20f, 200f, t);
                    if (deg > 80f && deg < 100f) deg += deg < 90f ? -14f : 14f; // keep the lighthouse spot clear
                    float a = deg * Mathf.Deg2Rad;
                    float r = World.Props.PlateauRadius + 0.9f + (float)rng.NextDouble() * 1.6f;
                    float h = Mathf.Clamp01(Mathf.Sin(a) * 0.8f + 0.35f) * 0.9f + 0.15f;
                    spots.Add(new PropSpot(kind, new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), (float)rng.NextDouble() * 360f,
                        0.8f + (float)rng.NextDouble() * 0.45f, rng.Next(3)));
                }
            }
            return spots;
        }

        public static readonly IslandDesign[] All =
        {
            new IslandDesign
            {
                Island = 1, Name = "RedCoral", Top = Pal.Sand, Rim = Pal.SandDark, Cliff = Pal.Rock, Beach = Pal.Sand,
                Props = new[] { (PropKind.Coral, 9), (PropKind.Palm, 2), (PropKind.Rock, 5), (PropKind.Shell, 3) },
                Life = new[] { (PropKind.Flower, 6) },
            },
            new IslandDesign
            {
                Island = 2, Name = "OrangeHarvest", Top = Pal.Grass, Rim = Pal.GrassDark, Cliff = Pal.Rock, Beach = Pal.Sand,
                Props = new[] { (PropKind.Pumpkin, 7), (PropKind.Windmill, 1), (PropKind.RoundTree, 3), (PropKind.Rock, 3) },
                Life = new[] { (PropKind.Flower, 6) },
                TileA = Pal.Wheat, TileB = Pal.TileB,
            },
            new IslandDesign
            {
                Island = 3, Name = "YellowSands", Top = Pal.Dune, Rim = Pal.SandDark, Cliff = Pal.SandDark, Beach = Pal.Sand,
                Props = new[] { (PropKind.Cactus, 5), (PropKind.Dune, 4), (PropKind.Mailbox, 1), (PropKind.Rock, 3) },
                Life = new[] { (PropKind.Flower, 4) },
            },
            new IslandDesign
            {
                Island = 4, Name = "GreenForest", Top = Pal.Grass, Rim = Pal.LeafDark, Cliff = Pal.RockDark, Beach = Pal.SandDark,
                Props = new[] { (PropKind.Pine, 7), (PropKind.RoundTree, 4), (PropKind.Rock, 3) },
                Life = new[] { (PropKind.Flower, 7) },
            },
            new IslandDesign
            {
                Island = 5, Name = "BlueGlacier", Top = Pal.Snow, Rim = Pal.Ice, Cliff = Pal.IceDeep, Beach = Pal.Snow,
                Props = new[] { (PropKind.IceChunk, 7), (PropKind.SnowMound, 4), (PropKind.Pine, 2) },
                Life = new[] { (PropKind.Flower, 3) },
                TileA = Pal.Ice, TileB = Pal.Snow,
            },
            new IslandDesign
            {
                Island = 6, Name = "IndigoCave", Top = Pal.CaveRock, Rim = Pal.Navy, Cliff = Pal.CaveRock, Beach = Pal.Stone,
                Props = new[] { (PropKind.Crystal, 8), (PropKind.CaveRock, 6) },
                Life = new[] { (PropKind.Flower, 3) },
                TileA = Pal.Stone, TileB = Pal.StoneDark,
            },
            new IslandDesign
            {
                Island = 7, Name = "PurpleClockTower", Top = Pal.Lavender, Rim = Pal.Purple, Cliff = Pal.Rock, Beach = Pal.Sand,
                Props = new[] { (PropKind.ClockTower, 1), (PropKind.RoundTree, 5), (PropKind.Rock, 3), (PropKind.Crystal, 2) },
                Life = new[] { (PropKind.Flower, 6) },
                TileA = Pal.PurpleLight, TileB = Pal.Lavender,
            },
        };

        public static IslandDesign Of(int island) => All[Mathf.Clamp(island, 1, All.Length) - 1];
    }
}
