using System;
using System.Collections.Generic;

namespace InventorySystem
{
    public enum ItemCategory { Misc, Consumable, Material, Weapon, Armor, Quest, Canister }   // appended: never reorder

    public enum ArmorSlot { None, Head, Chest, Hands, Legs, Feet, Back, MainHand, Necklace, Ring, Ring2, OffHand }   // appended: never reorder. Back is no longer worn (see Equipment.Slots).

    /// <summary>Immutable description of an item type. Inventories only store item ids + quantities.</summary>
    public sealed class ItemDefinition
    {
        public string Id { get; }
        /// <summary>Stable guid made from the id: the same id always gives the same Uid, so saves can store it instead of a string.</summary>
        public SerializableGuid Uid { get; }
        public string Name { get; }
        public ItemCategory Category { get; }
        public int MaxStack { get; }
        public int BaseValue { get; }
        public ArmorSlot ArmorSlot { get; }
        public IReadOnlyDictionary<string, float> StatBonuses { get; }
        /// <summary>Locked items can never leave the player: no selling, no stash, no Facts.Take.</summary>
        public bool Locked { get; }

        public ItemDefinition(string id, string name, ItemCategory category, int maxStack = 99,
            int baseValue = 0, ArmorSlot armorSlot = ArmorSlot.None,
            IDictionary<string, float> statBonuses = null, bool locked = false)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("Item id required.", nameof(id));
            if (category == ItemCategory.Armor && armorSlot == ArmorSlot.None)
                throw new ArgumentException("Armor items must specify an ArmorSlot.", nameof(armorSlot));
            if (category != ItemCategory.Armor && armorSlot != ArmorSlot.None)
                throw new ArgumentException("Only Armor items can have an ArmorSlot.", nameof(armorSlot));

            Id = id;
            Uid = UidFor(id);
            Name = name ?? id;
            Category = category;
            MaxStack = (category == ItemCategory.Armor || category == ItemCategory.Canister) ? 1 : Math.Max(1, maxStack);
            BaseValue = Math.Max(0, baseValue);
            ArmorSlot = armorSlot;
            Locked = locked;
            StatBonuses = statBonuses != null
                ? new Dictionary<string, float>(statBonuses)
                : new Dictionary<string, float>();
        }

        /// <summary>The guid an item id always gets. Item.Uid (GameModel) makes the same one.</summary>
        public static SerializableGuid UidFor(string id) => SerializableGuid.FromName("Item", id);

        public static ItemDefinition Armor(string id, string name, ArmorSlot slot, int baseValue = 0,
            IDictionary<string, float> statBonuses = null)
            => new ItemDefinition(id, name, ItemCategory.Armor, 1, baseValue, slot, statBonuses);

        /// <summary>A canister carried in the loadout. Its effect is its StatBonuses (the same keys armor uses, e.g. "Def"),
        /// read through CanisterLoadout.GetTotalBonus. Always one per stack.</summary>
        public static ItemDefinition Canister(string id, string name, int baseValue = 0,
            IDictionary<string, float> statBonuses = null)
            => new ItemDefinition(id, name, ItemCategory.Canister, 1, baseValue, ArmorSlot.None, statBonuses);
    }

    public sealed class ItemDatabase
    {
        private readonly Dictionary<string, ItemDefinition> _items = new Dictionary<string, ItemDefinition>();
        private readonly Dictionary<SerializableGuid, string> _idByUid = new Dictionary<SerializableGuid, string>();

        public void Register(ItemDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            string other;
            if (_idByUid.TryGetValue(def.Uid, out other) && other != def.Id)
                throw new InvalidOperationException("Item ids '" + other + "' and '" + def.Id + "' produce the same guid. Rename one of them.");
            _items[def.Id] = def;
            _idByUid[def.Uid] = def.Id;
        }

        // ---- by guid (what saves store). The string id stays the key inside the module until the rest of it moves over.

        public bool TryGetId(SerializableGuid uid, out string id) => _idByUid.TryGetValue(uid, out id);

        public bool TryGet(SerializableGuid uid, out ItemDefinition def)
        {
            string id;
            if (_idByUid.TryGetValue(uid, out id)) return _items.TryGetValue(id, out def);
            def = null;
            return false;
        }

        public bool Contains(SerializableGuid uid) => _idByUid.ContainsKey(uid);

        public bool TryGet(string id, out ItemDefinition def)
        {
            if (id == null) { def = null; return false; }
            return _items.TryGetValue(id, out def);
        }

        public ItemDefinition Get(string id) => TryGet(id, out var d) ? d : null;
        public bool Contains(string id) => id != null && _items.ContainsKey(id);
        public IEnumerable<ItemDefinition> All => _items.Values;
    }
}
