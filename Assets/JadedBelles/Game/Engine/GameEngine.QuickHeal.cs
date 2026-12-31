using CraftingSystem.Cooking.Liquids;
using CK = CraftingSystem.Cooking.Kitchen;

namespace GameCore
{
    /// <summary>
    /// The quick heal slot. It points at one kind of cooked food (recipe + quality) and covers that whole stack in the
    /// food pocket. The dishes never move, so cooking more tops the slot up and an empty slot stays assigned.
    /// </summary>
    public sealed partial class GameEngine
    {
        public string QuickHealRecipeId { get; private set; }
        public string QuickHealName { get; private set; }
        public WaterQuality QuickHealQuality { get; private set; }
        public bool HasQuickHeal { get { return !string.IsNullOrEmpty(QuickHealRecipeId); } }

        public bool IsQuickHeal(string recipeId, WaterQuality quality)
        {
            return HasQuickHeal && QuickHealRecipeId == recipeId && QuickHealQuality == quality;
        }

        public void SetQuickHeal(string recipeId, string name, WaterQuality quality)
        {
            QuickHealRecipeId = recipeId;
            QuickHealName = name;
            QuickHealQuality = quality;
        }

        public void ClearQuickHeal() { SetQuickHeal(null, null, default(WaterQuality)); }

        /// <summary>How many of the slotted food the player is carrying.</summary>
        public int QuickHealCount
        {
            get
            {
                int n = 0;
                foreach (var dish in Food.Items)
                    if (IsQuickHeal(dish.RecipeId, dish.Quality)) n++;
                return n;
            }
        }

        /// <summary>Eats one from the slot (raises DishEaten). False if the slot is unset or has run out.</summary>
        public bool EatQuickHeal()
        {
            CK.Dish found = null;
            foreach (var dish in Food.Items)
                if (IsQuickHeal(dish.RecipeId, dish.Quality)) { found = dish; break; }
            return found != null && EatDish(found);
        }
    }
}
