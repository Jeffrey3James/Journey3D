using System;
using System.Collections.Generic;

namespace InventorySystem
{
    public enum TradeResult
    {
        Success, InvalidQuantity, UnknownItem, OutOfStock, NotEnoughGold,
        BagFull, NotEnoughItems, MarketWontBuy
    }

    /// <summary>A vendor's inventory: finite or infinite stock, markup, and buy-back rules.</summary>
    public sealed class Market
    {
        private sealed class Entry
        {
            public int Quantity;
            public bool Infinite;
            public int? PriceOverride;
        }

        private readonly ItemDatabase _db;
        private readonly Dictionary<string, Entry> _stock = new Dictionary<string, Entry>();

        public string Name { get; set; }
        /// <summary>Player pays BaseValue * BuyMarkup (unless the entry has a price override).</summary>
        public float BuyMarkup { get; set; } = 1.0f;
        /// <summary>Player receives BaseValue * SellRate when selling to this market.</summary>
        public float SellRate { get; set; } = 0.5f;
        /// <summary>Optional filter for what this market will buy from the player. Null = anything with value.</summary>
        public Func<ItemDefinition, bool> BuyFilter { get; set; }
        /// <summary>If true, items sold by the player join this market's stock.</summary>
        public bool RestockFromSales { get; set; } = true;

        public Market(ItemDatabase db, string name = "Market")
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            Name = name;
        }

        public IEnumerable<string> StockIds => _stock.Keys;

        public void AddStock(string itemId, int quantity, int? priceOverride = null)
        {
            if (quantity <= 0 || !_db.Contains(itemId)) return;
            if (_stock.TryGetValue(itemId, out var e) && !e.Infinite) e.Quantity += quantity;
            else if (e == null) _stock[itemId] = new Entry { Quantity = quantity, PriceOverride = priceOverride };
        }

        public void AddInfiniteStock(string itemId, int? priceOverride = null)
        {
            if (!_db.Contains(itemId)) return;
            _stock[itemId] = new Entry { Infinite = true, Quantity = int.MaxValue, PriceOverride = priceOverride };
        }

        public int GetStock(string itemId) => _stock.TryGetValue(itemId, out var e) ? e.Quantity : 0;

        public int GetBuyPrice(string itemId)
        {
            if (!_db.TryGet(itemId, out var def)) return 0;
            if (_stock.TryGetValue(itemId, out var e) && e.PriceOverride.HasValue) return e.PriceOverride.Value;
            int price = (int)Math.Round(def.BaseValue * BuyMarkup, MidpointRounding.AwayFromZero);
            return def.BaseValue > 0 ? Math.Max(1, price) : price;
        }

        public int GetSellPrice(string itemId)
            => _db.TryGet(itemId, out var def) ? (int)Math.Floor(def.BaseValue * SellRate) : 0;

        public bool WillBuy(string itemId)
        {
            if (!_db.TryGet(itemId, out var def)) return false;
            if (def.Locked || def.Category == ItemCategory.Quest || GetSellPrice(itemId) <= 0) return false;
            return BuyFilter == null || BuyFilter(def);
        }

        /// <summary>Player buys from the market.</summary>
        public TradeResult TryBuy(PlayerInventory player, string itemId, int quantity)
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            if (!_stock.TryGetValue(itemId, out var entry)) return TradeResult.UnknownItem;
            if (entry.Quantity < quantity) return TradeResult.OutOfStock;

            long total = (long)GetBuyPrice(itemId) * quantity;
            if (total > player.Gold) return TradeResult.NotEnoughGold;
            if (!player.Bag.CanAdd(itemId, quantity)) return TradeResult.BagFull;

            player.TrySpendGold((int)total);
            player.Bag.Add(itemId, quantity);
            if (!entry.Infinite)
            {
                entry.Quantity -= quantity;
                if (entry.Quantity <= 0) _stock.Remove(itemId);
            }
            return TradeResult.Success;
        }

        /// <summary>Player sells bag items to the market.</summary>
        public TradeResult TrySell(PlayerInventory player, string itemId, int quantity)
        {
            if (quantity <= 0) return TradeResult.InvalidQuantity;
            if (!_db.Contains(itemId)) return TradeResult.UnknownItem;
            if (!WillBuy(itemId)) return TradeResult.MarketWontBuy;
            if (!player.Bag.Has(itemId, quantity)) return TradeResult.NotEnoughItems;

            long total = (long)GetSellPrice(itemId) * quantity;
            player.Bag.Remove(itemId, quantity);
            player.AddGold((int)Math.Min(total, int.MaxValue));
            if (RestockFromSales) AddStock(itemId, quantity);
            return TradeResult.Success;
        }
    }
}
