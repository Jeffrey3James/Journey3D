using System;
using System.Collections.Generic;

namespace GameModel
{
    /// <summary>One line of a loot table: an item, how many (Min..Max), and the chance this line drops at all.</summary>
    public sealed class LootDrop
    {
        public readonly Item Item;
        public readonly int Min;
        public readonly int Max;
        public readonly float Chance;   // 0..1

        public LootDrop(Item item, int min, int max, float chance)
        {
            if (item == null) throw new ArgumentNullException("item");
            Item = item;
            Min = Math.Max(1, min);
            Max = Math.Max(Min, max);
            Chance = chance < 0f ? 0f : (chance > 1f ? 1f : chance);
        }
    }

    /// <summary>
    /// What a creature can drop, declared in code:
    ///   new LootTable().Always(Items.rabbitMeat, 1, 3).Maybe(Items.rabbitFoot, 0.1f);
    /// Each line rolls on its own: first its chance, then a random amount between Min and Max.
    /// Pure C# (no Unity), so it can be tested with a seeded Random.
    /// </summary>
    public sealed class LootTable
    {
        static readonly Random Shared = new Random();

        readonly List<LootDrop> drops = new List<LootDrop>();

        public IList<LootDrop> Drops { get { return drops; } }

        /// <summary>Drops every time, Min to Max of them.</summary>
        public LootTable Always(Item item, int min = 1, int max = 1)
        {
            drops.Add(new LootDrop(item, min, max, 1f));
            return this;
        }

        /// <summary>Drops only some of the time (chance 0..1), then Min to Max of them.</summary>
        public LootTable Maybe(Item item, float chance, int min = 1, int max = 1)
        {
            drops.Add(new LootDrop(item, min, max, chance));
            return this;
        }

        /// <summary>Rolls the whole table once. Pass a seeded Random in tests.</summary>
        public List<KeyValuePair<Item, int>> Roll(Random rng = null)
        {
            if (rng == null) rng = Shared;
            var result = new List<KeyValuePair<Item, int>>();
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                if (d.Chance < 1f && rng.NextDouble() >= d.Chance) continue;
                int amount = d.Min == d.Max ? d.Min : rng.Next(d.Min, d.Max + 1);
                result.Add(new KeyValuePair<Item, int>(d.Item, amount));
            }
            return result;
        }
    }
}
