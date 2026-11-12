using System;
using System.Collections.Generic;

namespace Lumo.Core.Explore
{
    public enum WorldEventKind { Enter, Light, Interact, Pick, Quest, Craft, Room }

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
        /// <summary>Pick up the ingredient at a spawn.</summary>
        public static WorldEvent Pick(string spawn) => new WorldEvent(WorldEventKind.Pick, spawn);
        /// <summary>Hand a quest in to the islander who asked.</summary>
        public static WorldEvent Quest(string quest) => new WorldEvent(WorldEventKind.Quest, quest);
        /// <summary>Make a known recipe at the workshop. Free combinations go through <see cref="WorldState.Mix"/>.</summary>
        public static WorldEvent Craft(string recipe) => new WorldEvent(WorldEventKind.Craft, recipe);

        /// <summary>A Lantern Room's puzzle was solved.</summary>
        public static WorldEvent Room(string room) => new WorldEvent(WorldEventKind.Room, room);

        public override string ToString() => Kind + " " + Id;
    }

    public enum WorldChangeKind { ClueFound, ClueReady, ZoneOpened, ZoneEntered, ItemGained, ItemSpent, QuestDone, Crafted, OddMix, RecipeLearned, RoomSolved }

    /// <summary>What an event changed; the presentation layer shows it (reveal a track, open a gate, a cake appears).</summary>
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

    /// <summary>Everything that is saved for one island (docs/v3/04 "Kayıt"). Lists are in a stable order.</summary>
    public sealed class WorldSave
    {
        public string Zone;
        public List<string> Clues = new List<string>();
        public List<string> Quests = new List<string>();
        public List<string> Crafted = new List<string>();
        public List<string> OddMixes = new List<string>();
        public List<string> Recipes = new List<string>();
        public List<string> Rooms = new List<string>();
        /// <summary>Item names, each repeated as many times as it is carried, sorted.</summary>
        public List<string> Items = new List<string>();
    }

    /// <summary>
    /// The state of one island: found clues, done quests, the bag, what has been made, and where the player is. The
    /// same events in the same order always give the same state; frame rate and movement never touch it (docs/v3/04).
    /// </summary>
    public sealed class WorldState
    {
        /// <summary>The most of one ingredient the bag holds; picking more does nothing.</summary>
        public const int ItemCap = 9;

        readonly IslandData _island;
        readonly List<string> _found = new List<string>();
        readonly List<string> _quests = new List<string>();
        readonly List<string> _crafted = new List<string>();
        readonly List<string> _odd = new List<string>();
        readonly List<string> _recipes = new List<string>();
        readonly List<string> _rooms = new List<string>();
        readonly Dictionary<string, int> _items = new Dictionary<string, int>();

        public WorldState(IslandData island)
        {
            _island = island;
            Zone = StartZone();
        }

        /// <summary>The zone the player is in.</summary>
        public string Zone { get; private set; }

        /// <summary>Found clues in the order they were found.</summary>
        public IReadOnlyList<string> Found => _found;
        public IReadOnlyList<string> DoneQuests => _quests;
        public IReadOnlyList<string> Crafted => _crafted;
        public IReadOnlyList<string> OddMixes => _odd;
        /// <summary>Recipe cards the player has been given.</summary>
        public IReadOnlyList<string> KnownRecipes => _recipes;

        public bool IsFound(string clue) => _found.Contains(clue);
        public bool IsDone(string quest) => _quests.Contains(quest);
        public bool HasCrafted(string recipe) => _crafted.Contains(recipe);
        /// <summary>Lantern Rooms whose puzzle has been solved, in the order they were.</summary>
        public IReadOnlyList<string> SolvedRooms => _rooms;
        public bool IsSolved(string room) => _rooms.Contains(room);
        /// <summary>The room's door can be used: its zone is open. A solved room can be played again.</summary>
        public bool CanEnter(string room)
        {
            var r = _island.Room(room);
            return r != null && IsOpen(r.Zone);
        }
        public int Count(string item) => _items.TryGetValue(item, out int n) ? n : 0;

        /// <summary>The bag as (item, count), sorted by name: a dictionary's own order is not to be relied on.</summary>
        public List<KeyValuePair<string, int>> Bag()
        {
            var bag = new List<KeyValuePair<string, int>>();
            foreach (var pair in _items) if (pair.Value > 0) bag.Add(pair);
            bag.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            return bag;
        }

        public bool Met(Ref r)
        {
            switch (r.Kind)
            {
                case RefKind.Clue: return IsFound(r.Id);
                case RefKind.Quest: return IsDone(r.Id);
                case RefKind.Craft: return HasCrafted(r.Id);
                case RefKind.Item: return Count(r.Id) > 0;
                case RefKind.Recipe: return _recipes.Contains(r.Id);
                case RefKind.Room: return IsSolved(r.Id);
            }
            return false;
        }

        public bool IsOpen(string zone)
        {
            var z = _island.Zone(zone);
            return z != null && (z.OpensWith == null || Met(z.OpensWith.Value));
        }

        public ClueStatus Status(string clue)
        {
            var c = _island.Clue(clue);
            if (c == null) return ClueStatus.Hidden;
            if (IsFound(clue)) return ClueStatus.Found;
            return IsOpen(c.Zone) && (c.After == null || IsFound(c.After)) ? ClueStatus.Ready : ClueStatus.Hidden;
        }

        /// <summary>The spawn's zone is open and the bag has room for its ingredient.</summary>
        public bool CanPick(string spawn)
        {
            var s = _island.Item(spawn);
            return s != null && IsOpen(s.Zone) && Count(s.Item) < ItemCap;
        }

        /// <summary>The quest is not done, its zone is open, and everything it needs is there (items in the amount asked).</summary>
        public bool CanFinish(string quest)
        {
            var q = _island.Quest(quest);
            if (q == null || IsDone(quest) || !IsOpen(q.Zone)) return false;
            foreach (var need in q.Needs)
            {
                if (need.Kind == RefKind.Item)
                {
                    if (Count(need.Id) < Times(q.Needs, need)) return false;
                }
                else if (!Met(need)) return false;
            }
            return true;
        }

        /// <summary>The bag holds every input of the recipe.</summary>
        public bool CanCraft(string recipe)
        {
            var r = _island.Recipe(recipe);
            return r != null && Has(r.Inputs);
        }

        public bool Has(IReadOnlyList<string> items)
        {
            foreach (var item in items)
            {
                int need = 0;
                foreach (var other in items) if (other == item) need++;
                if (Count(item) < need) return false;
            }
            return true;
        }

        /// <summary>Every zone is open, every quest is done and every required room is solved: this island's story is finished.</summary>
        public bool IsComplete
        {
            get
            {
                foreach (var z in _island.Zones) if (!IsOpen(z.Id)) return false;
                foreach (var q in _island.Quests) if (!IsDone(q.Id)) return false;
                foreach (var r in _island.Rooms) if (r.Required && !IsSolved(r.Id)) return false;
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
                    return Change(changes, list =>
                    {
                        _found.Add(clue.Id);
                        list?.Add(new WorldChange(WorldChangeKind.ClueFound, clue.Id));
                    });

                case WorldEventKind.Pick:
                    if (!CanPick(e.Id)) return false;
                    return Change(changes, list => Gain(_island.Item(e.Id).Item, list));

                case WorldEventKind.Quest:
                    if (!CanFinish(e.Id)) return false;
                    var quest = _island.Quest(e.Id);
                    return Change(changes, list =>
                    {
                        foreach (var need in quest.Needs) if (need.Kind == RefKind.Item) Spend(need.Id, list);
                        _quests.Add(quest.Id);
                        list?.Add(new WorldChange(WorldChangeKind.QuestDone, quest.Id));
                        foreach (var gift in quest.Gives)
                        {
                            if (gift.Kind == RefKind.Item) Gain(gift.Id, list);
                            else if (gift.Kind == RefKind.Recipe && !_recipes.Contains(gift.Id))
                            {
                                _recipes.Add(gift.Id);
                                list?.Add(new WorldChange(WorldChangeKind.RecipeLearned, gift.Id));
                            }
                        }
                    });

                case WorldEventKind.Craft:
                    var recipe = _island.Recipe(e.Id);
                    return recipe != null && Mix(recipe.Inputs, changes);

                case WorldEventKind.Room:
                    if (!CanEnter(e.Id) || IsSolved(e.Id)) return false;
                    return Change(changes, list =>
                    {
                        _rooms.Add(e.Id);
                        list?.Add(new WorldChange(WorldChangeKind.RoomSolved, e.Id));
                    });
            }
            return false;
        }

        /// <summary>
        /// Puts ingredients from the bag together at the workshop (docs/v3/01 "Atölye"). A recipe gives its output; any
        /// other combination gives an Odd Mix for the album. Either way the ingredients are used up, and it is never
        /// an error. False only when the bag does not hold the inputs or their number is out of range.
        /// </summary>
        public bool Mix(IReadOnlyList<string> inputs, List<WorldChange> changes = null)
        {
            if (inputs == null || inputs.Count < Crafting.MinInputs || inputs.Count > Crafting.MaxInputs || !Has(inputs)) return false;
            var result = Crafting.Combine(_island.Recipes, inputs);
            return Change(changes, list =>
            {
                foreach (var item in inputs) Spend(item, list);
                if (result.Recipe != null)
                {
                    if (!_crafted.Contains(result.Recipe.Id)) _crafted.Add(result.Recipe.Id);
                    list?.Add(new WorldChange(WorldChangeKind.Crafted, result.Recipe.Id));
                    Gain(result.Recipe.Output, list);
                }
                else
                {
                    if (!_odd.Contains(result.OddMix)) _odd.Add(result.OddMix);
                    list?.Add(new WorldChange(WorldChangeKind.OddMix, result.OddMix));
                }
            });
        }

        // Runs a mutation and then reports the zones that opened and the clues that became ready because of it.
        bool Change(List<WorldChange> changes, Action<List<WorldChange>> mutate)
        {
            if (changes == null)
            {
                mutate(null);
                return true;
            }
            var open = new List<string>();
            var ready = new List<string>();
            foreach (var z in _island.Zones) if (IsOpen(z.Id)) open.Add(z.Id);
            foreach (var c in _island.Clues) if (Status(c.Id) == ClueStatus.Ready) ready.Add(c.Id);

            mutate(changes);

            foreach (var z in _island.Zones)
                if (IsOpen(z.Id) && !open.Contains(z.Id)) changes.Add(new WorldChange(WorldChangeKind.ZoneOpened, z.Id));
            foreach (var c in _island.Clues)
                if (Status(c.Id) == ClueStatus.Ready && !ready.Contains(c.Id)) changes.Add(new WorldChange(WorldChangeKind.ClueReady, c.Id));
            return true;
        }

        void Gain(string item, List<WorldChange> changes)
        {
            if (string.IsNullOrEmpty(item) || Count(item) >= ItemCap) return;
            _items[item] = Count(item) + 1;
            changes?.Add(new WorldChange(WorldChangeKind.ItemGained, item));
        }

        void Spend(string item, List<WorldChange> changes)
        {
            _items[item] = Count(item) - 1;
            changes?.Add(new WorldChange(WorldChangeKind.ItemSpent, item));
        }

        static int Times(List<Ref> list, Ref r)
        {
            int n = 0;
            foreach (var other in list) if (other.Equals(r)) n++;
            return n;
        }

        string StartZone()
        {
            foreach (var z in _island.Zones) if (z.OpensWith == null) return z.Id;
            return null;
        }

        public WorldSave Save()
        {
            var save = new WorldSave { Zone = Zone };
            save.Clues.AddRange(_found);
            save.Quests.AddRange(_quests);
            save.Crafted.AddRange(_crafted);
            save.OddMixes.AddRange(_odd);
            save.Recipes.AddRange(_recipes);
            save.Rooms.AddRange(_rooms);
            foreach (var pair in Bag())
                for (int i = 0; i < pair.Value; i++) save.Items.Add(pair.Key);
            return save;
        }

        /// <summary>
        /// Loads a save. Ids the island no longer has are dropped, and a zone that is closed or unknown falls back to
        /// the start, so an old save still opens after the island's content changed.
        /// </summary>
        public void Restore(WorldSave save)
        {
            _found.Clear();
            _quests.Clear();
            _crafted.Clear();
            _odd.Clear();
            _recipes.Clear();
            _rooms.Clear();
            _items.Clear();
            Zone = StartZone();
            if (save == null) return;

            Keep(save.Clues, _found, id => _island.Clue(id) != null);
            Keep(save.Quests, _quests, id => _island.Quest(id) != null);
            Keep(save.Crafted, _crafted, id => _island.Recipe(id) != null);
            Keep(save.OddMixes, _odd, id => id != null && id.StartsWith("odd-", StringComparison.Ordinal));
            Keep(save.Recipes, _recipes, id => _island.Recipe(id) != null);
            Keep(save.Rooms, _rooms, id => _island.Room(id) != null);
            if (save.Items != null)
                foreach (var item in save.Items)
                    if (!string.IsNullOrEmpty(item) && Count(item) < ItemCap) _items[item] = Count(item) + 1;
            if (save.Zone != null && IsOpen(save.Zone)) Zone = save.Zone;
        }

        static void Keep(List<string> from, List<string> to, Func<string, bool> valid)
        {
            if (from == null) return;
            foreach (var id in from)
                if (valid(id) && !to.Contains(id)) to.Add(id);
        }
    }
}
