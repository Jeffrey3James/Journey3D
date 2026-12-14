using System.Collections.Generic;

namespace InventorySystem
{
    /// <summary>Reference only: delete or adapt. Shows the typical setup flow.</summary>
    internal static class ExampleUsage
    {
        internal static void Run()
        {
            var db = new ItemDatabase();
            db.Register(new ItemDefinition("potion", "Potion", ItemCategory.Consumable, 20, 25));
            db.Register(ItemDefinition.Armor("iron_helm", "Iron Helm", ArmorSlot.Head, 80,
                new Dictionary<string, float> { { "Def", 3 } }));
            db.Register(ItemDefinition.Armor("iron_boots", "Iron Boots", ArmorSlot.Feet, 60,
                new Dictionary<string, float> { { "Def", 2 } }));

            var player = new PlayerInventory(db, bagCapacity: 20, startingGold: 500);

            var shop = new Market(db, "Blacksmith") { BuyMarkup = 1.2f, SellRate = 0.4f };
            shop.AddStock("iron_helm", 1);
            shop.AddInfiniteStock("potion");

            shop.TryBuy(player, "iron_helm", 1);
            shop.TryBuy(player, "potion", 5);

            player.EquipFromBag(0);                         // helm goes on, type-checked
            var bad = player.Equipment.Equip(ArmorSlot.Feet, "iron_helm", out _); // WrongSlot
            float def = player.Equipment.GetTotalBonus("Def");
        }
    }
}
