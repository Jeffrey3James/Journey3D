using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    /// <summary>Registry of weapon definitions. Fill it from JSON or code; create instances for loot/shops/saves.</summary>
    public sealed class WeaponDatabase
    {
        private readonly Dictionary<int, WeaponData> _data = new Dictionary<int, WeaponData>();
        private int _nextInstanceId = 1;

        public void Register(WeaponData data)
        {
            if (data == null) throw new ArgumentNullException("data");
            if (_data.ContainsKey(data.Id)) throw new InvalidOperationException("Duplicate weapon id " + data.Id);
            _data[data.Id] = data;
        }

        public bool TryGet(int id, out WeaponData data) { return _data.TryGetValue(id, out data); }
        public IEnumerable<WeaponData> All { get { return _data.Values; } }

        public WeaponInstance Create(int weaponId, int level = 1, WeaponRarity rarity = WeaponRarity.Common)
        {
            WeaponData d;
            if (!_data.TryGetValue(weaponId, out d)) throw new KeyNotFoundException("No weapon with id " + weaponId);
            return new WeaponInstance { InstanceId = _nextInstanceId++, Data = d, Level = Math.Max(1, level), Rarity = rarity };
        }

        /// <summary>Call after loading a save so new instances don't reuse ids.</summary>
        public void SetNextInstanceId(int next) { _nextInstanceId = Math.Max(_nextInstanceId, next); }
    }

    public enum EquipResult { Success, NotInInventory, LevelTooLow }

    public sealed class WeaponInventory
    {
        private readonly List<WeaponInstance> _items = new List<WeaponInstance>();

        public int Capacity = 0;   // 0 = unlimited
        public IList<WeaponInstance> Items { get { return _items; } }

        public event Action<WeaponInstance> Added;
        public event Action<WeaponInstance> Removed;

        public bool Add(WeaponInstance w)
        {
            if (w == null) return false;
            if (Capacity > 0 && _items.Count >= Capacity) return false;
            _items.Add(w);
            if (Added != null) Added(w);
            return true;
        }

        public bool Remove(WeaponInstance w)
        {
            if (!_items.Remove(w)) return false;
            if (Removed != null) Removed(w);
            return true;
        }

        public EquipResult Equip(WeaponInstance w, WeaponController controller)
        {
            if (!_items.Contains(w)) return EquipResult.NotInInventory;
            if (controller.Owner.Level < w.Data.RequiredLevel) return EquipResult.LevelTooLow;
            controller.Equip(w);
            return EquipResult.Success;
        }
    }
}
