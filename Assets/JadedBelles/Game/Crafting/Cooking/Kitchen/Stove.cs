using System;
using System.Collections.Generic;
using CraftingSystem.Cooking.Liquids;

namespace CraftingSystem.Cooking.Kitchen
{
    public enum StovePhase
    {
        Empty,    // nothing inside
        Liquid,   // liquid only: heat boils it, and boiled water gets cleaner
        Prep,     // first ingredient added: quality LOCKED, waiting for the rest
        Cooking,  // recipe complete, cook timer running
        Done,     // ready: take it off before the burn window ends
        Burnt     // too late
    }

    public enum PourResult { Poured, CanisterEmpty, Busy, Mismatch, Enough }
    public enum AddResult { Added, NoWater, NotAllowed }
    public enum TakeResult { Nothing, NotReady, Served, Burnt }

    /// <summary>
    /// One stove (or any pot-over-heat crafting station): it holds the liquid poured in from a canister, takes the
    /// ingredients, and cooks. Timers only advance while it is on, so turning it off pauses them. Call Tick(dt) from
    /// your game loop (the engine does this for every stove it knows, see GameEngine.GetStove).
    ///
    /// The rule that matters: while only liquid is inside, heat cleans WATER (BoilSchedule). The moment any other
    /// ingredient is added, quality is locked and becomes the dish's quality.
    /// </summary>
    public sealed class Stove
    {
        readonly RecipeBook _book;
        readonly BoilSchedule _schedule;
        readonly Dictionary<string, int> _added = new Dictionary<string, int>();

        GameModel.Liquid _liquid;
        WaterQuality _quality;
        int _liquidUnits;
        double _boilElapsed;
        double _cookElapsed;
        CookedRecipe _recipe;

        public Stove(RecipeBook book, BoilSchedule schedule)
        {
            _book = book ?? throw new ArgumentNullException(nameof(book));
            _schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        }

        public bool IsOn { get; private set; }
        public StovePhase Phase { get; private set; }
        public WaterQuality Quality { get { return _quality; } }
        public int LiquidUnits { get { return _liquidUnits; } }
        public bool QualityLocked { get { return Phase != StovePhase.Empty && Phase != StovePhase.Liquid; } }

        /// <summary>What was poured in, or null when nothing was.</summary>
        public GameModel.Liquid Liquid { get { return _liquidUnits > 0 ? _liquid : null; } }

        public event Action<WaterQuality> QualityChanged;
        public event Action<StovePhase> PhaseChanged;

        /// <summary>What has been added to the pot so far (item id -> count), in the order it went in. For display only.</summary>
        public IReadOnlyDictionary<string, int> Added { get { return _added; } }

        /// <summary>The recipe being cooked (set once the last ingredient is in), or null.</summary>
        public CookedRecipe Recipe { get { return _recipe; } }

        /// <summary>0 to 1 through the cook time. 0 when nothing is cooking.</summary>
        public float CookFraction
        {
            get
            {
                if (_recipe == null || _recipe.CookSeconds <= 0f) return 0f;
                double f = _cookElapsed / _recipe.CookSeconds;
                return (float)(f < 0 ? 0 : (f > 1 ? 1 : f));
            }
        }

        /// <summary>0 to 1 through the burn window once the dish is done. 0 before that.</summary>
        public float BurnFraction
        {
            get
            {
                if (_recipe == null || _recipe.BurnWindowSeconds <= 0f || _cookElapsed <= _recipe.CookSeconds) return 0f;
                double f = (_cookElapsed - _recipe.CookSeconds) / _recipe.BurnWindowSeconds;
                return (float)(f < 0 ? 0 : (f > 1 ? 1 : f));
            }
        }

        public void TurnOn() { IsOn = true; }
        public void TurnOff() { IsOn = false; }

        /// <summary>Pours one unit (half a canister). Mixed liquids or qualities are refused.</summary>
        public PourResult PourFrom(Canister canister)
        {
            if (Phase != StovePhase.Empty && Phase != StovePhase.Liquid) return PourResult.Busy;

            GameModel.Liquid liquid;
            WaterQuality quality;
            if (!canister.TryPeek(out liquid, out quality)) return PourResult.CanisterEmpty;
            if (_liquidUnits > 0 && (!liquid.Equals(_liquid) || quality != _quality)) return PourResult.Mismatch;

            // Recipes match the liquid amount exactly, so a pour no recipe can use would make every ingredient get refused.
            if (_liquidUnits > 0 && !AnyRecipeTakes(liquid, _liquidUnits + 1)) return PourResult.Enough;

            canister.TryDraw(out liquid, out quality);
            _liquid = liquid;
            _quality = quality;
            _liquidUnits++;

            if (Phase == StovePhase.Empty)
            {
                _boilElapsed = 0;
                SetPhase(StovePhase.Liquid);
            }
            return PourResult.Poured;
        }

