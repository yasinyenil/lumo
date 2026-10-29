using System.Collections.Generic;
using UnityEngine;

namespace Lumo.Game.World
{
    /// <summary>
    /// The shared materials of the low-poly world, made once by Lumo → World and saved as assets so builds include
    /// their shaders (URP Simple Lit, Particles Unlit). Runtime code clones Tint/Glow for pieces whose color changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Lumo/World Kit")]
    public sealed class WorldKit : ScriptableObject
    {
        [Tooltip("Palette atlas material: every static island mesh uses it (one batch per island).")]
        public Material atlas;
        [Tooltip("Same meshes under the Gray Fog: the desaturated atlas.")]
        public Material atlasFaded;
        [Tooltip("Opaque, white base: cloned per colored piece.")]
        public Material tint;
        [Tooltip("Transparent: fog puffs, ice, glass panes, Sisli's soft glow.")]
        public Material tintTransparent;
        [Tooltip("Emissive: lighthouse lamp, lit lamps, Lumo.")]
        public Material glow;
        [Tooltip("Additive, unlit: light beams and marks.")]
        public Material beam;
        public Material water;

        readonly Dictionary<(Material, Color), Material> _cache = new Dictionary<(Material, Color), Material>();

        /// <summary>A shared material of <paramref name="template"/> in <paramref name="color"/>; one per color.</summary>
        public Material Colored(Material template, Color color)
        {
            if (_cache.TryGetValue((template, color), out var m) && m != null) return m;
            m = new Material(template) { name = template.name + " " + ColorUtility.ToHtmlStringRGBA(color), enableInstancing = true };
            SetColor(m, color);
            _cache[(template, color)] = m;
            return m;
        }

        /// <summary>A private copy for a piece that animates its color every frame.</summary>
        public Material Own(Material template, Color color)
        {
            var m = new Material(template) { name = template.name + " (piece)" };
            SetColor(m, color);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty(BaseColor)) m.SetColor(BaseColor, c);
            if (m.HasProperty(EmissionColor)) m.SetColor(EmissionColor, new Color(c.r, c.g, c.b) * EmissionStrength(m));
        }

        static float EmissionStrength(Material m) => m.IsKeywordEnabled("_EMISSION") ? 1.6f : 0f;

        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    }
}
