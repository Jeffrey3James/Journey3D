using System;
using System.Collections.Generic;
using Game.Core;
using InventorySystem;

namespace Game.WeaponBridge
{
    /// <summary>
    /// Feeds worn armor into a StatSheet, so "Def" on a helm actually lowers the damage the wearer takes
    /// (DefenseModifier reads StatId.Defense). Keeps itself current: equip, swap or take off armor and the sheet follows.
    /// The main hand is skipped, because weapon bonuses already come through the weapon system.
    ///
    /// Make one for the player's combatant and Dispose it when that player goes away (the equipment belongs to the engine
    /// and outlives scenes, so a link that is never disposed keeps listening).
    /// </summary>
    public sealed class ArmorStatLink : IDisposable, IStatSource
    {
        public string StatSourceName { get { return "Gear"; } }

        // Item bonus key -> the stat it feeds. Add a line here to give armor a new kind of bonus.
        static readonly Dictionary<string, StatId> Keys = new Dictionary<string, StatId>
        {
            { "Def", StatId.Defense }, { "Atk", StatId.Attack }, { "Speed", StatId.Speed },
            { "Crit", StatId.CritChance }, { "CritDmg", StatId.CritDamage },
            { "Block", StatId.Block }, { "Mana", StatId.Mana },
            { "Stamina", StatId.Stamina }
        };

        readonly Equipment equipment;
        readonly ItemDatabase db;
        readonly StatSheet stats;
        bool disposed;

        public ArmorStatLink(Equipment equipment, ItemDatabase db, StatSheet stats)
        {
            if (equipment == null) throw new ArgumentNullException("equipment");
            if (db == null) throw new ArgumentNullException("db");
            if (stats == null) throw new ArgumentNullException("stats");
            this.equipment = equipment;
            this.db = db;
            this.stats = stats;
            equipment.Changed += OnChanged;
            Refresh();   // catches up with anything already worn (a loaded save, a scene reload)
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            equipment.Changed -= OnChanged;
            stats.RemoveModifiers(this);
        }

        void OnChanged(ArmorSlot slot, string before, string after) { Refresh(); }

        /// <summary>Rebuilds the armor part of the stat sheet from what is worn right now.</summary>
        public void Refresh()
        {
            stats.RemoveModifiers(this);
            foreach (var worn in equipment.Worn)
            {
                if (worn.Key == ArmorSlot.MainHand) continue;
                ItemDefinition def;
                if (!db.TryGet(worn.Value, out def)) continue;
                foreach (var bonus in def.StatBonuses)
                {
                    StatId stat;
                    if (Keys.TryGetValue(bonus.Key, out stat)) stats.AddModifier(this, stat, bonus.Value);
                }
            }
        }
    }
}