        bool AnyRecipeTakes(GameModel.Liquid liquid, int units)
        {
            foreach (RecipeBase any in _book.All)
            {
                int need;
                if (any is CookedRecipe r && r.LiquidNeeds.TryGetValue(liquid, out need) && need >= units) return true;
            }
            return false;
        }

        public AddResult TryAddIngredient(string id)
        {
            if (Phase == StovePhase.Empty) return AddResult.NoWater;
            if (Phase != StovePhase.Liquid && Phase != StovePhase.Prep) return AddResult.NotAllowed;

            CookedRecipe complete = null;
            bool feasible = false; 

            foreach(RecipeBase any in _book.All) {
        // ordinary and other crafting recipes share the book; the stove only cooks
        if(any is not CookedRecipe r) continue;
        if (!r.WantsLiquid(_liquid, _liquidUnits) || !Fits(r, id)) continue;
                feasible = true;
                if (complete == null && Completes(r, id)) complete = r;
            }
            if (!feasible) return AddResult.NotAllowed;

            if (Phase == StovePhase.Liquid) SetPhase(StovePhase.Prep);   // quality locks here

            int have;
            _added.TryGetValue(id, out have);
            _added[id] = have + 1;

            if (complete != null)
            {
                _recipe = complete;
                _cookElapsed = 0;
                SetPhase(StovePhase.Cooking);
            }
            return AddResult.Added;
        }

        /// <summary>Advances the timers, but only while the stove is on.</summary>
        public void Tick(float dt)
        {
            if (!IsOn || dt <= 0f) return;
            switch (Phase)
            {
                case StovePhase.Liquid:
                    Boil(dt);
                    break;
                case StovePhase.Cooking:
                case StovePhase.Done:
                    Cook(dt);
                    break;
            }
        }

        public TakeResult Take(out Dish dish)
        {
            dish = null;
            switch (Phase)
            {
                case StovePhase.Done:
                    dish = new Dish(_recipe.Id, _recipe.Name, _quality, _recipe.Heal.Get(_quality));
                    Clear();
                    return TakeResult.Served;
                case StovePhase.Burnt:
                    Clear();
                    return TakeResult.Burnt;
                case StovePhase.Cooking:
                    return TakeResult.NotReady;
                default:
                    return TakeResult.Nothing;
            }
        }

        /// <summary>Dump everything.</summary>
        public void Clear()
        {
            _added.Clear();
            _liquid = null;
            _liquidUnits = 0;
            _quality = WaterQuality.Dirty;
            _boilElapsed = 0;
            _cookElapsed = 0;
            _recipe = null;
            SetPhase(StovePhase.Empty);
        }

        void Boil(float dt)
        {
            if (!_liquid.Equals(GameModel.Liquid.Water)) return;   // only fresh water cleans by boiling (salt water and milk don't)
            _boilElapsed += dt;
            WaterQuality? reached = _schedule.QualityAt(_boilElapsed);
            if (reached.HasValue && reached.Value > _quality)
            {
                _quality = reached.Value;
                QualityChanged?.Invoke(_quality);
            }
        }

        void Cook(float dt)
        {
            _cookElapsed += dt;
            if (Phase == StovePhase.Cooking && _cookElapsed >= _recipe.CookSeconds)
                SetPhase(StovePhase.Done);
            if (Phase == StovePhase.Done && _cookElapsed > _recipe.CookSeconds + _recipe.BurnWindowSeconds)
                SetPhase(StovePhase.Burnt);
        }

        bool Fits(CookedRecipe r, string id)
        {
            int need;
            if (!r.Ingredients.TryGetValue(id, out need)) return false;

            int have;
            _added.TryGetValue(id, out have);
            if (have + 1 > need) return false;

            foreach (KeyValuePair<string, int> kv in _added)
            {
                int n;
                if (!r.Ingredients.TryGetValue(kv.Key, out n) || kv.Value > n) return false;
            }
            return true;
        }

        bool Completes(CookedRecipe r, string id)
        {
            foreach (KeyValuePair<string, int> kv in r.Ingredients)
            {
                int have;
                _added.TryGetValue(kv.Key, out have);
                if (kv.Key == id) have++;
                if (have != kv.Value) return false;
            }
            return true;
        }

        void SetPhase(StovePhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }
}
