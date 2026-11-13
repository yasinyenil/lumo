using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>How a clue is read (docs/v3/01 "İpucu sistemi").</summary>
    public enum ClueKind { Track, Sign, Note, Creature }

    /// <summary>What a requirement or reward refers to: "clue:id", "quest:id", "craft:recipe", "item:name", "recipe:id".</summary>
    public enum RefKind { Clue, Quest, Craft, Item, Recipe, Room }

    /// <summary>
    /// A reference in island data, written "kind:id". As a requirement: the clue is found, the quest is done, the
    /// recipe has been crafted, the item is carried, the recipe card is known. As a reward: an item or a recipe card.
    /// </summary>
    public readonly struct Ref : IEquatable<Ref>
    {
        public readonly RefKind Kind;
        public readonly string Id;

        public Ref(RefKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public static bool TryParse(string text, out Ref result)
        {
            result = default;
            int colon = text == null ? -1 : text.IndexOf(':');
            if (colon <= 0 || colon == text.Length - 1) return false;
            RefKind kind;
            switch (text.Substring(0, colon))
            {
                case "clue": kind = RefKind.Clue; break;
                case "quest": kind = RefKind.Quest; break;
                case "craft": kind = RefKind.Craft; break;
                case "item": kind = RefKind.Item; break;
                case "recipe": kind = RefKind.Recipe; break;
                case "room": kind = RefKind.Room; break;
                default: return false;
            }
            result = new Ref(kind, text.Substring(colon + 1));
            return true;
        }

        public bool Equals(Ref other) => Kind == other.Kind && Id == other.Id;
        public override bool Equals(object obj) => obj is Ref other && Equals(other);
        public override int GetHashCode() => ((int)Kind * 397) ^ (Id == null ? 0 : Id.GetHashCode());
        public override string ToString() => Kind.ToString().ToLowerInvariant() + ":" + Id;
    }

    /// <summary>One clue of a trail. It can be found once the clue it comes <see cref="After"/> is found.</summary>
    public sealed class ClueData
    {
        public string Id;
        public ClueKind Kind;
        public string Zone;
        /// <summary>Found by shining the lantern on it; otherwise by interacting with it.</summary>
        public bool NeedsLight;
        /// <summary>Id of the clue that leads here, or null for the head of a trail.</summary>
        public string After;
    }

    /// <summary>A bounded part of an island. Open from the start, or opened by a clue, a quest or a crafted recipe.</summary>
    public sealed class ZoneData
    {
        public string Id;
        /// <summary>What opens this zone, or null when it is open from the start.</summary>
        public Ref? OpensWith;
    }

    /// <summary>A place where an ingredient can be picked up. Ingredients never run out (docs/v3/01 "İlerleme").</summary>
    public sealed class ItemSpawn
    {
        public string Id;
        public string Item;
        public string Zone;
    }

    /// <summary>Something an islander asks for. Item needs are handed over; the rest only have to be true.</summary>
    public sealed class QuestData
    {
        public string Id;
        public string Zone;
        public readonly List<Ref> Needs = new List<Ref>();
        public readonly List<Ref> Gives = new List<Ref>();
    }

    /// <summary>A workshop recipe (docs/v3/01 "Atölye"): these inputs, in any order, make the output. Steps are for the presentation.</summary>
    public sealed class RecipeData
    {
        public string Id;
        public readonly List<string> Inputs = new List<string>();
        public readonly List<string> Steps = new List<string>();
        public string Output;
    }

    /// <summary>
    /// A Lantern Room (docs/v3/01 "Fener Odası"): a door in the world to one of the grid puzzles in Assets/Levels.
    /// The puzzle's own rules are untouched; the island only knows whether the room has been solved.
    /// </summary>
    public sealed class RoomData
    {
        public string Id;
        /// <summary>The level id, e.g. "01-01".</summary>
        public string Level;
        public string Zone;
        /// <summary>The island is not finished without it. Optional rooms are extra.</summary>
        public bool Required;
    }

    /// <summary>The rules side of an island (docs/v3/04): zones, clue trails, ingredients, quests and recipes. Positions live in the scene.</summary>
    public sealed class IslandData
    {
        public string Id;
        public readonly List<ZoneData> Zones = new List<ZoneData>();
        public readonly List<ClueData> Clues = new List<ClueData>();
        public readonly List<ItemSpawn> Items = new List<ItemSpawn>();
        public readonly List<QuestData> Quests = new List<QuestData>();
        public readonly List<RecipeData> Recipes = new List<RecipeData>();
        public readonly List<RoomData> Rooms = new List<RoomData>();

        public RoomData Room(string id)
        {
            foreach (var r in Rooms) if (r.Id == id) return r;
            return null;
        }

        public ZoneData Zone(string id)
        {
            foreach (var z in Zones) if (z.Id == id) return z;
            return null;
        }

        public ClueData Clue(string id)
        {
            foreach (var c in Clues) if (c.Id == id) return c;
            return null;
        }

        public ItemSpawn Item(string id)
        {
            foreach (var i in Items) if (i.Id == id) return i;
            return null;
        }

        public QuestData Quest(string id)
        {
            foreach (var q in Quests) if (q.Id == id) return q;
            return null;
        }

        public RecipeData Recipe(string id)
        {
            foreach (var r in Recipes) if (r.Id == id) return r;
            return null;
        }
    }

    public sealed class IslandFormatException : Exception
    {
        public IslandFormatException(string message) : base(message) { }
    }
}
