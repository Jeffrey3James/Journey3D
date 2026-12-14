using System.Collections.Generic;
using CraftingSystem;
using GameModel;
using CK = CraftingSystem.Cooking.Kitchen;
using CL = CraftingSystem.Cooking.Liquids;

namespace GameCore.Ui
{
    /// <summary>
    /// A stove (or any pot over heat) as a crafting table. The cooking itself lives in the engine's per-stove state
    /// (GameEngine.GetStove): this class only shows it and forwards the player's clicks.
    ///   - Pour:        moves a unit of liquid from the selected canister into the pot.
    ///   - Ingredients: clicking one in the inventory adds it to the pot (and takes it from the bag).
    ///   - Light/Snuff: the stove only cooks while it is on.
    ///   - Output:      the finished dish, taken before it burns.
    /// Plain recipes with no station (the early tutorial's stew) are still in the book: clicking one makes it at once.
    /// </summary>
    public sealed class StoveCraftSession : CraftSession
    {
        readonly CK.Stove stove;

        public StoveCraftSession(GameEngine engine, CraftStationDef def, string stationId) : base(engine, def, stationId)
        {
            stove = engine.GetStove(StationId);
        }

        public override void Opened()
        {
            stove.PhaseChanged += OnPhase;
            stove.QualityChanged += OnQuality;
        }

        public override void Closed()
        {
            // The pot keeps its contents and keeps cooking while the player is away.
            stove.PhaseChanged -= OnPhase;
            stove.QualityChanged -= OnQuality;
        }

        void OnPhase(CK.StovePhase phase) { Raise(); }
        void OnQuality(CL.WaterQuality quality) { Raise(); }

        public override bool IsLive
        {
            get { return stove.IsOn || stove.Phase == CK.StovePhase.Cooking || stove.Phase == CK.StovePhase.Done; }
        }

        public override void Update() { if (IsLive) RaiseTicked(); }

        // ------------------------------------------------------------------ slots show what is in the pot

        public override string ItemAt(int slot)
        {
            var added = new List<string>(stove.Added.Keys);
            return slot >= 0 && slot < added.Count ? added[slot] : null;
        }

        public override int QuantityAt(int slot)
        {
            string id = ItemAt(slot);
            return id == null ? 0 : stove.Added[id];
        }

        public override int AvailableOf(string itemId) { return e.Inventory.Bag.CountOf(itemId); }

        public override string ClickInventory(string itemId)
        {
            if (e.Inventory.Bag.CountOf(itemId) < 1) return "You have no more of those.";
            if (stove.Phase == CK.StovePhase.Cooking || stove.Phase == CK.StovePhase.Done || stove.Phase == CK.StovePhase.Burnt)
                return "The pot is already full.";

            switch (stove.TryAddIngredient(itemId))
            {
                case CK.AddResult.Added:
                    e.Facts.Take(new Item(itemId), 1);
                    Raise();
                    return null;
                case CK.AddResult.NoWater:
                    return "Pour some liquid into the pot first.";
                default:
                    return "That doesn't go in this pot.";
            }
        }

        public override string ClickSlot(int slot) { return "Empty the pot to start over."; }

        public override string ClickOutput() { return e.TakeFromStove(StationId); }

        public override string ClickRecipe(RecipeBase recipe)
        {
            if (recipe is CK.CookedRecipe) return "Cook it with: " + NeedsText(recipe) + ".";
            return e.Craft(recipe.Id) ? "Made " + recipe.Name + "." : "You can't make that right now.";
        }

        public override CraftOutput Preview()
        {
            var o = new CraftOutput();
            switch (stove.Phase)
            {
                case CK.StovePhase.Done:
                    o.HasItem = true; o.Ready = true; o.Name = stove.Recipe.Name;
                    o.Reason = "Ready. Take it before it burns!";
                    break;
                case CK.StovePhase.Cooking:
                    o.HasItem = true; o.Ready = false; o.Name = stove.Recipe.Name;
                    o.Reason = "Still cooking...";
                    break;
                case CK.StovePhase.Burnt:
                    o.HasItem = true; o.Ready = true; o.Name = "Burnt food";
                    o.Reason = "It burned. Click to throw it out.";
                    break;
            }
            return o;
        }

