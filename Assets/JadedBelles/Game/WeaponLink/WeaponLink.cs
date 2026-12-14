using System;
using System.Collections.Generic;
using Game.Weapons;
using InventorySystem;

namespace Game.WeaponBridge
{
    public enum WeaponEquipResult { Success, NotAWeapon, NotInBag, NothingEquipped, LevelTooLow, BagFull }

    [Serializable]
    public sealed class WeaponInstanceSave
    {
        public int InstanceId;
        public int WeaponId;
        public int Level = 1;
        public WeaponRarity Rarity;
        public List<StatBonus> ExtraBonuses = new List<StatBonus>();
    }

    /// <summary>Plain data for saving the weapons the player owns (serialize with whatever you like).</summary>
    [Serializable]
    public sealed class WeaponLinkSave
    {
        public List<WeaponInstanceSave> InBag = new List<WeaponInstanceSave>();
        public bool HasEquipped;                 // a flag, because some serializers turn a null object into an empty one
        public WeaponInstanceSave Equipped;
    }

    /// <summary>
    /// Ties the item bag (InventorySystem) to the weapon system (Game.Weapons).
    ///
    /// The BAG owns "which weapons do I have", so quests, shops and loot only ever see one inventory: a weapon is a
    /// normal item (Category.Weapon, MaxStack 1) and one slot is one weapon. What a bag item cannot carry (level,
    /// rarity, rolled bonuses) lives in a WeaponInstance that this class keeps in step with the bag:
    ///   - an item appears in the bag (quest reward, shop, pickup)  -> a WeaponInstance is created for it
    ///   - an item leaves the bag (sold, spent)                      -> the LEAST valuable instance is dropped
    ///   - equipping moves the instance out of the bag and into the WeaponController, like armor does
    /// Game.Weapons itself still knows nothing about items; WeaponInventory is no longer needed when you use this.
    /// </summary>
    public sealed class WeaponLink
    {
        readonly PlayerInventory inventory;
        readonly ItemDatabase items;
        readonly WeaponDatabase weapons;

        readonly Dictionary<string, int> itemToWeapon = new Dictionary<string, int>();
        readonly Dictionary<int, string> weaponToItem = new Dictionary<int, string>();
        readonly Dictionary<string, List<WeaponInstance>> inBag = new Dictionary<string, List<WeaponInstance>>();
        readonly Dictionary<string, List<WeaponInstance>> incoming = new Dictionary<string, List<WeaponInstance>>();
        bool suppress;   // true while this class moves things in the bag itself, so it doesn't react to its own changes

        /// <summary>The player's controller. Optional: only used by the engine's Save/Load so the equipped weapon is kept.</summary>
        WeaponController player;
        public WeaponController Player
        {
            get { return player; }
            set
            {
                if (player != null) player.WeaponChanged -= OnHeldChanged;
                player = value;
                if (player != null) { player.WeaponChanged += OnHeldChanged; SyncMainHand(player.Weapon); }
            }
        }

        // The controller holds the real weapon; the worn MainHand slot just mirrors it so the bag screen and saves can see it.
        void OnHeldChanged(WeaponInstance old, WeaponInstance now) { SyncMainHand(now); }

        void SyncMainHand(WeaponInstance held)
        {
            string item;
            if (held != null && weaponToItem.TryGetValue(held.Data.Id, out item)) inventory.Equipment.SetMainHand(item);
            else inventory.Equipment.ClearMainHand();
        }

        public WeaponLink(PlayerInventory inventory, ItemDatabase items, WeaponDatabase weapons)
        {
            if (inventory == null) throw new ArgumentNullException("inventory");
            if (items == null) throw new ArgumentNullException("items");
            if (weapons == null) throw new ArgumentNullException("weapons");
            this.inventory = inventory;
            this.items = items;
            this.weapons = weapons;
            inventory.ItemCountChanged += OnBagCount;
        }

        // ------------------------------------------------------------------ setup

        /// <summary>Says "the bag item itemId IS weapon weaponId". Register the item and the weapon data first.</summary>
        public void Map(string itemId, int weaponId)
        {
            ItemDefinition def;
            if (!items.TryGet(itemId, out def))
                throw new ArgumentException("Register the item '" + itemId + "' before mapping it to a weapon.");
            if (def.Category != ItemCategory.Weapon || def.MaxStack != 1)
                throw new ArgumentException("Item '" + itemId + "' must be Category.Weapon with MaxStack 1 (one slot = one weapon).");
            WeaponData data;
            if (!weapons.TryGet(weaponId, out data))
                throw new ArgumentException("No weapon data with id " + weaponId + " (item '" + itemId + "').");
            if (itemToWeapon.ContainsKey(itemId) || weaponToItem.ContainsKey(weaponId))
                throw new InvalidOperationException("Item '" + itemId + "' or weapon " + weaponId + " is already mapped.");

            itemToWeapon[itemId] = weaponId;
            weaponToItem[weaponId] = itemId;
            Reconcile(itemId, inventory.Bag.CountOf(itemId));   // copies already in the bag get their instances now
        }

