using CraftingSystem;
using GameModel;
using Mats = GameModel.JourneyToTheEndModel.Items;

namespace GameCore
{
    /// <summary>
    /// SAMPLE content for the armor table: five pieces of fur and pelt armor, one per slot, made from materials the
    /// Journey content already has (rabbit fur, dire wolf pelt). It exists so the table has something to show.
    /// Nothing calls it for you: add  SampleArmor.AddTo(e);  to JourneyToTheEnd.AddContent while you try the table, then
    /// replace it with your real armor (declare the items in your model file, add the recipes with .At("armor")).
    /// </summary>
    public static class SampleArmor
    {
        /// <summary>The station id the recipes belong to: the id of the armor table (CraftStationDefaults.Armor).</summary>
        public const string Station = GameCore.Ui.CraftStationDefaults.Armor;

        public static class Pieces
        {
            // Wears = which slot it goes in (armor stacks to one). Bonus("Def", n) is what ArmorStatLink feeds into the stat sheet.
            public static readonly Item furCap = new Item("fur_cap", "Fur Cap").Wears(ArmorPiece.Head).Bonus("Def", 1).Worth(18);
            public static readonly Item peltVest = new Item("pelt_vest", "Pelt Vest").Wears(ArmorPiece.Chest).Bonus("Def", 3).Worth(45);
            public static readonly Item furGloves = new Item("fur_gloves", "Fur Gloves").Wears(ArmorPiece.Hands).Bonus("Def", 1).Worth(16);
            public static readonly Item peltLeggings = new Item("pelt_leggings", "Pelt Leggings").Wears(ArmorPiece.Legs).Bonus("Def", 2).Worth(35);
            public static readonly Item furBoots = new Item("fur_boots", "Fur Boots").Wears(ArmorPiece.Feet).Bonus("Def", 1).Worth(20);
        }

        public static void AddTo(GameEngine e)
        {
            // The bag has to know the items before a recipe can hand one over.
            GameItems.RegisterDeclared(e.ItemDb, typeof(Pieces));

            e.Recipes.Add(new Recipe("make_fur_cap", "Fur Cap").Need(Mats.rabbitfur, 3).Give(Pieces.furCap, 1).At(Station));
            e.Recipes.Add(new Recipe("make_fur_gloves", "Fur Gloves").Need(Mats.rabbitfur, 2).Give(Pieces.furGloves, 1).At(Station));
            e.Recipes.Add(new Recipe("make_fur_boots", "Fur Boots").Need(Mats.rabbitfur, 2).Need(Mats.direWolfPelt, 1).Give(Pieces.furBoots, 1).At(Station));
            e.Recipes.Add(new Recipe("make_pelt_leggings", "Pelt Leggings").Need(Mats.direWolfPelt, 2).Need(Mats.rabbitfur, 2).Give(Pieces.peltLeggings, 1).At(Station));
            e.Recipes.Add(new Recipe("make_pelt_vest", "Pelt Vest").Need(Mats.direWolfPelt, 3).Need(Mats.rabbitfur, 2).Give(Pieces.peltVest, 1).At(Station));
        }
    }
}