        // ------------------------------------------------------------------ the recipe book

        public override List<RecipeBase> RecipesHere() { return e.Recipes.ForStation(Def.RecipeStation); }

        public override List<CraftBookEntry> Book()
        {
            var list = new List<CraftBookEntry>();
            foreach (var r in RecipesHere())
            {
                var entry = new CraftBookEntry { Recipe = r, Detail = NeedsText(r) };
                if (r is CK.CookedRecipe) entry.State = CraftBookState.Info;
                else if (QuestBlocked(r)) entry.State = CraftBookState.Locked;
                else entry.State = e.CanCraft(r.Id) ? CraftBookState.Ready : CraftBookState.Missing;
                list.Add(entry);
            }
            return list;
        }

        // ------------------------------------------------------------------ pour, heat, gauge

        public override List<CraftControl> Controls()
        {
            var list = new List<CraftControl>();

            var canister = e.ActiveCanister;
            bool canPour = (stove.Phase == CK.StovePhase.Empty || stove.Phase == CK.StovePhase.Liquid) && canister != null && canister.Units > 0;
            string canisterText = "No canister selected";
            if (canister != null)
            {
                Liquid held; CL.WaterQuality q;
                canisterText = canister.TryPeek(out held, out q) ? "Canister: " + held.Name + " x" + canister.Units : "Your canister is empty";
            }
            list.Add(new CraftControl { Id = "pour", Label = "Pour", Enabled = canPour, Text = canisterText });

            list.Add(new CraftControl { Id = "heat", Label = stove.IsOn ? "Snuff out" : "Light", Active = stove.IsOn });
            list.Add(new CraftControl { Id = "dump", Label = "Empty pot", Enabled = stove.Phase != CK.StovePhase.Empty });

            list.Add(new CraftControl
            {
                Id = "liquid",
                Text = stove.LiquidUnits > 0 ? stove.Liquid.Name + " x" + stove.LiquidUnits + " (" + stove.Quality + ")" : "No liquid in the pot"
            });

            list.Add(Progress());
            return list;
        }

        CraftControl Progress()
        {
            var c = new CraftControl { Id = "progress", Value = 0f };
            switch (stove.Phase)
            {
                case CK.StovePhase.Empty: c.Text = "Empty"; break;
                case CK.StovePhase.Liquid: c.Text = stove.IsOn ? "Heating..." : "Cold. Light the stove."; break;
                case CK.StovePhase.Prep: c.Text = stove.IsOn ? "Add the rest of the ingredients" : "Light the stove"; break;
                case CK.StovePhase.Cooking:
                    c.Value = stove.CookFraction;
                    c.Text = stove.IsOn ? "Cooking " + (int)(stove.CookFraction * 100f) + "%" : "Paused. Light the stove.";
                    break;
                case CK.StovePhase.Done:
                    c.Value = 1f;
                    c.Text = "Done! Burns in " + (int)((1f - stove.BurnFraction) * stove.Recipe.BurnWindowSeconds + 0.5f) + "s";
                    break;
                case CK.StovePhase.Burnt: c.Value = 1f; c.Text = "Burnt"; break;
            }
            return c;
        }

        public override string Press(string controlId)
        {
            switch (controlId)
            {
                case "pour": e.PourIntoStove(StationId); Raise(); break;   // the engine toasts why when it can't
                case "heat": if (stove.IsOn) stove.TurnOff(); else stove.TurnOn(); Raise(); break;
                case "dump": stove.Clear(); Raise(); break;
            }
            return null;
        }
    }
}