        public bool IsWeaponItem(string itemId) { return itemId != null && itemToWeapon.ContainsKey(itemId); }

        /// <summary>The bag item id for a weapon, or null if that weapon has no item.</summary>
        public string ItemIdFor(int weaponId)
        {
            string id;
            return weaponToItem.TryGetValue(weaponId, out id) ? id : null;
        }

        // ------------------------------------------------------------------ what the player owns

        /// <summary>The weapon instances in the bag for one item id (a copy: safe to loop over while changing the bag).</summary>
        public IList<WeaponInstance> InBag(string itemId)
        {
            List<WeaponInstance> list;
            return inBag.TryGetValue(itemId, out list) ? new List<WeaponInstance>(list) : new List<WeaponInstance>();
        }

        public IEnumerable<WeaponInstance> AllInBag
        {
            get
            {
                var all = new List<WeaponInstance>();
                foreach (var kv in inBag) all.AddRange(kv.Value);
                return all;
            }
        }

        /// <summary>Puts a specific instance (a loot roll, say) into the bag. False if it has no item or the bag is full.</summary>
        public bool TryAdd(WeaponInstance weapon)
        {
            if (weapon == null) return false;
            string item;
            if (!weaponToItem.TryGetValue(weapon.Data.Id, out item)) return false;

            var queue = ListFor(incoming, item);
            queue.Add(weapon);                                   // picked up by OnBagCount for this exact slot
            if (inventory.Bag.Add(item, 1) > 0)
            {
                queue.Remove(weapon);
                return false;
            }
            return true;
        }

        /// <summary>Creates a weapon and puts it in the bag. Null if the bag is full.</summary>
        public WeaponInstance Give(int weaponId, int level = 1, WeaponRarity rarity = WeaponRarity.Common)
        {
            var w = weapons.Create(weaponId, level, rarity);
            return TryAdd(w) ? w : null;
        }

        // ------------------------------------------------------------------ equipping

        /// <summary>Moves one bag weapon into the controller. A weapon already held goes back into the bag.</summary>
        public WeaponEquipResult EquipFromBag(WeaponController controller, WeaponInstance weapon)
        {
            if (controller == null) throw new ArgumentNullException("controller");
            if (weapon == null) return WeaponEquipResult.NotInBag;

            string item;
            if (!weaponToItem.TryGetValue(weapon.Data.Id, out item)) return WeaponEquipResult.NotAWeapon;
            var list = ListFor(inBag, item);
            if (!list.Contains(weapon)) return WeaponEquipResult.NotInBag;
            if (controller.Owner.Level < weapon.Data.RequiredLevel) return WeaponEquipResult.LevelTooLow;

            // A weapon the game equipped by hand (not from the bag) has no item and is simply replaced.
            var old = controller.Weapon;
            string oldItem = null;
            if (old != null) weaponToItem.TryGetValue(old.Data.Id, out oldItem);

            suppress = true;
            try
            {
                if (!inventory.Bag.Remove(item, 1)) return WeaponEquipResult.NotInBag;
                list.Remove(weapon);

                if (oldItem != null)
                {
                    if (inventory.Bag.Add(oldItem, 1) > 0)
                    {
                        inventory.Bag.Add(item, 1);              // no room for the old one: undo everything
                        list.Add(weapon);
                        return WeaponEquipResult.BagFull;
                    }
                    ListFor(inBag, oldItem).Add(old);
                }
            }
            finally { suppress = false; }

            controller.Equip(weapon);
            return WeaponEquipResult.Success;
        }

        /// <summary>Takes the held weapon off and puts it back in the bag.</summary>
        public WeaponEquipResult UnequipToBag(WeaponController controller)
        {
            if (controller == null) throw new ArgumentNullException("controller");
            var old = controller.Weapon;
            if (old == null) return WeaponEquipResult.NothingEquipped;

            string item;
            if (!weaponToItem.TryGetValue(old.Data.Id, out item)) return WeaponEquipResult.NotAWeapon;
            if (!inventory.Bag.CanAdd(item, 1)) return WeaponEquipResult.BagFull;

            suppress = true;
            try
            {
                inventory.Bag.Add(item, 1);
                ListFor(inBag, item).Add(old);
            }
            finally { suppress = false; }

            controller.Unequip();
            return WeaponEquipResult.Success;
        }

