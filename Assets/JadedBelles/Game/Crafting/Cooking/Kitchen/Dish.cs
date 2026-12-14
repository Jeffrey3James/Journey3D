using CraftingSystem.Cooking.Liquids;

namespace CraftingSystem.Cooking.Kitchen
{
    /// <summary>A finished meal. Quality is locked at the moment the first ingredient went in.</summary>
    public sealed class Dish
    {
        public string RecipeId { get; }
        public string Name { get; }
        public WaterQuality Quality { get; }
        public int Heal { get; }

        public Dish(string recipeId, string name, WaterQuality quality, int heal)
        {
            RecipeId = recipeId;
            Name = name;
            Quality = quality;
            Heal = heal;
        }
    }
}
