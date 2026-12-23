using System;
using System.Collections.Generic;
using GameModel;
using Game.WeaponBridge;
using Game.Weapons;
using InventorySystem;

namespace GameCore
{
    /// <summary>
    /// The item definitions the game's content (quests, pickups, recipes) refers to by id.
    /// A quest's `new Item("herb")` and the inventory's ItemDefinition("herb") are tied together by this id.
    /// Add new items here (or call engine.ItemDb.Register from your own content code).
    /// Names match what the content already uses so the bag and the recipe lists read the same.
    /// The last argument of each definition is its base value in gold: shops pay and charge from it.
    /// </summary>
    public static class GameItems
    {
        public static void Register(ItemDatabase db)
        {
            // Saturday chores
            db.Register(new ItemDefinition("herb", "herb", ItemCategory.Material, 99, 5));
            db.Register(new ItemDefinition("flour", "flour", ItemCategory.Material, 99, 5));
            db.Register(new ItemDefinition("jar", "jar", ItemCategory.Material, 99, 5));
           

            // Weapons. These three are wired to real weapon data in RegisterWeapons below.
            db.Register(new ItemDefinition("old_sword", "Old Sword", ItemCategory.Weapon, 1, 30));
            db.Register(new ItemDefinition("hunting_bow", "Hunting Bow", ItemCategory.Weapon, 1, 60));
            db.Register(new ItemDefinition("apprentice_staff", "Apprentice Staff", ItemCategory.Weapon, 1, 70));

            db.Register(new ItemDefinition("boomerang", "Boomerang", ItemCategory.Weapon, 1, 60));
            db.Register(new ItemDefinition("pistol", "Pistol", ItemCategory.Weapon, 1, 150));
            db.Register(new ItemDefinition("arrow", "Arrow", ItemCategory.Material, 99, 1));
            db.Register(new ItemDefinition("pistol_ammo", "Pistol Ammo", ItemCategory.Material, 99, 2));

            // Quest rewards that have no weapon data yet: plain bag items until you add WeaponData and a Map line for them.
            db.Register(new ItemDefinition("wooden_sword", "Wooden Sword", ItemCategory.Weapon, 1, 15));
            db.Register(new ItemDefinition("sword", "Sword", ItemCategory.Weapon, 1, 50));

            // Armor (Equipment type-checks the slot). "Def" is the stat key Equipment.GetTotalBonus reads.
            db.Register(ItemDefinition.Armor("iron_helm", "Iron Helm", ArmorSlot.Head, 80,
                new Dictionary<string, float> { { "Def", 3 } }));

            db.Register(ItemDefinition.Armor("iron_boots", "Iron Boots", ArmorSlot.Feet, 60,
                new Dictionary<string, float> { { "Def", 2 } }));

          //My Actual Creations
          // Items declared in the content models. One line per model: the Item itself says what it is.

          RegisterDeclared(db, typeof(JourneyToTheEndModel.Items));
          RegisterDeclared(db,typeof(JourneyToTheEndModel.OneTimeItems));


    }

        /// <summary>Defines every Item declared in a model class (see ItemCatalog) so the bag knows it before the first pickup.</summary>
        public static void RegisterDeclared(ItemDatabase db, Type holder)
        {
            foreach (var item in ItemCatalog.In(holder)) db.Register(DefinitionFor(item));
        }

        /// <summary>Turns an Item's own declaration into the bag's definition. Also used when an undeclared item first arrives.</summary>
        public static ItemDefinition DefinitionFor(Item item)
        {
            bool armor = item.Kind == ItemKind.Armor;
            if (armor && item.Piece == ArmorPiece.None)
                throw new InvalidOperationException("Item '" + item.Id + "' is armor but has no place to wear it. Declare it with .Wears(ArmorPiece.X) instead of .As(ItemKind.Armor).");
            return new ItemDefinition(item.Id, item.Name, CategoryFor(item.Kind), item.MaxStack, item.Value,
                armorSlot: armor ? SlotFor(item.Piece) : ArmorSlot.None,
                statBonuses: item.Bonuses,
                locked: item.IsLocked);
        }

        /// <summary>The model's ArmorPiece as the bag's ArmorSlot (the model assembly cannot see InventorySystem).</summary>
        public static ArmorSlot SlotFor(ArmorPiece piece)
        {
            switch (piece)
            {
                case ArmorPiece.Head: return ArmorSlot.Head;
                case ArmorPiece.Chest: return ArmorSlot.Chest;
                case ArmorPiece.Hands: return ArmorSlot.Hands;
                case ArmorPiece.Legs: return ArmorSlot.Legs;
                case ArmorPiece.Feet: return ArmorSlot.Feet;
                default: return ArmorSlot.None;
            }
        }

        static ItemCategory CategoryFor(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Consumable: return ItemCategory.Consumable;
                case ItemKind.Material: return ItemCategory.Material;
                case ItemKind.Weapon: return ItemCategory.Weapon;
                case ItemKind.Quest: return ItemCategory.Quest;
                case ItemKind.Canister: return ItemCategory.Canister;
                case ItemKind.Armor: return ItemCategory.Armor;
                default: return ItemCategory.Misc;
            }
        }

        /// <summary>
        /// Fills the weapon database and says which bag item IS which weapon.
        /// ExampleWeapons is sample data: swap it for your own WeaponData and keep the Map lines.
        /// </summary>
        public static void RegisterWeapons(WeaponDatabase weapons, WeaponLink link)
        {
            ExampleWeapons.RegisterAll(weapons);

            link.Map("old_sword", ExampleWeapons.RustySword);
            link.Map("hunting_bow", ExampleWeapons.HuntingBow);
            link.Map("apprentice_staff", ExampleWeapons.ApprenticeStaff);
            link.Map("boomerang", ExampleWeapons.Boomerang);
            link.Map("pistol", ExampleWeapons.Pistol);
            link.Map("starter_axe", ExampleWeapons.AbrahamsBlade);
        }

        /// <summary>A sample vendor. Players pay 120% of base value and get 40% back when selling.</summary>
        public static Market CreateBlacksmith(ItemDatabase db)
        {
            var shop = new Market(db, "Blacksmith")
            {
                BuyMarkup = 1.2f,
                SellRate = 0.4f,
                BuyFilter = d => d.Category == ItemCategory.Weapon || d.Category == ItemCategory.Armor || d.Category == ItemCategory.Material
            };
            shop.AddStock("old_sword", 1);
            shop.AddStock("hunting_bow", 1);
            shop.AddStock("apprentice_staff", 1);
            shop.AddStock("iron_helm", 2);
            shop.AddStock("iron_boots", 2);
            shop.AddStock("boomerang", 1);
            shop.AddStock("pistol", 1);
            shop.AddInfiniteStock("arrow");
            shop.AddInfiniteStock("pistol_ammo");
            shop.AddInfiniteStock("jar");
            return shop;
        }
    }
}
