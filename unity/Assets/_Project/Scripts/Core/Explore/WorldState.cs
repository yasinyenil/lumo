using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    public enum WorldEventKind { Enter, Light, Interact }

    /// <summary>Something the player did in the world, reported by the presentation layer as a discrete event.</summary>
    public readonly struct WorldEvent
    {
        public readonly WorldEventKind Kind;
        public readonly string Id;

        public WorldEvent(WorldEventKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public static WorldEvent Enter(string zone) => new WorldEvent(WorldEventKind.Enter, zone);
        public static WorldEvent Light(string clue) => new WorldEvent(WorldEventKind.Light, clue);
        public static WorldEvent Interact(string clue) => new WorldEvent(WorldEventKind.Interact, clue);

        public override string ToString() => Kind + " " + Id;
    }

    public enum WorldChangeKind { ClueFound, ClueReady, ZoneOpened, ZoneEntered }

    /// <summary>What an event changed; the presentation layer shows it (reveal a track, open a gate).</summary>
    public readonly struct WorldChange
    {
        public readonly WorldChangeKind Kind;
        public readonly string Id;

        public WorldChange(WorldChangeKind kind, string id)
        {
            Kind = kind;
            Id = id;
        }

        public override string ToString() => Kind + " " + Id;
    }

    /// <summary>Hidden: its trail has not led here yet. Ready: can be found now. Found: in the journal.</summary>
    public enum ClueStatus { Hidden, Ready, Found }

    /// <summary>
    /// The saved state of one island: which clues are found and where the player is. The same events in the same
    /// order always give the same state; frame rate and movement never touch it (docs/v3/04).
    /// </summary>
    public sealed class WorldState
    {
        readonly IslandData _island;
        readonly List<string> _found = new List<string>();

        public WorldState(IslandData island)
        {
            _island = island;
            foreach (var z in island.Zones)
            {
                if (z.OpensWith != null) continue;
                Zone = z.Id;
                break;
            }
        }

        /// <summary>The zone the player is in.</summary>
        public string Zone { get; private set; }

        /// <summary>Found clues in the order they were found (the save data).</summary>
        public IReadOnlyList<string> Found => _found;

        public bool IsFound(string clue) => _found.Contains(clue);

        public bool IsOpen(string zone)
        {
            var z = _island.Zone(zone);
            return z != null && (z.OpensWith == null || IsFound(z.OpensWith));
        }

        public ClueStatus Status(string clue)
        {
            var c = _island.Clue(clue);
            if (c == null) return ClueStatus.Hidden;
            if (IsFound(clue)) return ClueStatus.Found;
            return IsOpen(c.Zone) && (c.After == null || IsFound(c.After)) ? ClueStatus.Ready : ClueStatus.Hidden;
        }

        /// <summary>Every zone is open: the trails of this island are done.</summary>
        public bool IsComplete
        {
            get
            {
                foreach (var z in _island.Zones) if (!IsOpen(z.Id)) return false;
                return true;
            }
        }

        /// <summary>Applies an event if the rules allow it and lists what changed. An event that does nothing is not an error.</summary>
        public bool Apply(WorldEvent e, List<WorldChange> changes = null)
        {
            switch (e.Kind)
            {
                case WorldEventKind.Enter:
                    if (e.Id == Zone || !IsOpen(e.Id)) return false;
                    Zone = e.Id;
                    changes?.Add(new WorldChange(WorldChangeKind.ZoneEntered, e.Id));
                    return true;

                case WorldEventKind.Light:
                case WorldEventKind.Interact:
                    var clue = _island.Clue(e.Id);
                    if (clue == null || Status(e.Id) != ClueStatus.Ready) return false;
                    if (clue.NeedsLight != (e.Kind == WorldEventKind.Light)) return false;
                    Find(clue, changes);
                    return true;
            }
            return false;
        }

        void Find(ClueData clue, List<WorldChange> changes)
        {
            var before = changes == null ? null : ReadyClues();
            _found.Add(clue.Id);
            if (changes == null) return;

            changes.Add(new WorldChange(WorldChangeKind.ClueFound, clue.Id));
            foreach (var z in _island.Zones)
                if (z.OpensWith == clue.Id) changes.Add(new WorldChange(WorldChangeKind.ZoneOpened, z.Id));
            foreach (var c in _island.Clues)
                if (Status(c.Id) == ClueStatus.Ready && !before.Contains(c.Id))
                    changes.Add(new WorldChange(WorldChangeKind.ClueReady, c.Id));
        }

        List<string> ReadyClues()
        {
            var ready = new List<string>();
            foreach (var c in _island.Clues) if (Status(c.Id) == ClueStatus.Ready) ready.Add(c.Id);
            return ready;
        }

        /// <summary>Loads a save: unknown clue ids are dropped, and a closed or unknown zone falls back to the start.</summary>
        public void Restore(IEnumerable<string> found, string zone)
        {
            _found.Clear();
            if (found != null)
                foreach (var id in found)
                    if (_island.Clue(id) != null && !_found.Contains(id)) _found.Add(id);
            if (zone != null && IsOpen(zone)) Zone = zone;
        }
    }
}
