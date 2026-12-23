using System;
using System.Collections.Generic;
using GameCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Draws CraftScreenModel for EVERY kind of crafting table. It never knows which table it is: it loads the station's
    /// layout UXML into the shell, then wires by name:
    ///   slot-0, slot-1, ...   the input slots (click to take the item back)
    ///   output                the result (click to make it / take it)
    ///   output-detail         optional Label: what the result is worth knowing about (its stats, what it replaces)
    ///   ctl-&lt;id&gt;           a control the table's session publishes: a Button (pour, heat, clear, a recipe-book tab named
    ///                         ctl-cat-&lt;category&gt;), a Label (liquid), or a ProgressBar (cook gauge).
    ///                         ctl-&lt;id&gt;-text is an optional Label for that control's caption.
    /// A layout can leave any of these out. The station's own USS files (CraftStationDef.Styles) are put on the layout.
    /// A table that needs visuals this class can't know about adds a binder:
    ///   CraftPresenter.LayoutBinders["forge"] = (layoutRoot, model) =&gt; { ... };
    /// </summary>
    public sealed class CraftPresenter : UiToolkitPresenter
    {
        /// <summary>Extra wiring for one kind of table, run once after its layout is loaded. Key = station id.</summary>
        public static readonly Dictionary<string, Action<VisualElement, CraftScreenModel>> LayoutBinders =
            new Dictionary<string, Action<VisualElement, CraftScreenModel>>();

        CraftScreenModel m;
        Label title, info, message, outputDetail;
        VisualElement layout, invGrid, outputEl;
        ScrollView book;
        Button close;
        VisualElement[] slotEls;
        readonly Dictionary<string, VisualElement> controlEls = new Dictionary<string, VisualElement>();

        public override void Bind(VisualElement root, IUiModel model)
        {
            m = (CraftScreenModel)model;
            title = root.Q<Label>("title");
            info = root.Q<Label>("info");
            message = root.Q<Label>("message");
            book = root.Q<ScrollView>("book");
            invGrid = root.Q<VisualElement>("inv-grid");
            close = root.Q<Button>("close");
            var host = root.Q<VisualElement>("layout-host");

            title.text = m.Title;
            close.clicked += m.RequestClose;

            var asset = Resources.Load<VisualTreeAsset>(m.Layout);
            if (asset == null)
                Debug.LogError("[UI] Crafting table '" + m.StationId + "' has no layout at Resources/" + m.Layout + ".uxml");
            else
            {
                layout = asset.Instantiate();
                // The table's own look: its USS goes on its layout, so the shared CraftScreenStyle.uss never has to learn about it.
                foreach (var path in m.Styles)
                {
                    var sheet = Resources.Load<StyleSheet>(path);
                    if (sheet != null) layout.styleSheets.Add(sheet);
                    else Debug.LogWarning("[UI] Crafting table '" + m.StationId + "' names a stylesheet at Resources/" + path + ".uss that doesn't exist.");
                }
                host.Add(layout);
                BindLayout();
                Action<VisualElement, CraftScreenModel> binder;
                if (LayoutBinders.TryGetValue(m.StationId, out binder)) binder(layout, m);
            }

            m.Changed += Refresh;
            m.Live += ApplyControls;
            Refresh();
        }

        public override void Unbind()
        {
            m.Changed -= Refresh;
            m.Live -= ApplyControls;
            close.clicked -= m.RequestClose;
        }

        // ------------------------------------------------------------------ wiring a layout (once)

        void BindLayout()
        {
            slotEls = new VisualElement[m.SlotCount];
            for (int i = 0; i < slotEls.Length; i++)
            {
                int index = i;
                var el = layout.Q<VisualElement>("slot-" + i);
                if (el == null) { Debug.LogError("[UI] Layout " + m.Layout + " is missing slot-" + i); continue; }
                slotEls[i] = el;
                el.RegisterCallback<ClickEvent>(evt => m.ClickSlot(index));
                el.AddToClassList(PadUiNavigator.TargetClass);
                Hover(el, () => { var s = m.Slot(index); return s.ItemId != null ? s.Name + " x" + s.Quantity : (s.Hint ?? ""); });
            }

            outputDetail = layout.Q<Label>("output-detail");   // optional

            outputEl = layout.Q<VisualElement>("output");
            if (outputEl == null) Debug.LogError("[UI] Layout " + m.Layout + " has no 'output' element");
            else
            {
                outputEl.RegisterCallback<ClickEvent>(evt => m.ClickOutput());
                outputEl.AddToClassList(PadUiNavigator.TargetClass);
                Hover(outputEl, () => { var o = m.Output(); return o.HasItem ? o.Name + (string.IsNullOrEmpty(o.Reason) ? "" : "  -  " + o.Reason) : ""; });
            }

            controlEls.Clear();
            layout.Query<VisualElement>().ForEach(el =>
            {
                if (string.IsNullOrEmpty(el.name) || !el.name.StartsWith("ctl-")) return;
                string id = el.name.Substring(4);
                controlEls[id] = el;
                var button = el as Button;
                if (button != null) button.clicked += () => m.Press(id);
                // The cooking bar is the obvious thing to click when it fills up, so it takes the dish too (the output slot still works).
                if (id == "progress")
                {
                    el.RegisterCallback<ClickEvent>(evt => m.ClickOutput());
                    el.AddToClassList(PadUiNavigator.TargetClass);
                }
            });
        }

        // ------------------------------------------------------------------ drawing

        void Refresh()
        {
            message.text = m.Message ?? "";
            for (int i = 0; slotEls != null && i < slotEls.Length; i++)
            {
                if (slotEls[i] == null) continue;
                var s = m.Slot(i);
                FillCell(slotEls[i], s.ItemId, s.Name, s.Quantity, s.Hint);
            }
            DrawOutput();
            DrawBook();
            DrawInventory();
            ApplyControls();
        }

        void DrawOutput()
        {
            if (outputEl == null) return;
            var o = m.Output();
            string shown = o.Gives.Count > 0 ? o.Gives[0].Key : null;
            string name = o.Gives.Count > 0 ? m.NameOf(o.Gives[0].Key) : o.Name;
            int qty = o.Gives.Count > 0 ? o.Gives[0].Value : 1;
            // Recipes that give nothing (they only raise a quest event) still show the recipe's name.
            FillCell(outputEl, o.HasItem ? (shown ?? o.RecipeId ?? o.Name) : null, name, qty, null);
            outputEl.EnableInClassList("ready", o.HasItem && o.Ready);
            outputEl.EnableInClassList("blocked", o.HasItem && !o.Ready);
            if (outputDetail != null) outputDetail.text = o.HasItem ? (o.Detail ?? "") : "";
        }

        void DrawBook()
        {
            book.contentContainer.Clear();
            var entries = m.Book();
            if (entries.Count == 0) { book.Add(new Label("No recipes here.")); return; }
            foreach (var entry in entries)
            {
                string id = entry.Recipe.Id;
                string detail = entry.Detail;
                var row = new VisualElement();
                row.AddToClassList("book-row");
                row.AddToClassList(entry.State.ToString().ToLowerInvariant());
                var name = new Label(entry.Recipe.Name); name.AddToClassList("book-name"); name.pickingMode = PickingMode.Ignore;
                var need = new Label(entry.Detail); need.AddToClassList("book-detail"); need.pickingMode = PickingMode.Ignore;
                row.Add(name);
                // What it makes ("Head  Def +1"), when the table has something to say. Tables that don't, look as they always did.
                if (!string.IsNullOrEmpty(entry.Summary))
                {
                    var made = new Label(entry.Summary); made.AddToClassList("book-summary"); made.pickingMode = PickingMode.Ignore;
                    row.Add(made);
                }
                row.Add(need);
                row.RegisterCallback<ClickEvent>(evt => m.ClickRecipe(id));
                row.AddToClassList(PadUiNavigator.TargetClass);
                Hover(row, () => detail);
                book.Add(row);
            }
        }

        void DrawInventory()
        {
            invGrid.Clear();
            var rows = m.Inventory();
            foreach (var r in rows)
            {
                var row = r;
                var cell = new VisualElement();
                cell.AddToClassList("mc-slot");
                FillCell(cell, row.ItemId, row.Name, row.Available, null, true);
                cell.EnableInClassList("dim", row.Available <= 0);
                cell.RegisterCallback<ClickEvent>(evt => m.ClickInventory(row.ItemId));
                cell.AddToClassList(PadUiNavigator.TargetClass);
                Hover(cell, () => row.Name + " x" + row.Available);
                invGrid.Add(cell);
            }
            // pad to whole rows of six (the inventory column is 6 slots wide), at least five rows, so the grid looks like an inventory even when it's nearly empty
            const int columns = 6;
            int cells = Math.Max(30, ((rows.Count + columns - 1) / columns) * columns);
            for (int i = rows.Count; i < cells; i++)
            {
                var empty = new VisualElement();
                empty.AddToClassList("mc-slot");
                invGrid.Add(empty);
            }
        }

        // Buttons, labels and gauges the table publishes. Also called every frame the table is live (a cook timer).
        void ApplyControls()
        {
            foreach (var c in m.Controls())
            {
                // A layout can react to the stove being on (the flame under the pot) by styling under ".lit".
                if (c.Id == "heat" && layout != null) layout.EnableInClassList("lit", c.Active);
                VisualElement el;
                if (controlEls.TryGetValue(c.Id, out el))
                {
                    var button = el as Button;
                    var bar = el as ProgressBar;
                    var label = el as Label;
                    if (button != null)
                    {
                        if (!string.IsNullOrEmpty(c.Label)) button.text = c.Label;
                        button.SetEnabled(c.Enabled);
                        button.EnableInClassList("active", c.Active);
                    }
                    else if (bar != null)
                    {
                        bar.value = Mathf.Clamp01(c.Value) * 100f;
                        bar.title = c.Text ?? "";
                    }
                    else if (label != null) label.text = c.Text ?? "";
                    else el.SetEnabled(c.Enabled);
                }
                VisualElement caption;
                var captionLabel = controlEls.TryGetValue(c.Id + "-text", out caption) ? caption as Label : null;
                if (captionLabel != null) captionLabel.text = c.Text ?? "";
            }
        }

        // ------------------------------------------------------------------ helpers

        // One item in a slot: its sprite (Resources/Icons/<itemId>) if there is one, else two letters, plus the count.
        static void FillCell(VisualElement cell, string itemId, string name, int quantity, string hint, bool showCountAlways = false)
        {
            cell.Clear();
            cell.EnableInClassList("filled", itemId != null);
            if (itemId != null)
            {
                var sprite = Resources.Load<Sprite>("Icons/" + itemId);
                if (sprite != null)
                {
                    var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                    icon.AddToClassList("mc-sprite");
                    icon.style.backgroundImage = new StyleBackground(sprite);
                    cell.Add(icon);
                }
                else
                {
                    var letters = new Label(Abbreviate(name ?? itemId)) { pickingMode = PickingMode.Ignore };
                    letters.AddToClassList("mc-icon");
                    cell.Add(letters);
                }
                if (quantity > 1 || (showCountAlways && quantity >= 0))
                {
                    var count = new Label(quantity.ToString()) { pickingMode = PickingMode.Ignore };
                    count.AddToClassList("mc-count");
                    cell.Add(count);
                }
            }
            else if (!string.IsNullOrEmpty(hint))
            {
                var h = new Label(hint) { pickingMode = PickingMode.Ignore };
                h.AddToClassList("mc-hint");
                cell.Add(h);
            }
        }

        static string Abbreviate(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            var words = name.Split(new[] { ' ', '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2) return (char.ToUpperInvariant(words[0][0]).ToString() + char.ToUpperInvariant(words[1][0]));
            return name.Length == 1 ? name.ToUpperInvariant() : char.ToUpperInvariant(name[0]).ToString() + char.ToLowerInvariant(name[1]);
        }

        void Hover(VisualElement el, Func<string> text)
        {
            el.RegisterCallback<PointerEnterEvent>(evt => info.text = text());
            el.RegisterCallback<PointerLeaveEvent>(evt => info.text = " ");
        }
    }
}
