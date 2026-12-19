using System;
using System.Collections.Generic;
using System.Text;
using CraftingSystem;
using GameModel;
using InventorySystem;
using Quests;
using CK = CraftingSystem.Cooking.Kitchen;

namespace GameCore.Ui
{
    public enum CraftPlaceResult { Placed, UnknownItem, NoneLeft, NoRoom, NotAccepted }
    public enum CraftFillResult { Filled, Partial, NoRoom }
    public enum CraftTakeResult { Crafted, NothingToMake, CantCraftNow }
    public enum CraftBookState { Ready, Missing, Locked, Info }

    /// <summary>What the output slot shows.</summary>
    public sealed class CraftOutput
    {
        public bool HasItem;       // false = the slots make nothing
        public bool Ready;         // can be taken right now
        public string Name;
        public string Reason;      // shown on hover when it is not ready (or a hint when it is)
        public string Detail;      // what is worth knowing about the result: its stats, what it replaces. One line per \n. A layout shows it in an element named output-detail.
        public string RecipeId;
        public List<KeyValuePair<string, int>> Gives = new List<KeyValuePair<string, int>>();   // item id, amount
    }

    /// <summary>A recipe line in the book on the left.</summary>
    public sealed class CraftBookEntry
    {
        public RecipeBase Recipe;
        public CraftBookState State;
        public string Detail;      // "2 Flour, 1 Herb"
        public string Summary;     // what it makes, in a few words ("Head  Def +1"); empty when there is nothing to say
    }

    /// <summary>
    /// Something a table offers besides its slots: a button (Pour, Light, Clear) or a gauge (cook progress) or a text line.
    /// The layout shows it by naming an element ctl-&lt;Id&gt;. A layout without that element simply doesn't show it.
    /// </summary>
    public sealed class CraftControl
    {
        public string Id;
        public string Label;       // button caption
        public string Text;        // a line of text (liquid contents) or a gauge caption
        public float Value = -1f;  // 0..1 for a gauge, -1 = not a gauge
        public bool Enabled = true;
        public bool Active;        // a toggle that is currently on (the stove is lit)
    }

    /// <summary>
    /// The state of one crafting screen: what is in which slot, and what that makes.
    ///
    /// This base class is the shapeless GRID: items placed in slots are only CLAIMS on the bag (nothing leaves the bag
    /// until the output is taken, so closing the screen can never lose anything and quest counts that watch the bag
    /// are never disturbed), and the placed items must equal a recipe's needs exactly. Taking the output goes through
    /// GameEngine.Craft, so quest gating, quest events and bag overflow behave exactly as before.
    ///
    /// A table with different rules (the stove) subclasses this and overrides what differs. The screen and the UI
    /// only ever talk to this class, so a new kind of table is a subclass plus a layout, and nothing else changes.
    /// </summary>
    public class CraftSession
    {
        /// <summary>Controls that pick a recipe-book category are named this + the category id ("cat-head"). See CraftCategoryDef.</summary>
        public const string CategoryControlPrefix = "cat-";

        protected readonly GameEngine e;
        readonly string[] ids;
        readonly int[] counts;
        bool quiet;
        string category;

        public CraftStationDef Def { get; private set; }
        /// <summary>The table in the world this screen is about (an interactable id).</summary>
        public string StationId { get; private set; }

        /// <summary>The structure changed: the screen redraws everything.</summary>
        public event Action Changed;
        /// <summary>Only live numbers changed (a timer): the screen updates its gauges.</summary>
        public event Action Ticked;

        public CraftSession(GameEngine engine, CraftStationDef def, string stationId)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            if (def == null) throw new ArgumentNullException("def");
            e = engine;
            Def = def;
            StationId = string.IsNullOrEmpty(stationId) ? def.Id : stationId;
            ids = new string[def.Slots.Count];
            counts = new int[def.Slots.Count];
            category = def.Categories.Count > 0 ? def.Categories[0].Id : null;
        }

        // ------------------------------------------------------------------ lifecycle

        public virtual void Opened() { }
        public virtual void Closed() { ClearAllQuietly(); }
        public virtual void Update() { }
        /// <summary>True while the screen needs Update calls (a timer is running).</summary>
        public virtual bool IsLive { get { return false; } }

        // ------------------------------------------------------------------ what the slots hold

