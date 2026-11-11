using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    /// <summary>How a clue is read (docs/v3/01 "İpucu sistemi").</summary>
    public enum ClueKind { Track, Sign, Note, Creature }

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

    /// <summary>A bounded part of an island. Open from the start, or opened by finding a clue.</summary>
    public sealed class ZoneData
    {
        public string Id;
        /// <summary>Id of the clue that opens this zone, or null when it is open from the start.</summary>
        public string OpensWith;
    }

    /// <summary>The rules side of an island (docs/v3/04): zones and clue trails. Positions live in the scene.</summary>
    public sealed class IslandData
    {
        public string Id;
        public readonly List<ZoneData> Zones = new List<ZoneData>();
        public readonly List<ClueData> Clues = new List<ClueData>();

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
    }

    public sealed class IslandFormatException : Exception
    {
        public IslandFormatException(string message) : base(message) { }
    }
}