        // ------------------------------------------------------------------ save / load

        public WeaponLinkSave Save(WeaponController controller = null)
        {
            var s = new WeaponLinkSave();
            foreach (var kv in inBag)
                for (int i = 0; i < kv.Value.Count; i++) s.InBag.Add(ToSave(kv.Value[i]));
            if (controller != null && controller.Weapon != null)
            {
                s.HasEquipped = true;
                s.Equipped = ToSave(controller.Weapon);
            }
            return s;
        }

        /// <summary>
        /// Call AFTER the bag has been refilled from the save (the engine does this). The bag already holds the right number
        /// of weapon items, so this swaps the default instances made for them for the saved ones.
        /// </summary>
        public void Load(WeaponLinkSave save, WeaponController controller = null)
        {
            if (save == null) return;
            int maxId = 0;

            var restored = new Dictionary<string, List<WeaponInstance>>();
            for (int i = 0; i < save.InBag.Count; i++)
            {
                var w = FromSave(save.InBag[i]);
                if (w == null) continue;
                maxId = Math.Max(maxId, w.InstanceId);
                string item;
                if (!weaponToItem.TryGetValue(w.Data.Id, out item)) continue;
                ListFor(restored, item).Add(w);
            }

            incoming.Clear();
            foreach (var item in new List<string>(itemToWeapon.Keys))
            {
                int have = inventory.Bag.CountOf(item);
                var list = ListFor(inBag, item);
                list.Clear();
                List<WeaponInstance> saved;
                if (restored.TryGetValue(item, out saved))
                    for (int i = 0; i < saved.Count && list.Count < have; i++) list.Add(saved[i]);
                Reconcile(item, have);                           // any copy the save had no data for gets a default instance
            }

            if (controller != null)
            {
                controller.Unequip();
                if (save.HasEquipped)
                {
                    var w = FromSave(save.Equipped);
                    if (w != null)
                    {
                        maxId = Math.Max(maxId, w.InstanceId);
                        controller.Equip(w);
                    }
                }
            }

            weapons.SetNextInstanceId(maxId + 1);
        }

        // ------------------------------------------------------------------ internals

        void OnBagCount(string itemId, int total)
        {
            if (suppress || !itemToWeapon.ContainsKey(itemId)) return;
            Reconcile(itemId, total);
        }

        /// <summary>Makes the number of instances for an item equal the number of copies in the bag.</summary>
        void Reconcile(string itemId, int total)
        {
            var list = ListFor(inBag, itemId);
            var queue = ListFor(incoming, itemId);

            while (list.Count < total)
            {
                WeaponInstance w;
                if (queue.Count > 0) { w = queue[0]; queue.RemoveAt(0); }
                else w = weapons.Create(itemToWeapon[itemId]);
                list.Add(w);
            }
            while (list.Count > total && list.Count > 0) list.RemoveAt(LeastValuable(list));
        }

        static int LeastValuable(List<WeaponInstance> list)
        {
            int best = 0;
            for (int i = 1; i < list.Count; i++)
            {
                var a = list[i];
                var b = list[best];
                if (a.Rarity < b.Rarity || (a.Rarity == b.Rarity && a.Level < b.Level)) best = i;
            }
            return best;
        }

        static List<WeaponInstance> ListFor(Dictionary<string, List<WeaponInstance>> map, string key)
        {
            List<WeaponInstance> list;
            if (!map.TryGetValue(key, out list)) { list = new List<WeaponInstance>(); map[key] = list; }
            return list;
        }

        static WeaponInstanceSave ToSave(WeaponInstance w)
        {
            var s = new WeaponInstanceSave { InstanceId = w.InstanceId, WeaponId = w.Data.Id, Level = w.Level, Rarity = w.Rarity };
            for (int i = 0; i < w.ExtraBonuses.Count; i++)
                s.ExtraBonuses.Add(new StatBonus { Stat = w.ExtraBonuses[i].Stat, Flat = w.ExtraBonuses[i].Flat, Percent = w.ExtraBonuses[i].Percent });
            return s;
        }

        WeaponInstance FromSave(WeaponInstanceSave s)
        {
            if (s == null) return null;
            WeaponData data;
            if (!weapons.TryGet(s.WeaponId, out data)) return null;   // weapon was removed from the game since the save
            var w = weapons.Create(s.WeaponId, s.Level, s.Rarity);
            w.InstanceId = s.InstanceId;
            for (int i = 0; i < s.ExtraBonuses.Count; i++)
                w.ExtraBonuses.Add(new StatBonus { Stat = s.ExtraBonuses[i].Stat, Flat = s.ExtraBonuses[i].Flat, Percent = s.ExtraBonuses[i].Percent });
            return w;
        }
    }
}