        public virtual int SlotCount { get { return ids.Length; } }
        public virtual string ItemAt(int slot) { return InRange(slot) ? ids[slot] : null; }
        public virtual int QuantityAt(int slot) { return InRange(slot) ? counts[slot] : 0; }
        public string HintAt(int slot) { return slot >= 0 && slot < Def.Slots.Count ? Def.Slots[slot].Name : null; }
        public bool IsEmpty { get { for (int i = 0; i < SlotCount; i++) if (ItemAt(i) != null) return false; return true; } }

        /// <summary>How many of this item are placed in slots.</summary>
        public int Placed(string itemId)
        {
            int n = 0;
            for (int i = 0; i < ids.Length; i++) if (ids[i] == itemId) n += counts[i];
            return n;
        }

        /// <summary>How many of this item the bag has that are not already placed.</summary>
        public int Free(string itemId) { return e.Inventory.Bag.CountOf(itemId) - Placed(itemId); }

        /// <summary>The number shown on an inventory slot.</summary>
        public virtual int AvailableOf(string itemId) { return Free(itemId); }

        // ------------------------------------------------------------------ clicks (each returns a message for the player, or null)

        /// <summary>The player clicked an item in their inventory.</summary>
        public virtual string ClickInventory(string itemId)
        {
            switch (Place(itemId))
            {
                case CraftPlaceResult.Placed: return null;
                case CraftPlaceResult.NoneLeft: return "You have no more of those.";
                case CraftPlaceResult.NoRoom: return "There is no free slot for that.";
                case CraftPlaceResult.NotAccepted: return "That doesn't go in this table.";
                default: return "Unknown item.";
            }
        }

        public virtual string ClickSlot(int slot) { ClearSlot(slot); return null; }

        public virtual string ClickOutput()
        {
            string name = Preview().Name;
            switch (Take())
            {
                case CraftTakeResult.Crafted: return "Made " + name + ".";
                case CraftTakeResult.CantCraftNow: return "You can't make that right now.";
                default: return null;
            }
        }

        public virtual string ClickRecipe(RecipeBase recipe)
        {
            List<string> missing;
            switch (Fill(recipe, out missing))
            {
                case CraftFillResult.NoRoom: return "That needs more slots than this table has.";
                case CraftFillResult.Partial: return "Missing: " + NameList(missing) + ".";
                default: return null;
            }
        }

        public virtual List<CraftControl> Controls()
        {
            var list = new List<CraftControl>();
            foreach (var c in Def.Categories)
                list.Add(new CraftControl { Id = CategoryControlPrefix + c.Id, Label = c.Label, Active = c.Id == category });
            list.Add(new CraftControl { Id = "clear", Label = "Clear", Enabled = !IsEmpty });
            return list;
        }

        public virtual string Press(string controlId)
        {
            if (controlId == "clear") ClearAll();
            else if (controlId != null && controlId.StartsWith(CategoryControlPrefix, StringComparison.Ordinal))
                SelectCategory(controlId.Substring(CategoryControlPrefix.Length));
            return null;
        }

        // ------------------------------------------------------------------ recipe book categories

        /// <summary>The id of the category the book is showing, or null when the table has none.</summary>
        public string Category { get { return category; } }

        /// <summary>Shows only this category's recipes in the book. False (and nothing changes) when the table has no such category.
        /// The category only filters the BOOK: whatever the slots hold still makes its recipe, even one the book is hiding.</summary>
        public bool SelectCategory(string id)
        {
            foreach (var c in Def.Categories)
            {
                if (c.Id != id) continue;
                if (category != id) { category = id; Raise(); }
                return true;
            }
            return false;
        }

        bool InCategory(RecipeBase r)
        {
            if (category == null) return true;
            foreach (var c in Def.Categories)
                if (c.Id == category) return c.Includes == null || c.Includes(e, r);
            return true;
        }

        // ------------------------------------------------------------------ placing (grid rules)

