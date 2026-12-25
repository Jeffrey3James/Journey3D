using System;
using System.Collections.Generic;

namespace InventorySystem
{
    public enum EquipResult { Success, UnknownItem, NotArmor, WrongSlot, EmptySlot, BagFull,
        NotCanister, SlotLocked, Duplicate, StashFull, NoStashAccess }   // appended: never reorder

    /// <summary>Currently worn armor, one item per ArmorSlot, with type checking.</summary>
    public sealed class Equipment
    {
        /// <summary>The ten worn slots, in display order. MainHand takes a weapon (set by WeaponLink); the rest take armor.
        /// A ring is declared as ArmorSlot.Ring and can be worn in Ring or Ring2.</summary>
        public static readonly ArmorSlot[] Slots =
            { ArmorSlot.MainHand, ArmorSlot.Head, ArmorSlot.Chest, ArmorSlot.Hands, ArmorSlot.Legs, ArmorSlot.Feet,
              ArmorSlot.Necklace, ArmorSlot.Ring, ArmorSlot.Ring2, ArmorSlot.OffHand };

        private readonly ItemDatabase _db;
        private readonly Dictionary<ArmorSlot, string> _worn = new Dictionary<ArmorSlot, string>();

        /// <summary>slot, previous item id (or null), new item id (or null).</summary>
        public event Action<ArmorSlot, string, string> Changed;

        public Equipment(ItemDatabase db) { _db = db ?? throw new ArgumentNullException(nameof(db)); }

        public IEnumerable<KeyValuePair<ArmorSlot, string>> Worn => _worn;

        public string Get(ArmorSlot slot) => _worn.TryGetValue(slot, out var id) ? id : null;

        /// <summary>Checks the item exists, is armor, and (if a slot is given) matches that slot.</summary>
        public EquipResult CanEquip(string itemId, ArmorSlot? slot = null)
        {
            if (!_db.TryGet(itemId, out var def)) return EquipResult.UnknownItem;
            if (def.Category != ItemCategory.Armor) return EquipResult.NotArmor;
            if (Array.IndexOf(Slots, def.ArmorSlot) < 0 || def.ArmorSlot == ArmorSlot.MainHand) return EquipResult.WrongSlot;
            if (slot.HasValue && !Fits(def.ArmorSlot, slot.Value)) return EquipResult.WrongSlot;
            return EquipResult.Success;
        }

        static bool Fits(ArmorSlot item, ArmorSlot slot) => item == slot || (item == ArmorSlot.Ring && slot == ArmorSlot.Ring2);

        /// <summary>Where Equip would put this item: its own slot, except that a ring takes the second ring slot when
        /// the first is taken and the second is free. ArmorSlot.None for an unknown item.</summary>
        public ArmorSlot SlotFor(string itemId)
        {
            if (!_db.TryGet(itemId, out var def)) return ArmorSlot.None;
            if (def.ArmorSlot == ArmorSlot.Ring && Get(ArmorSlot.Ring) != null && Get(ArmorSlot.Ring2) == null) return ArmorSlot.Ring2;
            return def.ArmorSlot;
        }

        /// <summary>Equips into the item's own slot. 'replaced' is whatever was worn there before.</summary>
        public EquipResult Equip(string itemId, out string replaced)
        {
            replaced = null;
            var check = CanEquip(itemId);
            if (check != EquipResult.Success) return check;
            return Equip(SlotFor(itemId), itemId, out replaced);
        }

        /// <summary>Equips into an explicit slot; fails with WrongSlot if the item doesn't belong there.</summary>
        public EquipResult Equip(ArmorSlot slot, string itemId, out string replaced)
        {
            replaced = null;
            var check = CanEquip(itemId, slot);
            if (check != EquipResult.Success) return check;

            replaced = Get(slot);
            _worn[slot] = itemId;
            Changed?.Invoke(slot, replaced, itemId);
            return EquipResult.Success;
        }

        public string MainHand => Get(ArmorSlot.MainHand);

        /// <summary>Puts a weapon item in the main hand. Only WeaponLink calls this, because the weapon controller owns the real weapon.</summary>
        public EquipResult SetMainHand(string itemId)
        {
            if (!_db.TryGet(itemId, out var def)) return EquipResult.UnknownItem;
            if (def.Category != ItemCategory.Weapon) return EquipResult.WrongSlot;
            string previous = Get(ArmorSlot.MainHand);
            if (previous == itemId) return EquipResult.Success;
            _worn[ArmorSlot.MainHand] = itemId;
            Changed?.Invoke(ArmorSlot.MainHand, previous, itemId);
            return EquipResult.Success;
        }

        public void ClearMainHand() { Unequip(ArmorSlot.MainHand, out _); }

        public bool Unequip(ArmorSlot slot, out string removed)
        {
            if (!_worn.TryGetValue(slot, out removed)) return false;
            _worn.Remove(slot);
            Changed?.Invoke(slot, removed, null);
            return true;
        }

        /// <summary>Sum of a stat bonus (e.g. "Def") across everything worn.</summary>
        public float GetTotalBonus(string statId)
        {
            float total = 0f;
            foreach (var kv in _worn)
                if (_db.TryGet(kv.Value, out var def) && def.StatBonuses.TryGetValue(statId, out var v))
                    total += v;
            return total;
        }
    }
}
