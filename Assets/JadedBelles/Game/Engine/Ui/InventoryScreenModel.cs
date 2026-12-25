using System;
using System.Collections.Generic;
using System.Text;
using InventorySystem;

namespace GameCore.Ui
{
    /// <summary>One line in a bag, stash or worn list.</summary>
    public sealed class ItemRow
    {
        public int Index;            // slot in its container (for worn armor: unused, see ArmorSlot)
        public string Id;
        public string Name;
        public int Quantity;
        public string Category;
        public string Detail;        // "Def +3"
        public bool IsCanister;
        public bool IsArmor;
        public bool IsWeapon;        // a bag item that has weapon data, or the worn main-hand weapon
        public ArmorSlot ArmorSlot;  // only for worn armor and armor in the bag
    }

    /// <summary>One box on the equipment screen, filled or not.</summary>
    public sealed class EquipSlotRow
    {
        public ArmorSlot Slot;
        public string Label;         // "Helmet"
        public string ItemId;        // null when empty
        public string Name;
        public string Detail;
    }

    /// <summary>One canister slot in the loadout.</summary>
    public sealed class CanisterSlotRow
    {
        public int Index;
        public bool Unlocked;
        public string ItemId;        // null when empty
        public string Name;
        public string Detail;
        public bool Active;          // the canister liquid is drawn into and poured from
        public string Contents;      // "empty" or "Clean Water 1/2"
    }

    /// <summary>
    /// The bag screen and the stash screen are the same model: the stash version also shows the stash and lets canisters be swapped.
    /// No UI code in here. Read the snapshots, call the commands, redraw when Changed fires.
    /// </summary>
    public sealed class InventoryScreenModel : UiModel
    {
        readonly GameEngine e;
        public bool AtStash { get; private set; }
        public string Message { get; private set; }

        public InventoryScreenModel(GameEngine engine, bool atStash)
            : base(atStash ? UiPanelIds.Stash : UiPanelIds.Bag)
        {
            e = engine;
            AtStash = atStash;
        }

        public string Title { get { return AtStash ? "Stash" : "Bag"; } }
        public int Gold { get { return e.Inventory.Gold; } }
        public int UnlockedSlots { get { return e.Inventory.Canisters.UnlockedCount; } }
        public int SlotCount { get { return CanisterLoadout.SlotCount; } }

        // ------------------------------------------------------------------ snapshots

        public List<CanisterSlotRow> Slots()
        {
            var list = new List<CanisterSlotRow>();
            var c = e.Inventory.Canisters;
            for (int i = 0; i < CanisterLoadout.SlotCount; i++)
            {
                string id = c.Get(i);
                var row = new CanisterSlotRow { Index = i, Unlocked = c.IsUnlocked(i), ItemId = id };
                if (id != null) { row.Name = NameOf(id); row.Detail = Bonuses(id); row.Contents = e.CanisterContentsText(id); row.Active = i == c.ActiveSlot; }
                list.Add(row);
            }
            return list;
        }

        public List<ItemRow> Bag() { return Rows(e.Inventory.Bag); }

        public List<ItemRow> Stash() { return Rows(e.Inventory.Stash); }

        public List<ItemRow> Worn()
        {
            var list = new List<ItemRow>();
            foreach (ArmorSlot slot in InventorySystem.Equipment.Slots)
            {
                string id = e.Inventory.Equipment.Get(slot);
                if (id == null) continue;
                bool hand = slot == ArmorSlot.MainHand;
                list.Add(new ItemRow { Id = id, Name = NameOf(id), Quantity = 1, Category = hand ? "Weapon" : "Armor", Detail = Bonuses(id), IsArmor = !hand, IsWeapon = hand, ArmorSlot = slot });
            }
            return list;
        }

        /// <summary>Every equipment slot, empty ones included, in Equipment.Slots order.</summary>
        public List<EquipSlotRow> Doll()
        {
            var list = new List<EquipSlotRow>();
            foreach (ArmorSlot slot in InventorySystem.Equipment.Slots)
            {
                string id = e.Inventory.Equipment.Get(slot);
                var row = new EquipSlotRow { Slot = slot, Label = LabelFor(slot), ItemId = id };
                if (id != null) { row.Name = NameOf(id); row.Detail = Bonuses(id); }
                list.Add(row);
            }
            return list;
        }