        /// <summary>Claims one unit of an item: stacks onto a slot that already holds it, else the first free slot that accepts it.</summary>
        public CraftPlaceResult Place(string itemId)
        {
            ItemDefinition def;
            if (!e.ItemDb.TryGet(itemId, out def)) return CraftPlaceResult.UnknownItem;
            if (Free(itemId) < 1) return CraftPlaceResult.NoneLeft;

            bool anyAccepts = false;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!Accepts(i, def)) continue;
                anyAccepts = true;
                if (ids[i] == itemId && counts[i] < Def.Slots[i].MaxQuantity) { counts[i]++; Raise(); return CraftPlaceResult.Placed; }
            }
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] != null || !Accepts(i, def)) continue;
                ids[i] = itemId; counts[i] = 1;
                Raise();
                return CraftPlaceResult.Placed;
            }
            return anyAccepts ? CraftPlaceResult.NoRoom : CraftPlaceResult.NotAccepted;
        }

        public void ClearSlot(int slot)
        {
            if (!InRange(slot) || ids[slot] == null) return;
            ids[slot] = null; counts[slot] = 0;
            Raise();
        }

        public void ClearAll()
        {
            bool any = false;
            for (int i = 0; i < ids.Length; i++) if (ids[i] != null) { ids[i] = null; counts[i] = 0; any = true; }
            if (any) Raise();
        }

        /// <summary>The recipe book click: empties the slots and places what the recipe needs, as far as the bag allows.</summary>
        public CraftFillResult Fill(RecipeBase recipe, out List<string> missing)
        {
            missing = new List<string>();
            ClearAllQuietly();
            var result = CraftFillResult.Filled;

            foreach (var need in recipe.NeedIds)
            {
                for (int n = 0; n < need.Value; n++)
                {
                    var r = PlaceQuietly(need.Key);
                    if (r == CraftPlaceResult.Placed) continue;
                    if (r == CraftPlaceResult.NoneLeft)
                    {
                        if (!missing.Contains(need.Key)) missing.Add(need.Key);
                        result = CraftFillResult.Partial;
                        break;
                    }
                    ClearAllQuietly();
                    Raise();
                    return CraftFillResult.NoRoom;
                }
            }
            Raise();
            return result;
        }

        /// <summary>Drops claims the bag can no longer cover (something was spent or sold while the screen was open).</summary>
        public void Revalidate()
        {
            bool changed = false;
            var seen = new HashSet<string>();
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                if (id == null || !seen.Add(id)) continue;
                int excess = Placed(id) - e.Inventory.Bag.CountOf(id);
                for (int s = ids.Length - 1; s >= 0 && excess > 0; s--)
                {
                    if (ids[s] != id) continue;
                    int cut = Math.Min(counts[s], excess);
                    counts[s] -= cut; excess -= cut; changed = true;
                    if (counts[s] <= 0) { ids[s] = null; counts[s] = 0; }
                }
            }
            if (changed) Raise();
        }

        // ------------------------------------------------------------------ matching and crafting (grid rules)

        /// <summary>The recipes this table can show. The grid shows plain recipes only: anything that needs a pot or liquid belongs to the stove.</summary>
        public virtual List<RecipeBase> RecipesHere()
        {
            var list = new List<RecipeBase>();
            foreach (var r in e.Recipes.ForStation(Def.RecipeStation))
                if (r.LiquidNeeds.Count == 0 && !(r is CK.CookedRecipe)) list.Add(r);
            return list;
        }

        public Dictionary<string, int> Totals()
        {
            var totals = new Dictionary<string, int>();
            for (int i = 0; i < ids.Length; i++)
            {
                if (ids[i] == null) continue;
                int have;
                totals.TryGetValue(ids[i], out have);
                totals[ids[i]] = have + counts[i];
            }
            return totals;
        }

        /// <summary>The recipe the slots make right now, or null.</summary>
        public RecipeBase Match()
        {
            var totals = Totals();
            if (totals.Count == 0) return null;
            foreach (var r in RecipesHere()) if (Matches(r, totals)) return r;
            return null;
        }

        /// <summary>Shapeless: the placed totals must equal the recipe's needs exactly.</summary>
        protected virtual bool Matches(RecipeBase recipe, Dictionary<string, int> totals)
        {
            var needs = recipe.NeedIds;
            if (needs.Count != totals.Count) return false;
            foreach (var kv in needs)
            {
                int n;
                if (!totals.TryGetValue(kv.Key, out n) || n != kv.Value) return false;
            }
            return true;
        }

        public virtual CraftOutput Preview()
        {
            var o = new CraftOutput();
            var r = Match();
            if (r == null) return o;

            o.HasItem = true;
            o.RecipeId = r.Id;
            o.Name = r.Name;
            foreach (var g in r.Gives) o.Gives.Add(new KeyValuePair<string, int>(g.Key.Id, g.Value));
            o.Ready = e.CanCraft(r.Id);
            if (!o.Ready) o.Reason = QuestBlocked(r) ? "Not available yet." : "You don't have enough.";
            o.Detail = DescribeResult(r);
            return o;
        }

        /// <summary>
        /// What is worth knowing about what a recipe makes, shown under the output: the stats of each item it gives and,
        /// for armor, what the player is wearing in that slot now. Override to say something else (a potion's effect).
        /// </summary>
        protected virtual string DescribeResult(RecipeBase recipe)
        {
            var sb = new StringBuilder();
            foreach (var g in recipe.Gives)
            {
                ItemDefinition def;
                if (!e.ItemDb.TryGet(g.Key.Id, out def)) continue;
                AppendLine(sb, CraftItemText.Bonuses(def));
                AppendLine(sb, CraftItemText.WornNow(e, def));
            }
            return sb.ToString();
        }

        /// <summary>The few words under a recipe's name in the book. Override like DescribeResult.</summary>
        protected virtual string SummarizeResult(RecipeBase recipe)
        {
            var sb = new StringBuilder();
            foreach (var g in recipe.Gives)
            {
                ItemDefinition def;
                if (e.ItemDb.TryGet(g.Key.Id, out def)) AppendLine(sb, CraftItemText.Summary(def));
            }
            return sb.ToString();
        }

        static void AppendLine(StringBuilder sb, string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(line);
        }

        /// <summary>Makes the recipe the slots show, once, through the engine.</summary>
        public CraftTakeResult Take()
        {
            var r = Match();
            if (r == null) return CraftTakeResult.NothingToMake;
            if (!e.Craft(r.Id)) return CraftTakeResult.CantCraftNow;
            Revalidate();
            Raise();
            return CraftTakeResult.Crafted;
        }

        // ------------------------------------------------------------------ the recipe book

        public virtual List<CraftBookEntry> Book()
        {
            var list = new List<CraftBookEntry>();
            foreach (var r in RecipesHere())
            {
                if (!InCategory(r)) continue;
                var entry = new CraftBookEntry { Recipe = r, Detail = NeedsText(r), Summary = SummarizeResult(r) };
                if (QuestBlocked(r)) entry.State = CraftBookState.Locked;
                else entry.State = e.CanCraft(r.Id) ? CraftBookState.Ready : CraftBookState.Missing;
                list.Add(entry);
            }
            return list;
        }

        // ------------------------------------------------------------------ helpers for subclasses

        protected bool QuestBlocked(RecipeBase r)
        {
            if (string.IsNullOrEmpty(r.QuestNodeId)) return false;
            var n = e.Quests.Get(r.QuestNodeId);
            return n == null || (n.State != NodeState.Active && n.State != NodeState.Available);
        }

        protected string NameOf(string itemId)
        {
            ItemDefinition def;
            return e.ItemDb.TryGet(itemId, out def) ? def.Name : itemId;
        }

        protected string NameList(List<string> itemIds)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < itemIds.Count; i++) { if (i > 0) sb.Append(", "); sb.Append(NameOf(itemIds[i])); }
            return sb.ToString();
        }

        protected string NeedsText(RecipeBase r)
        {
            var sb = new StringBuilder();
            foreach (var kv in r.LiquidNeeds)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(kv.Value).Append(' ').Append(kv.Key.Name);
            }
            foreach (var kv in r.Needs)
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(kv.Value).Append(' ').Append(NameOf(kv.Key.Id));
            }
            return sb.ToString();
        }

        bool Accepts(int slot, ItemDefinition def) { return Def.Slots[slot].Accepts == null || Def.Slots[slot].Accepts(def); }

        bool InRange(int slot) { return slot >= 0 && slot < ids.Length; }

        CraftPlaceResult PlaceQuietly(string id) { quiet = true; try { return Place(id); } finally { quiet = false; } }
        void ClearAllQuietly() { quiet = true; try { ClearAll(); } finally { quiet = false; } }

        protected void Raise() { if (!quiet && Changed != null) Changed(); }
        protected void RaiseTicked() { if (Ticked != null) Ticked(); }
    }
}
