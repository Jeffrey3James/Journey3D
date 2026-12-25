using System.Text;
using InventorySystem;

namespace GameCore.Ui
{
    /// <summary>
    /// Short plain-text descriptions of items for crafting screens, so every table words them the same way.
    /// The stat format matches the bag screen ("Def +3  Atk +1").
    /// </summary>
    public static class CraftItemText
    {
        /// <summary>"Def +3  Atk +1", or "" when the item has no bonuses.</summary>
        public static string Bonuses(ItemDefinition def)
        {
            if (def == null || def.StatBonuses.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var kv in def.StatBonuses)
            {
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(kv.Key).Append(kv.Value >= 0 ? " +" : " ").Append(kv.Value);
            }
            return sb.ToString();
        }

        /// <summary>One line for a recipe-book row: where armor is worn, then its stats ("Head  Def +1"). Other items: just the stats.</summary>
        public static string Summary(ItemDefinition def)
        {
            if (def == null) return "";
            string bonuses = Bonuses(def);
            if (def.Category != ItemCategory.Armor) return bonuses;
            return bonuses.Length > 0 ? def.ArmorSlot + "  " + bonuses : def.ArmorSlot.ToString();
        }

        /// <summary>What the player has on in the slot this armor would go into: "Worn now: Iron Helm (Def +3)" or "Worn now: nothing".</summary>
        public static string WornNow(GameEngine e, ItemDefinition armor)
        {
            if (e == null || armor == null || armor.Category != ItemCategory.Armor) return "";
            string wornId = e.Inventory.Equipment.Get(e.Inventory.Equipment.SlotFor(armor.Id));
            ItemDefinition worn;
            if (wornId == null || !e.ItemDb.TryGet(wornId, out worn)) return "Worn now: nothing";
            string bonuses = Bonuses(worn);
            return "Worn now: " + worn.Name + (bonuses.Length > 0 ? " (" + bonuses + ")" : "");
        }
    }
}