        /// <summary>The bonuses of everything worn in the armor slots, added up: "Def +8  Atk +1".</summary>
        public string WornTotals()
        {
            var totals = new SortedDictionary<string, float>(StringComparer.Ordinal);
            foreach (var kv in e.Inventory.Equipment.Worn)
            {
                if (kv.Key == ArmorSlot.MainHand) continue;   // weapon numbers come from the weapon system
                var def = e.ItemDb.Get(kv.Value);
                if (def == null) continue;
                foreach (var bonus in def.StatBonuses)
                {
                    float had;
                    totals.TryGetValue(bonus.Key, out had);
                    totals[bonus.Key] = had + bonus.Value;
                }
            }
            var sb = new StringBuilder();
            foreach (var kv in totals)
            {
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(kv.Key).Append(kv.Value >= 0 ? " +" : " ").Append(kv.Value);
            }
            return sb.ToString();
        }

        static string LabelFor(ArmorSlot slot)
        {
            switch (slot)
            {
                case ArmorSlot.Head: return "Helmet";
                case ArmorSlot.Chest: return "Chestplate";
                case ArmorSlot.Feet: return "Boots";
                case ArmorSlot.Ring:
                case ArmorSlot.Ring2: return "Ring";
                case ArmorSlot.MainHand: return "Main Hand";
                case ArmorSlot.OffHand: return "Off Hand";
                default: return slot.ToString();   // Hands, Legs, Necklace
            }
        }

        // ------------------------------------------------------------------ commands

        /// <summary>Makes the canister in a slot the active one. Works anywhere, not just at the stash.</summary>
        public void SelectCanister(int canisterSlot) { e.SelectCanister(canisterSlot); Say(""); }

        public void EquipCanister(int stashSlot, int canisterSlot) { Say(Describe(e.Inventory.EquipCanisterFromStash(stashSlot, canisterSlot))); }

        /// <summary>One click from the bag: the first empty unlocked slot, otherwise the active one.</summary>
        public void EquipCanisterFromBag(int bagSlot)
        {
            var c = e.Inventory.Canisters;
            int target = c.ActiveSlot;
            for (int i = 0; i < CanisterLoadout.SlotCount; i++)
                if (c.IsUnlocked(i) && c.Get(i) == null) { target = i; break; }
            Say(Describe(e.Inventory.EquipCanisterFromBag(bagSlot, target)));
        }

        /// <summary>At the stash it goes to the stash, anywhere else back to the bag.</summary>
        public void UnequipCanister(int canisterSlot)
        {
            Say(Describe(AtStash ? e.Inventory.UnequipCanisterToStash(canisterSlot) : e.Inventory.UnequipCanisterToBag(canisterSlot)));
        }

        public void Deposit(int bagSlot) { Say(e.Inventory.DepositToStash(bagSlot) ? "" : "Can't store that."); }

        public void Withdraw(int stashSlot) { Say(e.Inventory.WithdrawFromStash(stashSlot) ? "" : "No room in the bag."); }

        public void EquipArmor(int bagSlot) { Say(Describe(e.Inventory.EquipFromBag(bagSlot))); }

        public void TakeOff(ArmorSlot slot)
        {
            if (slot == ArmorSlot.MainHand)
            {
                if (e.Gear.Player == null) { Say("No weapon to take off."); return; }
                Say(DescribeWeapon(e.Gear.UnequipToBag(e.Gear.Player)));
                return;
            }
            Say(Describe(e.Inventory.UnequipToBag(slot)));
        }

        /// <summary>Equips the weapon in a bag slot into the main hand. A weapon already held goes back to the bag.</summary>
        public void EquipWeapon(int bagSlot)
        {
            if (bagSlot < 0 || bagSlot >= e.Inventory.Bag.Capacity || e.Inventory.Bag[bagSlot].IsEmpty || e.Gear.Player == null)
            { Say("Can't equip that."); return; }
            var list = e.Gear.InBag(e.Inventory.Bag[bagSlot].ItemId);
            if (list.Count == 0) { Say("That isn't a usable weapon yet."); return; }
            Say(DescribeWeapon(e.Gear.EquipFromBag(e.Gear.Player, list[0])));
        }

