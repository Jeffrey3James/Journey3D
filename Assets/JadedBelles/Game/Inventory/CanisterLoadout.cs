using System;
using System.Collections.Generic;

namespace InventorySystem
{
    /// <summary>
    /// The canisters the player is carrying right now: SlotCount slots, each locked until something unlocks it.
    /// Same shape as Equipment: it stores item ids and type-checks them against the item database.
    /// Slots are NOT bag slots, so a full bag can never block (or be blocked by) the loadout.
    /// Swapping goes through PlayerInventory (it needs the stash); this class only knows the rules of a slot.
    /// </summary>
    public sealed class CanisterLoadout
    {
        public const int SlotCount = 3;

        /// <summary>Unlock reward ids. A quest grants one with .Grants(new Unlock(CanisterLoadout.UnlockId(2)), 1).</summary>
        public static string UnlockId(int slot) { return "canister_slot_" + (slot + 1); }

        public static bool TryParseUnlockId(string id, out int slot)
        {
            slot = -1;
            const string prefix = "canister_slot_";
            if (id == null || !id.StartsWith(prefix, StringComparison.Ordinal)) return false;
            int n;
            if (!int.TryParse(id.Substring(prefix.Length), out n)) return false;
            slot = n - 1;
            return slot >= 0 && slot < SlotCount;
        }

        readonly ItemDatabase _db;
        readonly string[] _equipped = new string[SlotCount];
        readonly bool[] _unlocked = new bool[SlotCount];

        /// <summary>slot, previous item id (or null), new item id (or null).</summary>
        public event Action<int, string, string> Changed;
        public event Action<int> SlotUnlocked;
        /// <summary>The slot the player has selected: the canister that liquid is drawn into and poured out of.</summary>
        public event Action<int> ActiveChanged;

        /// <summary>Balance switch: false (default) means the same canister cannot sit in two slots at once.</summary>
        public bool AllowDuplicates { get; set; }

        public CanisterLoadout(ItemDatabase db) { _db = db ?? throw new ArgumentNullException(nameof(db)); }

        /// <summary>The selected slot (0 until the player picks another). The canister in it, if any, is the one in use.</summary>
        public int ActiveSlot { get; private set; }

        /// <summary>Item id of the canister in the selected slot, or null when that slot is empty or locked.</summary>
        public string ActiveItemId { get { return IsUnlocked(ActiveSlot) ? _equipped[ActiveSlot] : null; } }

        /// <summary>Selects a slot. Only an unlocked slot can be selected.</summary>
        public bool SelectSlot(int slot)
        {
            if (!InRange(slot) || !_unlocked[slot]) return false;
            if (slot == ActiveSlot) return true;
            ActiveSlot = slot;
            ActiveChanged?.Invoke(slot);
            return true;
        }

        public int Count { get { return SlotCount; } }
        public bool IsUnlocked(int slot) { return InRange(slot) && _unlocked[slot]; }
        public string Get(int slot) { return InRange(slot) ? _equipped[slot] : null; }

        public int UnlockedCount
        {
            get { int n = 0; for (int i = 0; i < SlotCount; i++) if (_unlocked[i]) n++; return n; }
        }

        public IEnumerable<string> Equipped
        {
            get { for (int i = 0; i < SlotCount; i++) if (_equipped[i] != null) yield return _equipped[i]; }
        }

        /// <summary>Unlocks a slot. False if it was already unlocked or the index is out of range.</summary>
        public bool Unlock(int slot)
        {
            if (!InRange(slot) || _unlocked[slot]) return false;
            _unlocked[slot] = true;
            SlotUnlocked?.Invoke(slot);
            return true;
        }

        public EquipResult CanEquip(int slot, string itemId)
        {
            if (!InRange(slot) || !_unlocked[slot]) return EquipResult.SlotLocked;
            ItemDefinition def;
            if (!_db.TryGet(itemId, out def)) return EquipResult.UnknownItem;
            if (def.Category != ItemCategory.Canister) return EquipResult.NotCanister;
            if (!AllowDuplicates)
                for (int i = 0; i < SlotCount; i++)
                    if (i != slot && _equipped[i] == itemId) return EquipResult.Duplicate;
            return EquipResult.Success;
        }

        /// <summary>'replaced' is whatever was in the slot before (null if it was empty).</summary>
        public EquipResult Equip(int slot, string itemId, out string replaced)
        {
            replaced = null;
            var check = CanEquip(slot, itemId);
            if (check != EquipResult.Success) return check;
            replaced = _equipped[slot];
            _equipped[slot] = itemId;
            Changed?.Invoke(slot, replaced, itemId);
            if (ActiveItemId == null) SelectSlot(slot);   // nothing was active, so the canister you just equipped is
            return EquipResult.Success;
        }

        public bool Unequip(int slot, out string removed)
        {
            removed = null;
            if (!InRange(slot) || _equipped[slot] == null) return false;
            removed = _equipped[slot];
            _equipped[slot] = null;
            Changed?.Invoke(slot, removed, null);
            return true;
        }

        /// <summary>Sum of a stat bonus (e.g. "Def") across every equipped canister.</summary>
        public float GetTotalBonus(string statId)
        {
            float total = 0f;
            for (int i = 0; i < SlotCount; i++)
            {
                ItemDefinition def;
                float v;
                if (_equipped[i] != null && _db.TryGet(_equipped[i], out def) && def.StatBonuses.TryGetValue(statId, out v))
                    total += v;
            }
            return total;
        }

        /// <summary>For loading saves: puts the loadout back exactly as saved. Unknown or invalid ids are dropped.</summary>
        public void Restore(IList<bool> unlocked, IList<string> equipped, int activeSlot = 0)
        {
            for (int i = 0; i < SlotCount; i++) { _equipped[i] = null; _unlocked[i] = false; }
            if (unlocked != null)
                for (int i = 0; i < SlotCount && i < unlocked.Count; i++) _unlocked[i] = unlocked[i];
            if (equipped != null)
                for (int i = 0; i < SlotCount && i < equipped.Count; i++)
                {
                    string id = string.IsNullOrEmpty(equipped[i]) ? null : equipped[i];
                    string replaced;
                    if (id != null) Equip(i, id, out replaced);
                }
            ActiveSlot = InRange(activeSlot) && _unlocked[activeSlot] ? activeSlot : 0;
        }

        static bool InRange(int slot) { return slot >= 0 && slot < SlotCount; }
    }
}
