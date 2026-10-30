using System.Collections.Generic;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// Meshes for what the player chooses (docs/09 "Lumo kostümleri", docs/12 "Lumo'nun kıyısı"): Lumo's costume
    /// accessories, made to sit on Props.LumoBody (head top ≈ 0.76, face towards −z), and the shore decorations, which
    /// reuse the island props. Atlas-colored like every other prop; built once and cached.
    /// </summary>
    public static class Wearables
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        /// <summary>The accessory of a costume, or null for the default (and for store costumes not drawn yet).</summary>
        public static Mesh Costume(string id)
        {
            switch (id)
            {
                case "captain": return Cached("costume:captain", Captain);
                case "flowers": return Cached("costume:flowers", Flowers);
                case "scarf": return Cached("costume:scarf", Scarf);
                case "crown": return Cached("costume:crown", Crown);
                default: return null;
            }
        }

        /// <summary>Bay Kabuk's hat, Lumo size: white crown, navy band, a short visor to the front.</summary>
        static Mesh Captain()
        {
            var k = new MeshKit();
            k.Prism(new Vector3(0f, 0.7f, 0f), 0.2f, 0.22f, 0.07f, 12, Pal.Navy);
            k.Prism(new Vector3(0f, 0.77f, 0f), 0.22f, 0.25f, 0.1f, 12, Pal.White, Pal.White);
            k.Box(new Vector3(0f, 0.71f, -0.21f), new Vector3(0.26f, 0.025f, 0.12f), Pal.Ink, -1, Quaternion.Euler(-12f, 0f, 0f));
            k.Blob(new Vector3(0f, 0.81f, -0.22f), Vector3.one * 0.03f, Pal.Gold);
            return k.Build("CostumeCaptain");
        }

        /// <summary>A ring of pink and yellow blossoms with a few leaves.</summary>
        static Mesh Flowers()
        {
            var k = new MeshKit();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                var at = new Vector3(Mathf.Cos(a) * 0.2f, 0.72f + Mathf.Sin(a * 2f) * 0.01f, Mathf.Sin(a) * 0.2f);
                k.Blob(at, new Vector3(0.065f, 0.05f, 0.065f), i % 2 == 0 ? Pal.FlowerPink : Pal.FlowerYellow);
                k.Blob(at + Vector3.up * 0.03f, Vector3.one * 0.022f, i % 2 == 0 ? Pal.FlowerYellow : Pal.White);
                if (i % 2 == 1)
                    k.Blob(new Vector3(Mathf.Cos(a + 0.4f) * 0.23f, 0.7f, Mathf.Sin(a + 0.4f) * 0.23f), new Vector3(0.05f, 0.015f, 0.025f), Pal.Leaf,
                        null, 0f, 0, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
            }
            return k.Build("CostumeFlowers");
        }

        /// <summary>A red scarf round the middle with one end hanging at the side.</summary>
        static Mesh Scarf()
        {
            var k = new MeshKit();
            k.Hoop(new Vector3(0f, 0.27f, 0f), 0.33f, 0.33f, 0.08f, 0.09f, 14, Pal.CoralRed, Quaternion.Euler(90f, 0f, 0f));
            k.Box(new Vector3(0.2f, 0.16f, -0.27f), new Vector3(0.1f, 0.2f, 0.04f), Pal.CoralRed, -1, Quaternion.Euler(0f, 20f, 12f));
            k.Box(new Vector3(0.22f, 0.05f, -0.28f), new Vector3(0.11f, 0.03f, 0.045f), Pal.White, -1, Quaternion.Euler(0f, 20f, 12f));
            return k.Build("CostumeScarf");
        }

        /// <summary>A small gold crown with crystal points.</summary>
        static Mesh Crown()
        {
            var k = new MeshKit();
            k.Prism(new Vector3(0f, 0.7f, 0f), 0.17f, 0.19f, 0.08f, 10, Pal.Gold, Pal.Gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + Mathf.PI / 2f;
                var at = new Vector3(Mathf.Cos(a) * 0.16f, 0.78f, Mathf.Sin(a) * 0.16f);
                k.Cone(at, 0.05f, 0.1f, 4, Pal.Gold);
                k.Blob(at + Vector3.up * 0.1f, Vector3.one * 0.025f, i % 2 == 0 ? Pal.Crystal : Pal.CoralPink);
            }
            k.Blob(new Vector3(0f, 0.74f, -0.18f), Vector3.one * 0.035f, Pal.Crystal);
            return k.Build("CostumeCrown");
        }

        // --------------------------------------------------------------------------------------------------- Shore

        /// <summary>A shore decoration's mesh and the scale it stands at on the beach (props are island sized).</summary>
        public static (Mesh mesh, float scale) ShoreItem(string id)
        {
            switch (id)
            {
                case "coral": return (Cached("shore:coral", () => Props.Coral(0, Pal.CoralRed)), 0.8f);
                case "pumpkin": return (Cached("shore:pumpkin", () => Props.Pumpkin(1)), 1f);
                case "cactus": return (Cached("shore:cactus", () => Props.Cactus(0)), 0.7f);
                case "pine": return (Cached("shore:pine", () => Props.Pine(0)), 0.6f);
                case "ice": return (Cached("shore:ice", () => Props.IceChunk(1)), 0.6f);
                case "crystal": return (Cached("shore:crystal", () => Props.Crystal(0)), 0.7f);
                case "clock": return (Cached("shore:clock", Props.ClockTower), 0.28f);
                case "flower": return (Cached("shore:flower", () => Props.Flower(0, Pal.FlowerPink)), 2f);
                case "shell": return (Cached("shore:shell", () => Props.Shell(0)), 2f);
                case "mailbox": return (Cached("shore:mailbox", Props.Mailbox), 0.9f);
                case "tree": return (Cached("shore:tree", () => Props.RoundTree(0, Pal.Leaf)), 0.6f);
                case "palm": return (Cached("shore:palm", () => Props.Palm(1)), 0.55f);
                case "lamp": return (Cached("shore:lamp", Props.LampPost), 1.1f);
                case "crab": return (Cached("shore:crab", Props.Crab), 1.2f);
                default: return (null, 1f);
            }
        }
    }
}
