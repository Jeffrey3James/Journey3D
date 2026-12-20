using System.Collections.Generic;
using InventorySystem;

namespace GameCore.Ui
{
    /// <summary>One line in the shop's Buy or Sell list.</summary>
    public sealed class ShopRow
    {
        public string Id;
        public string Name;
        public int Price;          // gold for one
        public int Stock;         // Buy rows: how many the shop has. Sell rows: how many the player has.
        public bool Unlimited;    // Buy rows only
        public bool Affordable;   // Buy rows only
    }

    /// <summary>
    /// The shop screen: what the open shop sells and what it will buy from the bag. No UI code in here.
    /// Read BuyList() / SellList(), call Buy() / Sell(), redraw when Changed fires.
    /// </summary>
    public sealed class ShopScreenModel : UiModel
    {
        readonly GameEngine e;
        public string Message { get; private set; }

        public ShopScreenModel(GameEngine engine) : base(UiPanelIds.Shop) { e = engine; }

        public string Title { get { return e.ActiveShop != null ? e.ActiveShop.Name : "Shop"; } }
        public int Gold { get { return e.Inventory.Gold; } }

        public List<ShopRow> BuyList()
        {
            var list = new List<ShopRow>();
            var shop = e.ActiveShop;
            if (shop == null) return list;
            foreach (var id in new List<string>(shop.StockIds))     // copy: buying changes the stock
            {
                var def = e.ItemDb.Get(id);
                int price = shop.GetBuyPrice(id);
                int stock = shop.GetStock(id);
                list.Add(new ShopRow
                {
                    Id = id,
                    Name = def != null ? def.Name : id,
                    Price = price,
                    Stock = stock,
                    Unlimited = stock == int.MaxValue,
                    Affordable = e.Inventory.Gold >= price
                });
            }
            return list;
        }

        public List<ShopRow> SellList()
        {
            var list = new List<ShopRow>();
            var shop = e.ActiveShop;
            if (shop == null) return list;
            foreach (var kv in e.Facts.Items)
            {
                if (kv.Value <= 0 || !shop.WillBuy(kv.Key.Id)) continue;
                list.Add(new ShopRow { Id = kv.Key.Id, Name = kv.Key.Name, Price = shop.GetSellPrice(kv.Key.Id), Stock = kv.Value });
            }
            return list;
        }

        public void Buy(string itemId) { Finish(e.Buy(itemId, 1)); }
        public void Sell(string itemId) { Finish(e.Sell(itemId, 1)); }

        void Finish(TradeResult result)
        {
            switch (result)
            {
                case TradeResult.Success: Message = null; break;
                case TradeResult.NotEnoughGold: Message = "Not enough gold."; break;
                case TradeResult.BagFull: Message = "Your bag is full."; break;
                case TradeResult.OutOfStock: Message = "Sold out."; break;
                case TradeResult.MarketWontBuy: Message = "They won't buy that."; break;
                case TradeResult.NotEnoughItems: Message = "You don't have that."; break;
                default: Message = "That didn't work."; break;
            }
            Raise();
        }

        // The shop closes when the engine says so (an Esc elsewhere, a conversation starting).
        public override void Update() { if (e.ActiveShop == null) RequestClose(); }

        protected override void OnClosed() { e.CloseShop(); }
    }
}
