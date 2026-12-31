using System.Collections.Generic;
using CraftingSystem.Cooking.Kitchen;

namespace CraftingSystem.Cooking.Food
{
    /// <summary>
    /// Separate pocket for cooked food. Each dish keeps its own quality, so a Clear stew and a Murky
    /// stew are different items. Standalone here; map it onto your inventory assembly as a Food pocket.
    /// </summary>
    public sealed class FoodInventory
    {
        readonly List<Dish> _items = new List<Dish>();

        public int Capacity { get; }
        public IReadOnlyList<Dish> Items { get { return _items; } }
        public int Count { get { return _items.Count; } }
        public bool IsFull { get { return _items.Count >= Capacity; } }

        public FoodInventory(int capacity)
        {
            Capacity = capacity < 1 ? 1 : capacity;
        }

        public bool TryAdd(Dish dish)
        {
            if (dish == null || IsFull) return false;
            _items.Add(dish);
            return true;
        }

        public void Clear() { _items.Clear(); }

        public bool Remove(Dish dish)
        {
            return _items.Remove(dish);
        }
    }
}
