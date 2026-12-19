using System;
using System.Collections.Generic;
using CraftingSystem;
using InventorySystem;

namespace GameCore.Ui
{
    public sealed class CraftSlotView
    {
        public int Index;
        public string ItemId;      // null = empty
        public string Name;
        public int Quantity;
        public string Hint;        // faint label on an empty slot ("catalyst")
    }

    public sealed class CraftInventoryRow
    {
        public string ItemId;
        public string Name;
        public int Available;      // what can still be used right now
    }

    /// <summary>
    /// The crafting screen, for every kind of table. It picks the table's definition (layout, slots, rules), builds its
    /// session, and exposes snapshots and commands. No UI code in here; a backend draws it.
    /// </summary>
    public sealed class CraftScreenModel : UiModel
    {
        readonly GameEngine e;
        public CraftStationDef Station { get; private set; }
        public CraftSession Session { get; private set; }
        public string Message { get; private set; }

        /// <summary>Only live numbers changed (a cook timer). The screen updates gauges instead of rebuilding.</summary>
        public event Action Live;

        /// <param name="stationId">The table in the world (an interactable id).</param>
        /// <param name="stationType">Which kind of table it is ("stove", "alchemy"...). Unknown or null falls back to the stove, because the Craft panel used to be the stove.</param>
        public CraftScreenModel(GameEngine engine, string stationId, string stationType) : base(UiPanelIds.Craft)
        {
            e = engine;
            var def = engine.Stations.Get(stationType)
                      ?? engine.Stations.Get(stationId)
                      ?? engine.Stations.Get(CraftStationDefaults.Stove);
            if (def == null) throw new InvalidOperationException("No crafting station is registered. See CraftStationDefaults.");
            Station = def;
            Session = def.CreateSession != null ? def.CreateSession(engine, def, stationId) : new CraftSession(engine, def, stationId);
        }

        public string Title { get { return Station.Title; } }
        public string Layout { get { return Station.Layout; } }
        /// <summary>Extra USS files (Resources paths) this table's layout wants, from its definition.</summary>
        public IList<string> Styles { get { return Station.Styles; } }
        public string StationId { get { return Station.Id; } }
        public int SlotCount { get { return Session.SlotCount; } }

        // ------------------------------------------------------------------ snapshots

        public CraftSlotView Slot(int index)
        {
            var v = new CraftSlotView { Index = index, ItemId = Session.ItemAt(index), Quantity = Session.QuantityAt(index), Hint = Session.HintAt(index) };
            if (v.ItemId != null) v.Name = NameOf(v.ItemId);
            return v;
        }

        public CraftOutput Output() { return Session.Preview(); }

        public List<CraftBookEntry> Book() { return Session.Book(); }

        public List<CraftControl> Controls() { return Session.Controls(); }

        /// <summary>The bag, merged by item (a minecraft inventory shows one cell per kind), with how many are free to use.</summary>
        public List<CraftInventoryRow> Inventory()
        {
            var order = new List<string>();
            var seen = new HashSet<string>();
            var bag = e.Inventory.Bag;
            for (int i = 0; i < bag.Capacity; i++)
            {
                if (bag[i].IsEmpty) continue;
                if (seen.Add(bag[i].ItemId)) order.Add(bag[i].ItemId);
            }
            var rows = new List<CraftInventoryRow>();
            foreach (var id in order)
                rows.Add(new CraftInventoryRow { ItemId = id, Name = NameOf(id), Available = Session.AvailableOf(id) });
            return rows;
        }

        public string NameOf(string itemId)
        {
            ItemDefinition def;
            return e.ItemDb.TryGet(itemId, out def) ? def.Name : itemId;
        }

        // ------------------------------------------------------------------ commands

        public void ClickInventory(string itemId) { Say(Session.ClickInventory(itemId)); }
        public void ClickSlot(int slot) { Say(Session.ClickSlot(slot)); }
        public void ClickOutput() { Say(Session.ClickOutput()); }
        public void ClickRecipe(string recipeId)
        {
            var r = e.Recipes.Get(recipeId);
            if (r != null) Say(Session.ClickRecipe(r));
        }
        public void Press(string controlId) { Say(Session.Press(controlId)); }

        // ------------------------------------------------------------------ lifecycle

        protected override void OnOpened()
        {
            Session.Opened();
            Session.Changed += OnSession;
            Session.Ticked += OnTicked;
            e.Inventory.Bag.ItemCountChanged += OnBag;
            e.Toast += OnToast;
        }

        protected override void OnClosed()
        {
            Session.Changed -= OnSession;
            Session.Ticked -= OnTicked;
            e.Inventory.Bag.ItemCountChanged -= OnBag;
            e.Toast -= OnToast;
            Session.Closed();
        }

        public override void Update() { Session.Update(); }

        void OnSession() { Raise(); }
        void OnTicked() { if (Live != null) Live(); }
        void OnBag(string itemId, int count) { Session.Revalidate(); Raise(); }
        void OnToast(string message) { Say(message); }   // the engine explains why something failed ("Your canister is empty.")

        void Say(string message)
        {
            if (message == null) { Raise(); return; }     // nothing to say, but the click may have changed things
            Message = message;
            Raise();
        }
    }
}
