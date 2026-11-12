using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>
    /// Content checks for an island and the "next step" help (docs/v3/01 "Yardım merdiveni"): the same idea as
    /// <see cref="Solver"/> for puzzle rooms.
    /// </summary>
    public static class WorldSolver
    {
        /// <summary>
        /// The next useful thing to do, or null when nothing is left: find a clue that is ready, hand in a quest,
        /// make something that is still needed, pick up an ingredient that is still needed. Always the first in data order.
        /// </summary>
        public static WorldEvent? NextStep(IslandData island, WorldState state)
        {
            foreach (var c in island.Clues)
            {
                if (state.Status(c.Id) != ClueStatus.Ready) continue;
                return c.NeedsLight ? WorldEvent.Light(c.Id) : WorldEvent.Interact(c.Id);
            }
            foreach (var r in island.Rooms)
                if (r.Required && state.CanEnter(r.Id) && !state.IsSolved(r.Id)) return WorldEvent.Room(r.Id);
            foreach (var q in island.Quests)
                if (state.CanFinish(q.Id)) return WorldEvent.Quest(q.Id);
            foreach (var r in island.Recipes)
                if (Wanted(island, state, r) && state.CanCraft(r.Id)) return WorldEvent.Craft(r.Id);
            foreach (var s in island.Items)
                if (state.CanPick(s.Id) && state.Count(s.Item) < WantedCount(island, state, s.Item)) return WorldEvent.Pick(s.Id);
            // Optional rooms last: they are extra, never in the way of the story.
            foreach (var r in island.Rooms)
                if (state.CanEnter(r.Id) && !state.IsSolved(r.Id)) return WorldEvent.Room(r.Id);
            return null;
        }

        // A recipe is worth making while it has never been made, or while an open quest is short of its output.
        static bool Wanted(IslandData island, WorldState state, RecipeData recipe)
            => !state.HasCrafted(recipe.Id) || state.Count(recipe.Output) < QuestNeed(island, state, recipe.Output);

        static int QuestNeed(IslandData island, WorldState state, string item)
        {
            int most = 0;
            foreach (var q in island.Quests)
            {
                if (state.IsDone(q.Id)) continue;
                int n = 0;
                foreach (var need in q.Needs) if (need.Kind == RefKind.Item && need.Id == item) n++;
                most = Math.Max(most, n);
            }
            return most;
        }

        static int WantedCount(IslandData island, WorldState state, string item)
        {
            int most = QuestNeed(island, state, item);
            foreach (var r in island.Recipes)
            {
                if (!Wanted(island, state, r)) continue;
                int n = 0;
                foreach (var input in r.Inputs) if (input == item) n++;
                most = Math.Max(most, n);
            }
            return most;
        }

        /// <summary>Problems that would make the island unfinishable or unfair; empty when it is fine.</summary>
        public static List<string> Check(IslandData island)
        {
            var problems = new List<string>();
            var zones = Ids(island.Zones, z => z.Id, "Zone", problems);
            var clues = Ids(island.Clues, c => c.Id, "Clue", problems);
            var quests = Ids(island.Quests, q => q.Id, "Quest", problems);
            var recipes = Ids(island.Recipes, r => r.Id, "Recipe", problems);
            Ids(island.Items, s => s.Id, "Item spawn", problems);
            var rooms = Ids(island.Rooms, r => r.Id, "Room", problems);

            bool start = false;
            foreach (var z in island.Zones) start |= z.OpensWith == null;
            if (!start) problems.Add("No zone is open from the start");

            // Everything an item can come from: a spawn, a recipe, a quest's gift.
            var items = new HashSet<string>();
            foreach (var s in island.Items) if (!string.IsNullOrEmpty(s.Item)) items.Add(s.Item);
            foreach (var r in island.Recipes) if (!string.IsNullOrEmpty(r.Output)) items.Add(r.Output);
            foreach (var q in island.Quests)
                foreach (var gift in q.Gives) if (gift.Kind == RefKind.Item) items.Add(gift.Id);

            bool Known(Ref r)
            {
                switch (r.Kind)
                {
                    case RefKind.Clue: return clues.Contains(r.Id);
                    case RefKind.Quest: return quests.Contains(r.Id);
                    case RefKind.Room: return rooms.Contains(r.Id);
                    case RefKind.Craft:
                    case RefKind.Recipe: return recipes.Contains(r.Id);
                    default: return items.Contains(r.Id);
                }
            }

            foreach (var c in island.Clues)
            {
                if (c.Zone == null || !zones.Contains(c.Zone)) problems.Add($"Clue {c.Id} is in unknown zone {c.Zone}");
                if (c.After != null && !clues.Contains(c.After)) problems.Add($"Clue {c.Id} comes after unknown clue {c.After}");
            }
            foreach (var z in island.Zones)
                if (z.OpensWith != null && !Known(z.OpensWith.Value)) problems.Add($"Zone {z.Id} opens with unknown {z.OpensWith}");
            foreach (var s in island.Items)
            {
                if (string.IsNullOrEmpty(s.Item)) problems.Add($"Item spawn {s.Id} has no item");
                if (s.Zone == null || !zones.Contains(s.Zone)) problems.Add($"Item spawn {s.Id} is in unknown zone {s.Zone}");
            }
            foreach (var q in island.Quests)
            {
                if (q.Zone == null || !zones.Contains(q.Zone)) problems.Add($"Quest {q.Id} is in unknown zone {q.Zone}");
                foreach (var need in q.Needs) if (!Known(need)) problems.Add($"Quest {q.Id} needs unknown {need}");
                foreach (var gift in q.Gives)
                {
                    if (gift.Kind != RefKind.Item && gift.Kind != RefKind.Recipe) problems.Add($"Quest {q.Id} cannot give {gift}");
                    else if (gift.Kind == RefKind.Recipe && !recipes.Contains(gift.Id)) problems.Add($"Quest {q.Id} gives unknown {gift}");
                }
            }
            var seenLevels = new Dictionary<string, string>();
            foreach (var r in island.Rooms)
            {
                if (r.Zone == null || !zones.Contains(r.Zone)) problems.Add($"Room {r.Id} is in unknown zone {r.Zone}");
                if (string.IsNullOrEmpty(r.Level)) problems.Add($"Room {r.Id} has no level");
                else if (seenLevels.TryGetValue(r.Level, out var twin)) problems.Add($"Rooms {twin} and {r.Id} lead to the same level {r.Level}");
                else seenLevels[r.Level] = r.Id;
            }
            var seenInputs = new Dictionary<string, string>();
            foreach (var r in island.Recipes)
            {
                if (string.IsNullOrEmpty(r.Output)) problems.Add($"Recipe {r.Id} has no output");
                if (r.Inputs.Count < Crafting.MinInputs || r.Inputs.Count > Crafting.MaxInputs)
                    problems.Add($"Recipe {r.Id} must have {Crafting.MinInputs} to {Crafting.MaxInputs} inputs");
                foreach (var input in r.Inputs) if (!items.Contains(input)) problems.Add($"Recipe {r.Id} uses {input}, which comes from nowhere");
                var sorted = new List<string>(r.Inputs);
                sorted.Sort(StringComparer.Ordinal);
                string key = string.Join("+", sorted);
                if (seenInputs.TryGetValue(key, out var other)) problems.Add($"Recipes {other} and {r.Id} use the same inputs");
                else seenInputs[key] = r.Id;
            }
            if (problems.Count > 0) return problems;

            // Play it: following the help must find, finish, make and open everything.
            var state = new WorldState(island);
            int guard = 10000;
            for (var step = NextStep(island, state); step != null && guard-- > 0; step = NextStep(island, state))
                if (!state.Apply(step.Value)) break;
            foreach (var c in island.Clues)
                if (!state.IsFound(c.Id)) problems.Add($"Clue {c.Id} can never be found");
            foreach (var q in island.Quests)
                if (!state.IsDone(q.Id)) problems.Add($"Quest {q.Id} can never be finished");
            foreach (var r in island.Recipes)
                if (!state.HasCrafted(r.Id)) problems.Add($"Recipe {r.Id} can never be made");
            foreach (var z in island.Zones)
                if (!state.IsOpen(z.Id)) problems.Add($"Zone {z.Id} can never be opened");
            foreach (var r in island.Rooms)
                if (!state.IsSolved(r.Id)) problems.Add($"Room {r.Id} can never be entered");

            // The way into a zone that a trail opens is marked by at least two kinds of clue (docs/v3/01).
            foreach (var z in island.Zones)
            {
                if (z.OpensWith == null || z.OpensWith.Value.Kind != RefKind.Clue) continue;
                var kinds = new HashSet<ClueKind>();
                var seen = new HashSet<string>();
                for (var c = island.Clue(z.OpensWith.Value.Id); c != null && seen.Add(c.Id); c = c.After == null ? null : island.Clue(c.After))
                    kinds.Add(c.Kind);
                if (kinds.Count < 2) problems.Add($"Zone {z.Id}: its trail needs at least two kinds of clue");
            }
            return problems;
        }

        static HashSet<string> Ids<T>(List<T> list, Func<T, string> id, string what, List<string> problems)
        {
            var ids = new HashSet<string>();
            foreach (var item in list)
            {
                string value = id(item);
                if (string.IsNullOrEmpty(value)) problems.Add($"{what} without an id");
                else if (!ids.Add(value)) problems.Add($"{what} {value} is defined twice");
            }
            return ids;
        }
    }
}
