using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>Reads Assets/Islands/&lt;nn&gt;.json (docs/v3/04 "Veri").</summary>
    public static class IslandJson
    {
        public static IslandData Parse(string json)
        {
            object root;
            try
            {
                root = MiniJson.Parse(json);
            }
            catch (FormatException e)
            {
                throw new IslandFormatException("Invalid JSON: " + e.Message);
            }
            if (!(root is Dictionary<string, object> o)) throw new IslandFormatException("Island root must be an object");

            var island = new IslandData { Id = Text(o, "id", "island", required: true) };
            string ctx = "Island " + island.Id;

            foreach (var z in Objects(o, "zones", ctx))
                island.Zones.Add(new ZoneData
                {
                    Id = Text(z, "id", ctx + " zone", required: true),
                    OpensWith = Text(z, "opensWith", ctx + " zone", required: false),
                });

            foreach (var c in Objects(o, "clues", ctx))
            {
                string id = Text(c, "id", ctx + " clue", required: true);
                island.Clues.Add(new ClueData
                {
                    Id = id,
                    Kind = Kind(Text(c, "kind", ctx + " clue " + id, required: true), ctx + " clue " + id),
                    Zone = Text(c, "zone", ctx + " clue " + id, required: true),
                    NeedsLight = Flag(c, "needsLight", ctx + " clue " + id),
                    After = Text(c, "after", ctx + " clue " + id, required: false),
                });
            }
            return island;
        }

        static ClueKind Kind(string s, string ctx)
        {
            switch (s)
            {
                case "track": return ClueKind.Track;
                case "sign": return ClueKind.Sign;
                case "note": return ClueKind.Note;
                case "creature": return ClueKind.Creature;
                default: throw new IslandFormatException($"{ctx}: unknown kind '{s}'");
            }
        }

        static IEnumerable<Dictionary<string, object>> Objects(Dictionary<string, object> o, string key, string ctx)
        {
            if (!o.TryGetValue(key, out var v) || v == null) yield break;
            if (!(v is List<object> list)) throw new IslandFormatException($"{ctx}: {key} must be an array");
            foreach (var item in list)
                yield return item as Dictionary<string, object> ?? throw new IslandFormatException($"{ctx}: {key} must hold objects");
        }

        static string Text(Dictionary<string, object> o, string key, string ctx, bool required)
        {
            if (!o.TryGetValue(key, out var v) || v == null)
            {
                if (required) throw new IslandFormatException($"{ctx}: missing '{key}'");
                return null;
            }
            return v as string ?? throw new IslandFormatException($"{ctx}: '{key}' must be a string");
        }

        static bool Flag(Dictionary<string, object> o, string key, string ctx)
        {
            if (!o.TryGetValue(key, out var v) || v == null) return false;
            return v is bool b ? b : throw new IslandFormatException($"{ctx}: '{key}' must be true or false");
        }
    }
}
