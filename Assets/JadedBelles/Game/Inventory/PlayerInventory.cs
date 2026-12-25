using System;

namespace InventorySystem
{
    /// <summary>The player's bag, worn armor, and gold in one place.</summary>
    public sealed class PlayerInventory
    {
        private readonly ItemDatabase _db;

        public ItemContainer Bag { get; }
        public Equipment Equipment { get; }

        /// <summary>Home storage. Canisters can be swapped from here or straight from the bag.</summary>
        public ItemContainer Stash { get; }

        /// <summary>The canisters being carried (three slots, locked until unlocked).</summary>
        public CanisterLoadout Canisters { get; }

        /// <summary>True while the player is at their stash. Canisters can only be swapped while this is on; the stash menu owns it.</summary>
        public bool StashAccess { get; set; }
        public int Gold { get; private set; }

        public event Action<int> GoldChanged;

        /// <summary>Forwarded from the bag: (item id, new total in the bag).</summary>
        public event Action<string, int> ItemCountChanged;

        public PlayerInventory(ItemDatabase db, int bagCapacity = 30, int startingGold = 0, int stashCapacity = 60)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            Bag = new ItemContainer(db, bagCapacity);
            Bag.ItemCountChanged += (id, total) => ItemCountChanged?.Invoke(id, total);
            Equipment = new Equipment(db);
            Stash = new ItemContainer(db, stashCapacity);
            Canisters = new CanisterLoadout(db);
            Gold = Math.Max(0, startingGold);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
            GoldChanged?.Invoke(Gold);
        }

        /// <summary>For loading saves: sets the gold outright.</summary>
        public void SetGold(int amount)
        {
            Gold = Math.Max(0, amount);
            GoldChanged?.Invoke(Gold);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0 || Gold < amount) return false;
            Gold -= amount;
            GoldChanged?.Invoke(Gold);
            return true;
        }

        /// <summary>Wears the armor in a bag slot. Any previously worn piece goes back into the bag.</summary>
        public EquipResult EquipFromBag(int bagSlot)
        {
            if (bagSlot < 0 || bagSlot >= Bag.Capacity || Bag[bagSlot].IsEmpty) return EquipResult.EmptySlot;

            string itemId = Bag[bagSlot].ItemId;
            var check = Equipment.CanEquip(itemId);
            if (check != EquipResult.Success) return check;

            var target = Equipment.SlotFor(itemId);
            Bag.RemoveAt(bagSlot, 1);
            Equipment.Equip(target, itemId, out string replaced);

            if (replaced != null && Bag.Add(replaced, 1) > 0)
            {
                // Bag had no room for the old piece: roll everything back.
                Equipment.Equip(target, replaced, out _);
                Bag.Add(itemId, 1);
                return EquipResult.BagFull;
            }
            return EquipResult.Success;
        }

        public EquipResult UnequipToBag(ArmorSlot slot)
        {
            string id = Equipment.Get(slot);
            if (id == null) return EquipResult.EmptySlot;
            if (!Bag.CanAdd(id, 1)) return EquipResult.BagFull;

            Equipment.Unequip(slot, out _);
            Bag.Add(id, 1);
            return EquipResult.Success;
        }

        // ------------------------------------------------------------------ canisters and the stash

        /// <summary>Puts the canister in a stash slot into a loadout slot. Whatever was in that loadout slot goes to the stash.</summary>
        public EquipResult EquipCanisterFromStash(int stashSlot, int canisterSlot)
        {
            if (!StashAccess) return EquipResult.NoStashAccess;
            if (stashSlot < 0 || stashSlot >= Stash.Capacity || Stash[stashSlot].IsEmpty) return EquipResult.EmptySlot;

            string itemId = Stash[stashSlot].ItemId;
            var check = Canisters.CanEquip(canisterSlot, itemId);
            if (check != EquipResult.Success) return check;

            Stash.RemoveAt(stashSlot, 1);
            Canisters.Equip(canisterSlot, itemId, out string replaced);

            if (replaced != null && Stash.Add(replaced, 1) > 0)
            {
                // No room for the old canister: roll everything back.
                Canisters.Equip(canisterSlot, replaced, out _);
                Stash.Add(itemId, 1);
                return EquipResult.StashFull;
            }
            return EquipResult.Success;
        }

        /// <summary>Equips a canister straight from the bag, anywhere. Whatever was in the slot goes back to the bag.</summary>
        public EquipResult EquipCanisterFromBag(int bagSlot, int canisterSlot)
        {
            if (bagSlot < 0 || bagSlot >= Bag.Capacity || Bag[bagSlot].IsEmpty) return EquipResult.EmptySlot;

            string itemId = Bag[bagSlot].ItemId;
            var check = Canisters.CanEquip(canisterSlot, itemId);
            if (check != EquipResult.Success) return check;

            Bag.RemoveAt(bagSlot, 1);
            Canisters.Equip(canisterSlot, itemId, out string replaced);

            if (replaced != null && Bag.Add(replaced, 1) > 0)
            {
                Canisters.Equip(canisterSlot, replaced, out _);
                Bag.Add(itemId, 1);
                return EquipResult.BagFull;
            }
            return EquipResult.Success;
        }

        public EquipResult UnequipCanisterToBag(int canisterSlot)
        {
            string id = Canisters.Get(canisterSlot);
            if (id == null) return EquipResult.EmptySlot;
            if (!Bag.CanAdd(id, 1)) return EquipResult.BagFull;

            Canisters.Unequip(canisterSlot, out _);
            Bag.Add(id, 1);
            return EquipResult.Success;
        }

        public EquipResult UnequipCanisterToStash(int canisterSlot)
        {
            if (!StashAccess) return EquipResult.NoStashAccess;
            string id = Canisters.Get(canisterSlot);
            if (id == null) return EquipResult.EmptySlot;
            if (!Stash.CanAdd(id, 1)) return EquipResult.StashFull;

            Canisters.Unequip(canisterSlot, out _);
            Stash.Add(id, 1);
            return EquipResult.Success;
        }

        /// <summary>Moves a whole stack from the bag to the stash. Quest items stay in the bag (quests count the bag).</summary>
        public bool DepositToStash(int bagSlot)
        {
            if (!StashAccess || bagSlot < 0 || bagSlot >= Bag.Capacity || Bag[bagSlot].IsEmpty) return false;
            ItemDefinition def;
            if (_db.TryGet(Bag[bagSlot].ItemId, out def) && def.Category == ItemCategory.Quest) return false;
            return MoveStack(Bag, bagSlot, Stash);
        }

        public bool WithdrawFromStash(int stashSlot)
        {
            if (!StashAccess || stashSlot < 0 || stashSlot >= Stash.Capacity || Stash[stashSlot].IsEmpty) return false;
            return MoveStack(Stash, stashSlot, Bag);
        }

        static bool MoveStack(ItemContainer from, int slot, ItemContainer to)
        {
            string id = from[slot].ItemId;
            int qty = from[slot].Quantity;
            if (!to.CanAdd(id, qty)) return false;
            from.RemoveAt(slot, qty);
            to.Add(id, qty);
            return true;
        }

        /// <summary>For loading saves: empties the stash.</summary>
        public void ClearStash()
        {
            for (int i = 0; i < Stash.Capacity; i++)
                if (!Stash[i].IsEmpty) Stash.RemoveAt(i, Stash[i].Quantity);
        }
    }
}
