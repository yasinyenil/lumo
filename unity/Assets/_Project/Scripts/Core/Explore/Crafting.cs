using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>What a combination made: a recipe, or an Odd Mix (docs/v3/01 "Tuhaf Karışım") that is never an error.</summary>
    public readonly struct CraftResult
    {
        /// <summary>The recipe the inputs matched, or null for an odd mix.</summary>
        public readonly RecipeData Recipe;
        /// <summary>"odd-0".."odd-7" for an odd mix, otherwise null. The same inputs always give the same one.</summary>
        public readonly string OddMix;

        public CraftResult(RecipeData recipe, string oddMix)
        {
            Recipe = recipe;
            OddMix = oddMix;
        }
    }

    /// <summary>The workshop's table of what makes what. Order of inputs never matters; amounts do.</summary>
    public static class Crafting
    {
        public const int OddMixes = 8;
        public const int MinInputs = 2;
        public const int MaxInputs = 4;

        public static CraftResult Combine(IReadOnlyList<RecipeData> recipes, IReadOnlyList<string> inputs)
        {
            var sorted = Sorted(inputs);
            foreach (var r in recipes)
                if (Same(Sorted(r.Inputs), sorted)) return new CraftResult(r, null);
            return new CraftResult(null, "odd-" + Hash(sorted) % OddMixes);
        }

        static List<string> Sorted(IReadOnlyList<string> items)
        {
            var list = new List<string>(items);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        static bool Same(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // FNV-1a over the characters: string.GetHashCode differs between runs and platforms.
        static uint Hash(List<string> sorted)
        {
            uint h = 2166136261;
            foreach (var s in sorted)
            {
                foreach (char c in s) h = (h ^ c) * 16777619;
                h = (h ^ '+') * 16777619;
            }
            return h;
        }
    }
}
