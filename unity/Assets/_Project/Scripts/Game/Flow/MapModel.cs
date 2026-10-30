using System;
using System.Collections.Generic;
using Lumo.Core;

namespace Lumo.Game.Flow
{
    public enum NodeState
    {
        Locked,
        Open,
        Skipped,
        Solved,
    }

    /// <summary>Why an island is closed, so the map can say what to do next.</summary>
    public enum IslandLock
    {
        None,
        /// <summary>Finish the previous island's last level.</summary>
        PreviousIsland,
        /// <summary>Needs the "Tüm Adalar" purchase (behind the parent gate for children).</summary>
        Purchase,
        /// <summary>Master mode star gate.</summary>
        Stars,
    }

    public readonly struct LevelNode
    {
        public readonly string Id;
        public readonly int Number;
        public readonly NodeState State;
        public readonly int Stars;

        public LevelNode(string id, int number, NodeState state, int stars)
        {
            Id = id;
            Number = number;
            State = state;
            Stars = stars;
        }
    }

    public sealed class IslandInfo
    {
        public int Island { get; internal set; }
        public bool Open => Lock == IslandLock.None;
        public IslandLock Lock { get; internal set; }
        public int StarsNeeded { get; internal set; }
        public int Stars { get; internal set; }
        public bool Finished { get; internal set; }
        public List<LevelNode> Levels { get; } = new List<LevelNode>();
        public List<LevelNode> Master { get; } = new List<LevelNode>();

        /// <summary>Gece Bulmacaları, on Sisli's island only; empty elsewhere.</summary>
        public List<LevelNode> Night { get; } = new List<LevelNode>();
    }

    /// <summary>What the map shows, computed from the profile with the same rules Progression enforces.</summary>
    public static class MapModel
    {
        /// <summary>
        /// Whether islands 3–7 count as bought: the "Tüm Adalar" purchase, or no store at all yet (store_enabled off,
        /// v2), since a lock nobody can open would end the game after island 2.
        /// </summary>
        public static bool AllIslandsOpen(bool purchased, bool storeEnabled) => purchased || !storeEnabled;

        /// <param name="exists">Whether a level file ships with this build (Master levels may not, yet).</param>
        /// <param name="openAll">Developer switch: every island and level open (never in a release build).</param>
        public static List<IslandInfo> Build(ProfileData profile, bool allIslands, Func<string, bool> exists, bool openAll = false)
        {
            var islands = new List<IslandInfo>();
            for (int island = 1; island <= Progression.IslandCount; island++)
            {
                var info = new IslandInfo
                {
                    Island = island,
                    Lock = openAll ? IslandLock.None : LockOf(profile, allIslands, island),
                    StarsNeeded = Progression.GateStars(island),
                    Stars = Progression.IslandStars(profile, island),
                };

                for (int n = 1; n <= Progression.LevelsPerIsland; n++)
                {
                    var id = Progression.LevelId(island, n);
                    if (exists(id)) info.Levels.Add(Node(profile, allIslands, id, n, openAll));
                }
                info.Finished = profile.Levels.TryGetValue(Progression.LevelId(island, Progression.LevelsPerIsland), out var last) && last.Solved;

                for (int n = 1; n <= Progression.MasterLevelsPerIsland; n++)
                {
                    var id = Progression.MasterLevelId(island, n);
                    if (exists(id)) info.Master.Add(Node(profile, allIslands, id, n, openAll));
                }

                if (island == Progression.NightIsland)
                    for (int n = 1; n <= Progression.NightLevels; n++)
                    {
                        var id = Progression.NightLevelId(n);
                        if (exists(id)) info.Night.Add(Node(profile, allIslands, id, n, openAll));
                    }

                islands.Add(info);
            }
            return islands;
        }

        static LevelNode Node(ProfileData profile, bool allIslands, string id, int number, bool openAll)
        {
            profile.Levels.TryGetValue(id, out var r);
            NodeState state;
            if (r != null && r.Solved) state = NodeState.Solved;
            else if (r != null && r.Skipped) state = NodeState.Skipped;
            else if (openAll || Progression.IsLevelOpen(profile, allIslands, id)) state = NodeState.Open;
            else state = NodeState.Locked;
            return new LevelNode(id, number, state, r?.Stars ?? 0);
        }

        public static IslandLock LockOf(ProfileData profile, bool allIslands, int island)
        {
            if (Progression.IsIslandOpen(profile, allIslands, island)) return IslandLock.None;
            if (island > Progression.FreeIslands && !allIslands) return IslandLock.Purchase;
            var last = Progression.LevelId(island - 1, Progression.LevelsPerIsland);
            if (!(profile.Levels.TryGetValue(last, out var r) && r.Solved)) return IslandLock.PreviousIsland;
            return IslandLock.Stars;
        }

        /// <summary>The level to suggest on "Oyna": the first open, unsolved level, else the last island's first.</summary>
        public static string NextLevel(List<IslandInfo> islands)
        {
            foreach (var island in islands)
            {
                if (!island.Open) continue;
                foreach (var node in island.Levels)
                    if (node.State == NodeState.Open) return node.Id;
            }
            return null;
        }
    }
}
