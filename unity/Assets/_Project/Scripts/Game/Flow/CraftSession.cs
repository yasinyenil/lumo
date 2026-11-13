using System.Collections.Generic;
using Lumo.Core.Explore;

namespace Lumo.Game.Flow
{
    public enum CraftPhase { Choose, Steps, Done }

    /// <summary>
    /// One visit to the workshop table (docs/v3/01 "Atölye"): choose 2–4 things from the bag, do the steps, see what
    /// came out. Nothing is spent until the last step is done, so leaving the table midway costs nothing, and there
    /// is no wrong answer: what matches no recipe becomes an Odd Mix. The rules stay in <see cref="WorldState.Mix"/>;
    /// this only holds what is on the table and how far the steps are.
    /// </summary>
    public sealed class CraftSession
    {
        /// <summary>Taps of the big button each step takes. No timing, no failing.</summary>
        public const int TapsPerStep = 3;
        /// <summary>What an Odd Mix is made with: it has no recipe to say how.</summary>
        public const string OddStep = "stir";

        readonly IslandData _island;
        readonly WorldState _state;
        readonly List<string> _slots = new List<string>();
        readonly List<string> _steps = new List<string>();

        public CraftSession(IslandData island, WorldState state)
        {
            _island = island;
            _state = state;
        }

        public CraftPhase Phase { get; private set; }
        public IReadOnlyList<string> Slots => _slots;
        public IReadOnlyList<string> Steps => _steps;
        public int Step { get; private set; }
        public int Taps { get; private set; }
        public string CurrentStep => Phase == CraftPhase.Steps ? _steps[Step] : null;
        /// <summary>What the table made, once <see cref="Phase"/> is Done: an item id or "odd-N".</summary>
        public string Made { get; private set; }

        /// <summary>How many of an item are still in the bag and not on the table.</summary>
        public int Left(string item)
        {
            int n = _state.Count(item);
            foreach (var s in _slots) if (s == item) n--;
            return n;
        }

        public bool Add(string item)
        {
            if (Phase != CraftPhase.Choose || _slots.Count >= Crafting.MaxInputs || Left(item) <= 0) return false;
            _slots.Add(item);
            return true;
        }

        public bool RemoveAt(int slot)
        {
            if (Phase != CraftPhase.Choose || slot < 0 || slot >= _slots.Count) return false;
            _slots.RemoveAt(slot);
            return true;
        }

        /// <summary>The recipe cards shown at the table: learned or made before, or wanted by an islander Lumo can reach.</summary>
        public List<RecipeData> Cards()
        {
            var cards = new List<RecipeData>();
            foreach (var r in _island.Recipes)
            {
                bool show = _state.HasCrafted(r.Id) || Contains(_state.KnownRecipes, r.Id);
                foreach (var q in _island.Quests)
                {
                    if (show) break;
                    if (_state.IsDone(q.Id) || !_state.IsOpen(q.Zone)) continue;
                    foreach (var need in q.Needs) show |= need.Kind == RefKind.Item && need.Id == r.Output;
                }
                if (show) cards.Add(r);
            }
            return cards;
        }

        public bool CanFill(RecipeData recipe) => Phase == CraftPhase.Choose && recipe != null && _state.Has(recipe.Inputs);

        /// <summary>Tapping a recipe card puts its ingredients on the table, when the bag has them.</summary>
        public bool Fill(RecipeData recipe)
        {
            if (!CanFill(recipe)) return false;
            _slots.Clear();
            _slots.AddRange(recipe.Inputs);
            return true;
        }

        public bool CanStart => Phase == CraftPhase.Choose && _slots.Count >= Crafting.MinInputs;

        public bool Start()
        {
            if (!CanStart) return false;
            var result = Crafting.Combine(_island.Recipes, _slots);
            _steps.Clear();
            if (result.Recipe != null) _steps.AddRange(result.Recipe.Steps);
            if (_steps.Count == 0) _steps.Add(OddStep);
            Step = Taps = 0;
            Phase = CraftPhase.Steps;
            return true;
        }

        /// <summary>
        /// One tap of the step button. True when that was the last tap of the last step: the mix was made and
        /// <paramref name="changes"/> holds what the rules changed.
        /// </summary>
        public bool Tap(List<WorldChange> changes = null)
        {
            if (Phase != CraftPhase.Steps) return false;
            if (++Taps < TapsPerStep) return false;
            Taps = 0;
            if (++Step < _steps.Count) return false;

            var result = Crafting.Combine(_island.Recipes, _slots);
            Made = result.Recipe != null ? result.Recipe.Output : result.OddMix;
            // Cannot fail here: the slots only ever held what the bag has.
            _state.Mix(_slots, changes);
            Phase = CraftPhase.Done;
            return true;
        }

        /// <summary>Back to choosing, for another go.</summary>
        public void Again()
        {
            _slots.Clear();
            _steps.Clear();
            Step = Taps = 0;
            Made = null;
            Phase = CraftPhase.Choose;
        }

        static bool Contains(IReadOnlyList<string> list, string id)
        {
            foreach (var s in list) if (s == id) return true;
            return false;
        }
    }
}