        static string DescribeWeapon(global::Game.WeaponBridge.WeaponEquipResult r)
        {
            switch (r)
            {
                case global::Game.WeaponBridge.WeaponEquipResult.Success: return "";
                case global::Game.WeaponBridge.WeaponEquipResult.LevelTooLow: return "You aren't high enough level for that weapon.";
                case global::Game.WeaponBridge.WeaponEquipResult.BagFull: return "No room in the bag.";
                case global::Game.WeaponBridge.WeaponEquipResult.NothingEquipped: return "No weapon to take off.";
                default: return "That can't be equipped.";
            }
        }

        // ------------------------------------------------------------------ lifecycle

        protected override void OnOpened()
        {
            if (AtStash) e.Inventory.StashAccess = true;
            e.Inventory.Bag.SlotChanged += OnSlot;
            e.Inventory.Stash.SlotChanged += OnSlot;
            e.Inventory.Equipment.Changed += OnWorn;
            e.Inventory.Canisters.Changed += OnCanister;
            e.Inventory.Canisters.ActiveChanged += OnActive;
            e.Inventory.Canisters.SlotUnlocked += OnUnlocked;
            e.Inventory.GoldChanged += OnGold;
        }

        protected override void OnClosed()
        {
            e.Inventory.StashAccess = false;
            e.Inventory.Bag.SlotChanged -= OnSlot;
            e.Inventory.Stash.SlotChanged -= OnSlot;
            e.Inventory.Equipment.Changed -= OnWorn;
            e.Inventory.Canisters.Changed -= OnCanister;
            e.Inventory.Canisters.ActiveChanged -= OnActive;
            e.Inventory.Canisters.SlotUnlocked -= OnUnlocked;
            e.Inventory.GoldChanged -= OnGold;
        }

        void OnSlot(int slot) { Raise(); }
        void OnWorn(ArmorSlot slot, string before, string after) { Raise(); }
        void OnCanister(int slot, string before, string after) { Raise(); }
        void OnUnlocked(int slot) { Raise(); }
        void OnActive(int slot) { Raise(); }
        void OnGold(int gold) { Raise(); }

        // ------------------------------------------------------------------ helpers

        void Say(string message) { Message = message ?? ""; Raise(); }

        List<ItemRow> Rows(ItemContainer c)
        {
            var list = new List<ItemRow>();
            for (int i = 0; i < c.Capacity; i++)
            {
                if (c[i].IsEmpty) continue;
                var def = e.ItemDb.Get(c[i].ItemId);
                list.Add(new ItemRow
                {
                    Index = i,
                    Id = c[i].ItemId,
                    Name = def != null ? def.Name : c[i].ItemId,
                    Quantity = c[i].Quantity,
                    Category = def != null ? def.Category.ToString() : "",
                    Detail = Bonuses(c[i].ItemId),
                    IsCanister = def != null && def.Category == ItemCategory.Canister,
                    IsArmor = def != null && def.Category == ItemCategory.Armor,
                    IsWeapon = def != null && def.Category == ItemCategory.Weapon && e.Gear.IsWeaponItem(c[i].ItemId),
                    ArmorSlot = def != null ? def.ArmorSlot : ArmorSlot.None
                });
            }
            return list;
        }

        string NameOf(string id) { var d = e.ItemDb.Get(id); return d != null ? d.Name : id; }

        string Bonuses(string id)
        {
            var d = e.ItemDb.Get(id);
            if (d == null || d.StatBonuses.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var kv in d.StatBonuses)
            {
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(kv.Key).Append(kv.Value >= 0 ? " +" : " ").Append(kv.Value);
            }
            return sb.ToString();
        }

        static string Describe(EquipResult r)
        {
            switch (r)
            {
                case EquipResult.Success: return "";
                case EquipResult.BagFull: return "No room in the bag.";
                case EquipResult.StashFull: return "No room in the stash.";
                case EquipResult.NotArmor: return "That can't be worn.";
                case EquipResult.WrongSlot: return "Wrong slot.";
                case EquipResult.UnknownItem: return "Unknown item.";
                case EquipResult.NotCanister: return "That isn't a canister.";
                case EquipResult.SlotLocked: return "That slot is still locked.";
                case EquipResult.Duplicate: return "You already carry that canister.";
                case EquipResult.NoStashAccess: return "Canisters can only be swapped at your stash.";
                default: return "";
            }
        }
    }
}
