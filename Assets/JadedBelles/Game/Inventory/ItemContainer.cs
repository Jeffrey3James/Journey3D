using System;

namespace InventorySystem
{
    public struct ItemStack
    {
        public string ItemId;
        public int Quantity;
        public bool IsEmpty => string.IsNullOrEmpty(ItemId) || Quantity <= 0;
        public ItemStack(string itemId, int quantity) { ItemId = itemId; Quantity = quantity; }
    }

    /// <summary>Fixed-capacity, slot-based stackable item storage.</summary>
    public sealed class ItemContainer
    {
        private readonly ItemStack[] _slots;
        private readonly ItemDatabase _db;

        public event Action<int> SlotChanged;

        /// <summary>Raised whenever the TOTAL of one item changes (item id, new total). Fires for Add/Remove/RemoveAt, so
        /// anything that touches the bag (shops, equipping, quests) is visible to listeners.</summary>
        public event Action<string, int> ItemCountChanged;

        public int Capacity => _slots.Length;
        public ItemStack this[int slot] => _slots[slot];

        public ItemContainer(ItemDatabase db, int capacity)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _slots = new ItemStack[capacity];
        }

        public int CountOf(string itemId)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty && _slots[i].ItemId == itemId) total += _slots[i].Quantity;
            return total;
        }

        public bool Has(string itemId, int quantity = 1) => CountOf(itemId) >= quantity;

        /// <summary>True if the item's definition is locked. Checked by id, so any new Item("x") in content is covered.</summary>
        public bool IsLocked(string itemId) => _db.TryGet(itemId, out var def) && def.Locked;

        /// <summary>How many more of this item could be added right now.</summary>
        public int SpaceFor(string itemId)
        {
            if (!_db.TryGet(itemId, out var def)) return 0;
            long space = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsEmpty) space += def.MaxStack;
                else if (_slots[i].ItemId == itemId) space += def.MaxStack - _slots[i].Quantity;
            }
            return (int)Math.Min(space, int.MaxValue);
        }

        public bool CanAdd(string itemId, int quantity) => quantity > 0 && SpaceFor(itemId) >= quantity;

        /// <summary>Adds items, topping up existing stacks first. Returns the leftover that did not fit.</summary>
        public int Add(string itemId, int quantity)
        {
            if (quantity <= 0) return 0;
            if (!_db.TryGet(itemId, out var def)) return quantity;
            int requested = quantity;

            for (int i = 0; i < _slots.Length && quantity > 0; i++)
            {
                if (_slots[i].IsEmpty || _slots[i].ItemId != itemId) continue;
                int room = def.MaxStack - _slots[i].Quantity;
                if (room <= 0) continue;
                int moved = Math.Min(room, quantity);
                _slots[i].Quantity += moved;
                quantity -= moved;
                SlotChanged?.Invoke(i);
            }

            for (int i = 0; i < _slots.Length && quantity > 0; i++)
            {
                if (!_slots[i].IsEmpty) continue;
                int moved = Math.Min(def.MaxStack, quantity);
                _slots[i] = new ItemStack(itemId, moved);
                quantity -= moved;
                SlotChanged?.Invoke(i);
            }
            if (quantity < requested) ItemCountChanged?.Invoke(itemId, CountOf(itemId));
            return quantity;
        }

        /// <summary>All-or-nothing removal across stacks.</summary>
        public bool Remove(string itemId, int quantity)
        {
            if (quantity <= 0 || CountOf(itemId) < quantity) return false;
            for (int i = _slots.Length - 1; i >= 0 && quantity > 0; i--)
            {
                if (_slots[i].IsEmpty || _slots[i].ItemId != itemId) continue;
                int taken = Math.Min(_slots[i].Quantity, quantity);
                SetQuantity(i, _slots[i].Quantity - taken);
                quantity -= taken;
            }
            ItemCountChanged?.Invoke(itemId, CountOf(itemId));
            return true;
        }

        public bool RemoveAt(int slot, int quantity)
        {
            if (slot < 0 || slot >= _slots.Length) return false;
            if (_slots[slot].IsEmpty || quantity <= 0 || _slots[slot].Quantity < quantity) return false;
            string id = _slots[slot].ItemId;
            SetQuantity(slot, _slots[slot].Quantity - quantity);
            ItemCountChanged?.Invoke(id, CountOf(id));
            return true;
        }

        /// <summary>Swaps two slots, or merges them if they hold the same item.</summary>
        public bool Swap(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= _slots.Length || b >= _slots.Length) return false;

            if (!_slots[a].IsEmpty && !_slots[b].IsEmpty && _slots[a].ItemId == _slots[b].ItemId
                && _db.TryGet(_slots[a].ItemId, out var def))
            {
                int moved = Math.Min(def.MaxStack - _slots[b].Quantity, _slots[a].Quantity);
                if (moved > 0)
                {
                    _slots[b].Quantity += moved;
                    SetQuantity(a, _slots[a].Quantity - moved);
                    SlotChanged?.Invoke(b);
                    return true;
                }
            }

            var tmp = _slots[a];
            _slots[a] = _slots[b];
            _slots[b] = tmp;
            SlotChanged?.Invoke(a);
            SlotChanged?.Invoke(b);
            return true;
        }

        private void SetQuantity(int slot, int quantity)
        {
            if (quantity <= 0) _slots[slot] = default;
            else _slots[slot].Quantity = quantity;
            SlotChanged?.Invoke(slot);
        }
    }
}
