using Lumo.Core.Explore;

namespace Lumo.Game.Flow
{
    public enum ExploreGoalKind { Trail, Room, Pick, Craft, Give, Done }

    /// <summary>What the goal card of the walking HUD shows now (docs/v3/03 "HUD").</summary>
    public readonly struct ExploreGoal
    {
        public readonly ExploreGoalKind Kind;
        /// <summary>The open quest the step works towards, or null.</summary>
        public readonly string Quest;
        /// <summary>The thing to pick, make or bring, or null.</summary>
        public readonly string Item;

        public ExploreGoal(ExploreGoalKind kind, string quest, string item)
        {
            Kind = kind;
            Quest = quest;
            Item = item;
        }
    }

    /// <summary>
    /// Turns the rules' "next step" into what the player is told, and island ids into loc keys. The HUD never says
    /// where to go; it names the next thing to do and the world shows the way.
    /// </summary>
    public static class ExploreGuide
    {
        public static ExploreGoal Goal(IslandData island, WorldState state)
        {
            var step = WorldSolver.NextStep(island, state);
            if (step == null) return new ExploreGoal(ExploreGoalKind.Done, null, null);

            string quest = null;
            foreach (var q in island.Quests)
            {
                if (state.IsDone(q.Id) || !state.IsOpen(q.Zone)) continue;
                quest = q.Id;
                break;
            }

            switch (step.Value.Kind)
            {
                case WorldEventKind.Room:
                    // An optional room is never a task: with only those left, the island is done.
                    return island.Room(step.Value.Id).Required
                        ? new ExploreGoal(ExploreGoalKind.Room, quest, null)
                        : new ExploreGoal(ExploreGoalKind.Done, null, null);
                case WorldEventKind.Quest:
                    return new ExploreGoal(ExploreGoalKind.Give, step.Value.Id, FirstItem(island.Quest(step.Value.Id)));
                case WorldEventKind.Craft:
                    return new ExploreGoal(ExploreGoalKind.Craft, quest, island.Recipe(step.Value.Id).Output);
                case WorldEventKind.Pick:
                    return new ExploreGoal(ExploreGoalKind.Pick, quest, island.Item(step.Value.Id).Item);
                default:
                    // A clue an islander is waiting for is their task, not a trail to somewhere.
                    foreach (var q in island.Quests)
                    {
                        if (state.IsDone(q.Id) || !state.IsOpen(q.Zone)) continue;
                        foreach (var need in q.Needs)
                            if (need.Kind == RefKind.Clue && need.Id == step.Value.Id) return new ExploreGoal(ExploreGoalKind.Trail, q.Id, null);
                    }
                    return new ExploreGoal(ExploreGoalKind.Trail, null, null);
            }
        }

        /// <summary>The first thing a quest wants handed in, or null when it wants none.</summary>
        public static string FirstItem(QuestData quest)
        {
            if (quest != null)
                foreach (var need in quest.Needs)
                    if (need.Kind == RefKind.Item) return need.Id;
            return null;
        }

        public static bool IsOddMix(string item) => item != null && item.StartsWith("odd-", System.StringComparison.Ordinal);

        /// <summary>Name of an ingredient or a made thing: <c>sicak-su</c> → <c>UI_ITEM_SICAK_SU</c>. Every Odd Mix shares one name.</summary>
        public static string ItemKey(string item) => IsOddMix(item) ? "UI_ITEM_ODD" : Ui + "_ITEM_" + Upper(item);

        public static string ZoneKey(string zone) => Ui + "_ZONE_" + Upper(zone);

        /// <summary>
        /// Keys of a quest, from its id without the <c>QST_</c> prefix: <c>UI_QUEST_01_02</c> (title), and with
        /// <c>_WHO</c> (the islander), <c>_ASK</c> (what they say while waiting) and <c>_DONE</c> (their thanks).
        /// </summary>
        public static string QuestKey(string quest, string part = null)
        {
            string id = quest != null && quest.StartsWith("QST_", System.StringComparison.Ordinal) ? quest.Substring(4) : quest;
            return Ui + "_QUEST_" + Upper(id) + (part == null ? "" : "_" + part);
        }

        /// <summary>What a workshop step asks for: <c>heat</c> → <c>UI_CRAFT_STEP_HEAT</c>.</summary>
        public static string StepKey(string step) => Ui + "_CRAFT_STEP_" + Upper(step);

        // Key prefixes are put together here, so the "every key the code uses exists" test sees only whole keys;
        // ExploreGuideTests checks the built ones against every island.
        const string Ui = "UI";

        static string Upper(string id) => (id ?? "").ToUpperInvariant().Replace('-', '_');
    }
}
