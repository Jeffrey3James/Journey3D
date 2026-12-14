using System;
using System.Collections.Generic;
using GameModel;
using InventorySystem;

namespace GameCore
{
    /// <summary>
    /// The shared world state conversations, quests and crafting read and write: flags and the item bag.
    /// The bag is NOT stored here any more: items live in PlayerInventory.Bag (InventorySystem), and this class
    /// translates quest-side Items to inventory item ids (Item.Id == ItemDefinition.Id).
    /// </summary>
    public sealed class GameFacts
    {
        readonly HashSet<string> flags = new HashSet<string>();
        readonly Dictionary<Item, int> pending = new Dictionary<Item, int>();
        readonly ItemDatabase db;
        readonly PlayerInventory inventory;

        public event Action<Item, int> ItemChanged;   // item, new count in the bag

        public GameFacts(ItemDatabase db, PlayerInventory inventory)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (inventory == null) throw new ArgumentNullException("inventory");
            this.db = db;
            this.inventory = inventory;
            inventory.ItemCountChanged += delegate (string id, int count)
            {
                if (ItemChanged != null) ItemChanged(ToItem(id), count);
            };
        }

        public PlayerInventory Inventory { get { return inventory; } }

        public bool HasFlag(string flag) { return flags.Contains(flag); }
        public void SetFlag(string flag) { flags.Add(flag); }
        public void ClearFlag(string flag) { flags.Remove(flag); }

        public bool HasFlag(Flag flag) { return flags.Contains(flag.Name); }
        public void SetFlag(Flag flag) { flags.Add(flag.Name); }
        public void ClearFlag(Flag flag) { flags.Remove(flag.Name); }

        // ------------------------------------------------------------------ items (backed by the inventory bag)

        public int Count(Item item) { return inventory.Bag.CountOf(item.Id); }

        /// <summary>Adds to the bag. Returns how many did NOT fit (0 = everything went in).</summary>
        public int Give(Item item, int amount = 1)
        {
            if (amount <= 0) return 0;
            EnsureDefined(item);
            return inventory.Bag.Add(item.Id, amount);
        }

        public bool CanGive(Item item, int amount = 1)
        {
            EnsureDefined(item);
            return inventory.Bag.CanAdd(item.Id, amount);
        }

        /// <summary>Removes items from the bag. Locked items (the world map) are never taken: returns false.</summary>
        public bool Take(Item item, int amount = 1)
        {
            if (inventory.Bag.IsLocked(item.Id)) return false;
            return inventory.Bag.Remove(item.Id, amount);
        }

        /// <summary>Everything in the bag, totalled per item (a stack split over several slots shows once).</summary>
        public IEnumerable<KeyValuePair<Item, int>> Items
        {
            get
            {
                var order = new List<string>();
                var totals = new Dictionary<string, int>();
                var bag = inventory.Bag;
                for (int i = 0; i < bag.Capacity; i++)
                {
                    var s = bag[i];
                    if (s.IsEmpty) continue;
                    if (!totals.ContainsKey(s.ItemId)) { order.Add(s.ItemId); totals[s.ItemId] = 0; }
                    totals[s.ItemId] += s.Quantity;
                }
                var result = new List<KeyValuePair<Item, int>>();
                for (int i = 0; i < order.Count; i++) result.Add(new KeyValuePair<Item, int>(ToItem(order[i]), totals[order[i]]));
                return result;
            }
        }

        // ------------------------------------------------------------------ items that did not fit

        public bool HasPending { get { return pending.Count > 0; } }

        public IEnumerable<KeyValuePair<Item, int>> Pending { get { return new List<KeyValuePair<Item, int>>(pending); } }

        /// <summary>Remembers items that did not fit so they are not lost (quest rewards, gifts).</summary>
        public void HoldForLater(Item item, int amount)
        {
            if (amount <= 0) return;
            int n;
            pending.TryGetValue(item, out n);
            pending[item] = n + amount;
        }

        /// <summary>Tries to move held items into the bag. Returns how many items went in.</summary>
        public int DeliverPending()
        {
            if (pending.Count == 0) return 0;
            int delivered = 0;
            var keys = new List<Item>(pending.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                int want = pending[keys[i]];
                int left = Give(keys[i], want);
                delivered += want - left;
                if (left == 0) pending.Remove(keys[i]); else pending[keys[i]] = left;
            }
            return delivered;
        }

        public void Clear()
        {
            flags.Clear();
            pending.Clear();
            var bag = inventory.Bag;
            for (int i = 0; i < bag.Capacity; i++)
            {
                var s = bag[i];
                if (!s.IsEmpty) bag.RemoveAt(i, s.Quantity);
            }
        }

        public IEnumerable<string> Flags { get { return flags; } }

        // ------------------------------------------------------------------ helpers

        /// <summary>An item the quests mention but nobody registered still works: it becomes a plain Misc item.</summary>
        void EnsureDefined(Item item)
        {
            if (!db.Contains(item.Id)) db.Register(GameItems.DefinitionFor(item));
        }

        Item ToItem(string id)
        {
            ItemDefinition def;
            return db.TryGet(id, out def) ? new Item(id, def.Name) : new Item(id);
        }
    }
}
