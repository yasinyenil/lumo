using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>
    /// Content checks for an island and the "next trail step" help (docs/v3/01 "Yardım merdiveni"): the same idea as
    /// <see cref="Solver"/> for puzzle rooms.
    /// </summary>
    public static class WorldSolver
    {
        /// <summary>The next thing to do: the first clue in data order that can be found now, or null when none is left.</summary>
        public static WorldEvent? NextStep(IslandData island, WorldState state)
        {
            foreach (var c in island.Clues)
            {
                if (state.Status(c.Id) != ClueStatus.Ready) continue;
                return c.NeedsLight ? WorldEvent.Light(c.Id) : WorldEvent.Interact(c.Id);
            }
            return null;
        }

        /// <summary>Problems that would make the island unfinishable or unfair; empty when it is fine.</summary>
        public static List<string> Check(IslandData island)
        {
            var problems = new List<string>();
            var zoneIds = new HashSet<string>();
            var clueIds = new HashSet<string>();
            bool start = false;

            foreach (var z in island.Zones)
            {
                if (string.IsNullOrEmpty(z.Id)) problems.Add("A zone has no id");
                else if (!zoneIds.Add(z.Id)) problems.Add($"Zone {z.Id} is defined twice");
                if (z.OpensWith == null) start = true;
            }
            if (!start) problems.Add("No zone is open from the start");

            foreach (var c in island.Clues)
            {
                if (string.IsNullOrEmpty(c.Id)) problems.Add("A clue has no id");
                else if (!clueIds.Add(c.Id)) problems.Add($"Clue {c.Id} is defined twice");
                if (c.Zone == null || !zoneIds.Contains(c.Zone)) problems.Add($"Clue {c.Id} is in unknown zone {c.Zone}");
            }
            foreach (var c in island.Clues)
                if (c.After != null && !clueIds.Contains(c.After)) problems.Add($"Clue {c.Id} comes after unknown clue {c.After}");
            foreach (var z in island.Zones)
                if (z.OpensWith != null && !clueIds.Contains(z.OpensWith)) problems.Add($"Zone {z.Id} opens with unknown clue {z.OpensWith}");
            if (problems.Count > 0) return problems;

            // Play it: following the help must find every clue and open every zone.
            var state = new WorldState(island);
            for (var step = NextStep(island, state); step != null; step = NextStep(island, state)) state.Apply(step.Value);
            foreach (var c in island.Clues)
                if (!state.IsFound(c.Id)) problems.Add($"Clue {c.Id} can never be found");
            foreach (var z in island.Zones)
                if (!state.IsOpen(z.Id)) problems.Add($"Zone {z.Id} can never be opened");

            // The way into a closed zone is marked by at least two kinds of clue (docs/v3/01).
            foreach (var z in island.Zones)
            {
                if (z.OpensWith == null) continue;
                var kinds = new HashSet<ClueKind>();
                var seen = new HashSet<string>();
                for (var c = island.Clue(z.OpensWith); c != null && seen.Add(c.Id); c = c.After == null ? null : island.Clue(c.After))
                    kinds.Add(c.Kind);
                if (kinds.Count < 2) problems.Add($"Zone {z.Id}: its trail needs at least two kinds of clue");
            }
            return problems;
        }
    }
}
