using System;
using System.Collections.Generic;
using Lumo.Core.Explore;
using UnityEngine;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Connects the walking world to its rules (docs/v3/04): the scene reports discrete events (a clue was lit, a zone
    /// was entered), <see cref="WorldState"/> decides, and the changes are shown (a track appears, a gate opens).
    /// The island JSON is the single source; scene objects only carry ids.
    /// </summary>
    public sealed class ExploreDirector : MonoBehaviour
    {
        [SerializeField] TextAsset island;
        [SerializeField] ExploreInput input;

        readonly Dictionary<string, ClueView> _clues = new Dictionary<string, ClueView>();
        readonly Dictionary<string, ZoneGate> _gates = new Dictionary<string, ZoneGate>();
        readonly List<WorldChange> _changes = new List<WorldChange>();

        public IslandData Island { get; private set; }
        public WorldState State { get; private set; }
        /// <summary>Raised for every change the rules made, after the scene has shown it.</summary>
        public event Action<WorldChange> Changed;
        /// <summary>An islander was asked about a quest that cannot be handed in yet: show what it needs.</summary>
        public event Action<QuestData> Asked;
        /// <summary>The table was used with too little in the bag to mix anything.</summary>
        public event Action MixRefused;

        public void Setup(TextAsset islandJson, ExploreInput exploreInput)
        {
            island = islandJson;
            input = exploreInput;
        }

        void Awake()
        {
            if (island == null)
            {
                Debug.LogError("[Explore] No island JSON assigned.");
                enabled = false;
                return;
            }
            Island = IslandJson.Parse(island.text);
            foreach (var problem in WorldSolver.Check(Island)) Debug.LogError($"[Explore] {Island.Id}: {problem}");
            State = new WorldState(Island);

            foreach (var view in FindObjectsByType<ClueView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var data = Island.Clue(view.ClueId);
                if (data == null)
                {
                    Debug.LogError($"[Explore] Scene clue '{view.ClueId}' is not in island {Island.Id}.", view);
                    continue;
                }
                _clues[view.ClueId] = view;
                view.Bind(this, data.NeedsLight);
            }
            foreach (var c in Island.Clues)
                if (!_clues.ContainsKey(c.Id)) Debug.LogError($"[Explore] Clue {c.Id} has no object in the scene.");

            foreach (var gate in FindObjectsByType<ZoneGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                _gates[gate.ZoneId] = gate;
            foreach (var trigger in FindObjectsByType<ZoneTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                trigger.Bind(this);

            var spawns = new HashSet<string>();
            foreach (var item in FindObjectsByType<ItemView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (Island.Item(item.SpawnId) == null) Debug.LogError($"[Explore] Scene item '{item.SpawnId}' is not in island {Island.Id}.", item);
                spawns.Add(item.SpawnId);
                item.Bind(this);
            }
            foreach (var s in Island.Items)
                if (!spawns.Contains(s.Id)) Debug.LogError($"[Explore] Item spawn {s.Id} has no object in the scene.");

            var givers = new HashSet<string>();
            foreach (var giver in FindObjectsByType<QuestGiver>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (Island.Quest(giver.QuestId) == null) Debug.LogError($"[Explore] Scene quest '{giver.QuestId}' is not in island {Island.Id}.", giver);
                givers.Add(giver.QuestId);
                giver.Bind(this);
            }
            foreach (var q in Island.Quests)
                if (!givers.Contains(q.Id)) Debug.LogError($"[Explore] Quest {q.Id} has no islander in the scene.");

            foreach (var table in FindObjectsByType<CraftTable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                table.Bind(this);
        }

        // Not in Awake: gates and clues remember their own starting pose in theirs.
        void Start() => Refresh(instant: true);

        void Update()
        {
            if (input != null && input.HelpPressed) Help();
        }

        /// <summary>The scene tells what happened; nothing changes unless the rules agree.</summary>
        public void Report(WorldEvent e)
        {
            _changes.Clear();
            if (!State.Apply(e, _changes)) return;
            Refresh(instant: false);
            foreach (var change in _changes) Changed?.Invoke(change);
        }

        public void Ask(string quest)
        {
            var data = Island.Quest(quest);
            if (data != null) Asked?.Invoke(data);
        }

        /// <summary>What the gray-box table would put together: a recipe the bag can make, else one of each carried thing no quest is waiting for.</summary>
        List<string> CarriedMix()
        {
            foreach (var r in Island.Recipes)
                if (State.CanCraft(r.Id)) return r.Inputs;
            var inputs = new List<string>();
            foreach (var pair in State.Bag())
            {
                bool wanted = false;
                foreach (var q in Island.Quests)
                    if (!State.IsDone(q.Id))
                        foreach (var need in q.Needs) wanted |= need.Kind == RefKind.Item && need.Id == pair.Key;
                if (!wanted && inputs.Count < Crafting.MaxInputs) inputs.Add(pair.Key);
            }
            return inputs;
        }

        public bool CanMixCarried => CarriedMix().Count >= Crafting.MinInputs;

        public void MixCarried()
        {
            _changes.Clear();
            if (!CanMixCarried || !State.Mix(CarriedMix(), _changes))
            {
                MixRefused?.Invoke();
                return;
            }
            Refresh(instant: false);
            foreach (var change in _changes) Changed?.Invoke(change);
        }

        /// <summary>Help, step 1 (docs/v3/01): the next clue of the trail pulses.</summary>
        public void Help()
        {
            var next = WorldSolver.NextStep(Island, State);
            if (next != null && _clues.TryGetValue(next.Value.Id, out var view)) view.Hint();
        }

        void Refresh(bool instant)
        {
            foreach (var pair in _clues) pair.Value.SetStatus(State.Status(pair.Key));
            foreach (var pair in _gates) pair.Value.SetOpen(State.IsOpen(pair.Key), instant);
        }
    }
}
