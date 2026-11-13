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
                    OpensWith = OptionalRef(z, "opensWith", ctx + " zone"),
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

            foreach (var i in Objects(o, "items", ctx))
                island.Items.Add(new ItemSpawn
                {
                    Id = Text(i, "id", ctx + " item", required: true),
                    Item = Text(i, "item", ctx + " item", required: true),
                    Zone = Text(i, "zone", ctx + " item", required: true),
                });

            foreach (var q in Objects(o, "quests", ctx))
            {
                var quest = new QuestData { Id = Text(q, "id", ctx + " quest", required: true) };
                quest.Zone = Text(q, "zone", ctx + " quest " + quest.Id, required: true);
                foreach (var s in Strings(q, "needs", ctx + " quest " + quest.Id)) quest.Needs.Add(ParseRef(s, ctx + " quest " + quest.Id));
                foreach (var s in Strings(q, "gives", ctx + " quest " + quest.Id)) quest.Gives.Add(ParseRef(s, ctx + " quest " + quest.Id));
                island.Quests.Add(quest);
            }

            foreach (var r in Objects(o, "recipes", ctx))
            {
                var recipe = new RecipeData { Id = Text(r, "id", ctx + " recipe", required: true) };
                recipe.Output = Text(r, "output", ctx + " recipe " + recipe.Id, required: true);
                recipe.Inputs.AddRange(Strings(r, "inputs", ctx + " recipe " + recipe.Id));
                recipe.Steps.AddRange(Strings(r, "steps", ctx + " recipe " + recipe.Id));
                island.Recipes.Add(recipe);
            }

            foreach (var r in Objects(o, "rooms", ctx))
            {
                string id = Text(r, "id", ctx + " room", required: true);
                island.Rooms.Add(new RoomData
                {
                    Id = id,
                    Level = Text(r, "level", ctx + " room " + id, required: true),
                    Zone = Text(r, "zone", ctx + " room " + id, required: true),
                    Required = Flag(r, "required", ctx + " room " + id),
                });
            }
            return island;
        }

        static Ref ParseRef(string text, string ctx)
            => Ref.TryParse(text, out var r) ? r : throw new IslandFormatException($"{ctx}: '{text}' must look like clue:id, quest:id, craft:id, item:name, recipe:id or room:id");

        static Ref? OptionalRef(Dictionary<string, object> o, string key, string ctx)
        {
            string text = Text(o, key, ctx, required: false);
            return text == null ? (Ref?)null : ParseRef(text, ctx);
        }

        static List<string> Strings(Dictionary<string, object> o, string key, string ctx)
        {
            var result = new List<string>();
            if (!o.TryGetValue(key, out var v) || v == null) return result;
            if (!(v is List<object> list)) throw new IslandFormatException($"{ctx}: {key} must be an array");
            foreach (var item in list)
                result.Add(item as string ?? throw new IslandFormatException($"{ctx}: {key} must hold strings"));
            return result;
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
