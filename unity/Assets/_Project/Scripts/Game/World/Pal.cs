using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// The world's colors as swatches of one 16×16 palette atlas (docs/09 "Low-poly kit"). Every generated mesh
    /// points its UVs at a swatch, so the whole island shares one texture and one material and batches together.
    /// A "faded" atlas holds the same swatches desaturated for islands still under the Gray Fog.
    /// </summary>
    public static class Pal
    {
        public const int Grid = 16;

        public const int Sand = 0, SandDark = 1, Rock = 2, RockDark = 3, Grass = 4, GrassDark = 5, CoralRed = 6,
            CoralPink = 7, CoralPurple = 8, White = 9, Roof = 10, Wood = 11, Leaf = 12, LeafDark = 13, Pumpkin = 14,
            Stem = 15, Cactus = 16, Dune = 17, Pine = 18, Ice = 19, IceDeep = 20, Snow = 21, Crystal = 22,
            CrystalLight = 23, CaveRock = 24, Purple = 25, PurpleLight = 26, Gold = 27, Mirror = 28, Moss = 29,
            FlowerPink = 30, FlowerYellow = 31, Crab = 32, Ink = 33, Cheek = 34, LumoYellow = 35, TileA = 36,
            TileB = 37, Stone = 38, StoneDark = 39, Wheat = 40, Shell = 41, Orange = 42, Mail = 43, Bark = 44,
            Lavender = 45, Clock = 46, Navy = 47, Teal = 48;

        /// <summary>The lighthouse bands: index = island (1–7); 0 is unused.</summary>
        public static readonly int[] Band = { CoralRed, CoralRed, Orange, FlowerYellow, Grass, IceDeep, Navy, Purple };

        static readonly Color32[] Colors =
        {
            C(0xF4DDB0), C(0xE2C089), C(0xA49B8F), C(0x7E766D), C(0x8CCB6A), C(0x5FA552), C(0xF0605A),
            C(0xF7A1B5), C(0xB07CD8), C(0xFFFBF2), C(0x3B3F6B), C(0xA9744F), C(0x7BC86A), C(0x4E9A57), C(0xF59A3C),
            C(0x6F8E3D), C(0x6DB46A), C(0xEBC983), C(0x3E8A5B), C(0xBDE6F6), C(0x6FB6E6), C(0xF4FAFF), C(0x7B7CF0),
            C(0xB9BCFF), C(0x4F4A73), C(0x9B5DE5), C(0xCFB3F6), C(0xFFC857), C(0xCFEAF5), C(0x6E9E4C),
            C(0xFF8FB0), C(0xFFD84D), C(0xEE6A4C), C(0x2B2236), C(0xFF9FA0), C(0xFFE066), C(0xEFD9AE),
            C(0xE6CC9A), C(0xB9AEA0), C(0x8C8276), C(0xE9C46A), C(0xF7D8C8), C(0xF4A259), C(0xE65F5C), C(0x7A5136),
            C(0xC8B6E2), C(0xFFF3D6), C(0x2E3F7F), C(0x3FB8A4),
        };

        static Color32 C(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static Color Of(int index) => Colors[index];

        /// <summary>Texture coordinate of a swatch's center.</summary>
        public static Vector2 Uv(int index) => new Vector2((index % Grid + 0.5f) / Grid, (index / Grid + 0.5f) / Grid);

        /// <summary>The atlas: <see cref="Grid"/>² swatches of 16 pixels; the faded one is grayer and a little darker.</summary>
        public static Texture2D BuildAtlas(bool faded)
        {
            const int cell = 16, size = Grid * cell;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = faded ? "PaletteFaded" : "Palette" };
            var px = new Color32[size * size];
            for (int i = 0; i < Grid * Grid; i++)
            {
                Color c = i < Colors.Length ? (Color)Colors[i] : new Color(1f, 0f, 1f);
                if (faded)
                {
                    float g = c.grayscale;
                    c = Color.Lerp(c, new Color(g, g, g), 0.78f) * 0.82f;
                    c.a = 1f;
                }
                int cx = i % Grid, cy = i / Grid;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    px[(cy * cell + y) * size + cx * cell + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
