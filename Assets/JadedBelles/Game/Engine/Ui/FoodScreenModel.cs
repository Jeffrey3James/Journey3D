using System.Collections.Generic;
using CraftingSystem.Cooking.Kitchen;
using CraftingSystem.Cooking.Liquids;

namespace GameCore.Ui
{
    /// <summary>One line in the food list: every dish of the same recipe and quality is grouped into a single row.</summary>
    public sealed class FoodRow
    {
        public string RecipeId;
        public string Name;
        public WaterQuality Quality;
        public int Heal;
        public int Quantity;
        public bool IsQuickHeal;
        public string Detail;        // "Clean  -  heals 30"
    }

    /// <summary>
    /// The food screen: the cooked dishes the player carries (engine.Food), with an Eat button on each.
    /// No UI code in here. Read Foods(), call Eat(), redraw when Changed fires.
    /// </summary>
    public sealed class FoodScreenModel : UiModel
    {
        readonly GameEngine e;
        public string Message { get; private set; }

        public FoodScreenModel(GameEngine engine) : base(UiPanelIds.Food) { e = engine; }

        public string Title { get { return "Food"; } }

        /// <summary>"3 / 30".</summary>
        public string CountText { get { return e.Food.Count + " / " + e.Food.Capacity; } }

        public List<FoodRow> Foods()
        {
            var list = new List<FoodRow>();
            var byKey = new Dictionary<string, FoodRow>();
            foreach (var dish in e.Food.Items)
            {
                string key = dish.RecipeId + "|" + (int)dish.Quality;
                FoodRow row;
                if (!byKey.TryGetValue(key, out row))
                {
                    row = new FoodRow
                    {
                        RecipeId = dish.RecipeId,
                        Name = dish.Name,
                        Quality = dish.Quality,
                        Heal = dish.Heal,
                        IsQuickHeal = e.IsQuickHeal(dish.RecipeId, dish.Quality),
                        Detail = dish.Quality + "  -  heals " + dish.Heal
                    };
                    byKey[key] = row;
                    list.Add(row);
                }
                row.Quantity++;
            }
            return list;
        }

        /// <summary>Eats one dish of that recipe and quality.</summary>
        public void Eat(string recipeId, WaterQuality quality)
        {
            Dish found = null;
            foreach (var dish in e.Food.Items)
                if (dish.RecipeId == recipeId && dish.Quality == quality) { found = dish; break; }

            if (found == null || !e.EatDish(found)) { Say("There is nothing like that left."); return; }
            Say("You ate " + found.Name + " (heals " + found.Heal + ").");
        }

        /// <summary>Puts that stack in the quick heal slot, or takes it out if it is already there.</summary>
        public void ToggleQuickHeal(string recipeId, string name, WaterQuality quality)
        {
            if (e.IsQuickHeal(recipeId, quality)) { e.ClearQuickHeal(); Say(name + " removed from quick heal."); return; }
            e.SetQuickHeal(recipeId, name, quality);
            Say(name + " set as your quick heal.");
        }

        void Say(string message) { Message = message ?? ""; Raise(); }
    }
}
