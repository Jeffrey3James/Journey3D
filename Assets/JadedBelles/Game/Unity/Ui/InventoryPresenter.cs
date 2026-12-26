using System;
using System.Collections.Generic;
using GameCore.Ui;
using InventorySystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Binds InventoryScreenModel to InventoryScreen.uxml. Presentation only: every action calls a model command,
    /// and the model's Changed event redraws everything. Canister swap is "pick one in the stash, then press Equip/Swap on a slot".
    /// </summary>
    public sealed class InventoryPresenter : UiToolkitPresenter
    {
        InventoryScreenModel m;
        VisualElement root;
        Label title, gold, message, slotsHint;
        VisualElement slotsBox;
        ScrollView stashList, bagList;
        readonly Dictionary<ArmorSlot, Button> equipSlots = new Dictionary<ArmorSlot, Button>();
        readonly Dictionary<ArmorSlot, EquipSlotRow> equipRows = new Dictionary<ArmorSlot, EquipSlotRow>();
        VisualElement previewBox;
        Label dollInfo;
        PlayerDollPreview preview;
        IVisualElementScheduledItem previewRebuild;
        string shownLoadout;
        Button closeButton, tabFood;
        VisualTreeAsset rowTemplate, slotTemplate;
        int selectedStash = -1;

        public override void Bind(VisualElement root, IUiModel model)
        {
            this.root = root;
            m = (InventoryScreenModel)model;
            rowTemplate = Resources.Load<VisualTreeAsset>("UI/ItemRow");
            slotTemplate = Resources.Load<VisualTreeAsset>("UI/CanisterSlot");

            title = root.Q<Label>("title");
            gold = root.Q<Label>("gold");
            message = root.Q<Label>("message");
            slotsHint = root.Q<Label>("slots-hint");
            slotsBox = root.Q<VisualElement>("slots");
            stashList = root.Q<ScrollView>("stash");
            bagList = root.Q<ScrollView>("bag");
            closeButton = root.Q<Button>("close");

            root.EnableInClassList("at-stash", m.AtStash);
            tabFood = root.Q<Button>("tab-food");
            closeButton.clicked += m.RequestClose;
            if (tabFood != null) tabFood.clicked += OpenFood;
            BuildDoll();
            m.Changed += Refresh;
            Refresh();
        }

        public override void Unbind()
        {
            m.Changed -= Refresh;
            if (previewRebuild != null) previewRebuild.Pause();
            if (preview != null) { preview.Dispose(); preview = null; }
            closeButton.clicked -= m.RequestClose;
            if (tabFood != null) tabFood.clicked -= OpenFood;
        }

        void OpenFood() { m.RequestSwitch(UiPanelIds.Food); }

        void Refresh()
        {
            title.text = m.Title;
            gold.text = m.Gold + " g";
            message.text = m.Message ?? "";
            message.EnableInClassList("hidden", string.IsNullOrEmpty(message.text));

            var stash = m.Stash();
            if (selectedStash >= 0 && !stash.Exists(r => r.Index == selectedStash && r.IsCanister)) selectedStash = -1;

            BuildSlots();
            RefreshDoll();
            BuildStash(stash);
            BuildBag();
        }

        // ------------------------------------------------------------------ equipment doll

        static readonly ArmorSlot[] LeftSlots = { ArmorSlot.Head, ArmorSlot.Chest, ArmorSlot.Hands, ArmorSlot.Legs, ArmorSlot.Feet };
        static readonly ArmorSlot[] RightSlots = { ArmorSlot.Necklace, ArmorSlot.Ring, ArmorSlot.Ring2 };
        static readonly ArmorSlot[] WeaponSlots = { ArmorSlot.MainHand, ArmorSlot.OffHand };

        // The boxes are made once and only relabelled afterwards, so hover and focus survive a redraw.
        void BuildDoll()
        {
            equipSlots.Clear();
            dollInfo = root.Q<Label>("doll-info");
            previewBox = root.Q<VisualElement>("doll-preview");
            AddSlots(root.Q<VisualElement>("doll-left"), LeftSlots);
            AddSlots(root.Q<VisualElement>("doll-right"), RightSlots);
            AddSlots(root.Q<VisualElement>("doll-weapons"), WeaponSlots);

            preview = PlayerDollPreview.Create();
            shownLoadout = null;
            if (preview == null) { previewBox.Add(EmptyLabel("(no player in this scene)")); return; }
            previewBox.style.backgroundImage = Background.FromRenderTexture(preview.Texture);
            previewBox.RegisterCallback<PointerDownEvent>(evt => previewBox.CapturePointer(evt.pointerId));
            previewBox.RegisterCallback<PointerUpEvent>(evt => previewBox.ReleasePointer(evt.pointerId));
            previewBox.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (preview != null && previewBox.HasPointerCapture(evt.pointerId)) preview.Turn(-evt.deltaPosition.x * 0.6f);
            });
        }

        void AddSlots(VisualElement parent, ArmorSlot[] slots)
        {
            foreach (var s in slots)
            {
                var slot = s;
                var box = new Button();
                box.AddToClassList("equip-slot");
                var label = new Label { name = "equip-label", pickingMode = PickingMode.Ignore };
                label.AddToClassList("equip-slot-label");
                var name = new Label { name = "equip-name", pickingMode = PickingMode.Ignore };
                name.AddToClassList("equip-slot-name");
                box.Add(label);
                box.Add(name);
                box.clicked += () => { if (equipRows[slot].ItemId != null) m.TakeOff(slot); };
                box.RegisterCallback<PointerEnterEvent>(evt => Describe(slot));
                box.RegisterCallback<FocusEvent>(evt => Describe(slot));
                box.PadHint(() => Describe(slot));
                box.RegisterCallback<PointerLeaveEvent>(evt => ShowTotals());
                equipSlots[slot] = box;
                parent.Add(box);
            }
        }

        void RefreshDoll()
        {
            var loadout = "";
            foreach (var row in m.Doll())
            {
                equipRows[row.Slot] = row;
                var box = equipSlots[row.Slot];
                box.Q<Label>("equip-label").text = row.Label;
                box.Q<Label>("equip-name").text = row.ItemId == null ? "-" : row.Name;
                box.EnableInClassList("filled", row.ItemId != null);
                loadout += row.ItemId + "|";
            }
            ShowTotals();

            // The held weapon changes on the real player, so copy the model again. A moment later: the weapon's
            // visual is swapped by its own listener, and the old one is only destroyed at the end of the frame.
            if (preview == null || loadout == shownLoadout) return;
            shownLoadout = loadout;
            if (previewRebuild != null) previewRebuild.Pause();
            previewRebuild = root.schedule.Execute(() => { if (preview != null) preview.Rebuild(); }).StartingIn(50);
        }

        void Describe(ArmorSlot slot)
        {
            var row = equipRows[slot];
            dollInfo.text = row.ItemId == null
                ? row.Label + ": empty"
                : row.Name + (string.IsNullOrEmpty(row.Detail) ? "" : "   " + row.Detail) + "   (click to take off)";
        }

        void ShowTotals()
        {
            var totals = m.WornTotals();
            dollInfo.text = totals.Length == 0 ? "" : "Worn: " + totals;
        }

        // ------------------------------------------------------------------ canister slots

        void BuildSlots()
        {
            slotsBox.Clear();
            slotsHint.text = m.AtStash
                ? (selectedStash >= 0 ? "Pick a slot for the selected canister." : "Select a canister in the stash, then pick a slot.")
                : "Press Equip on a canister in your bag.";

            foreach (var slot in m.Slots())
            {
                var el = slotTemplate.Instantiate();
                var number = el.Q<Label>("slot-number");
                var name = el.Q<Label>("slot-name");
                var detail = el.Q<Label>("slot-detail");
                var action = el.Q<Button>("slot-action");
                var box = el.Q<VisualElement>(className: "slot");

                number.text = (slot.Index + 1).ToString();
                box.EnableInClassList("locked", !slot.Unlocked);
                box.EnableInClassList("empty", slot.Unlocked && slot.ItemId == null);
                box.EnableInClassList("filled", slot.ItemId != null);
                box.EnableInClassList("target", m.AtStash && slot.Unlocked && selectedStash >= 0);
                box.EnableInClassList("active", slot.Active);

                int index = slot.Index;
                bool filledSlot = slot.ItemId != null;
                Action select = () => { if (filledSlot && !(m.AtStash && selectedStash >= 0)) m.SelectCanister(index); };   // click a canister to make it the active one
                box.RegisterCallback<ClickEvent>(evt => { if (!(evt.target is Button)) select(); });
                if (filledSlot && !(m.AtStash && selectedStash >= 0)) box.PadTarget(select);
                if (!slot.Unlocked)
                {
                    name.text = "Locked";
                    detail.text = "";
                    Hide(action);
                }
                else if (slot.ItemId == null)
                {
                    name.text = "Empty";
                    detail.text = "";
                    if (m.AtStash && selectedStash >= 0) Show(action, "Equip", () => EquipSelected(index));
                    else Hide(action);
                }
                else
                {
                    name.text = slot.Active ? slot.Name + " (active)" : slot.Name;
                    detail.text = string.IsNullOrEmpty(slot.Detail) ? slot.Contents : slot.Contents + "   " + slot.Detail;
                    if (!m.AtStash) { if (slot.Active) Show(action, "Unequip", () => m.UnequipCanister(index)); else Show(action, "Use", () => m.SelectCanister(index)); }
                    else if (selectedStash >= 0) Show(action, "Swap", () => EquipSelected(index));
                    else Show(action, "Unequip", () => m.UnequipCanister(index));
                }
                slotsBox.Add(el);
            }
        }

        void EquipSelected(int canisterSlot)
        {
            int from = selectedStash;
            selectedStash = -1;
            m.EquipCanister(from, canisterSlot);
        }

        // ------------------------------------------------------------------ lists

        void BuildStash(List<ItemRow> stash)
        {
            stashList.contentContainer.Clear();
            if (!m.AtStash) return;
            if (stash.Count == 0) stashList.Add(EmptyLabel("The stash is empty."));
            foreach (var r in stash)
            {
                int index = r.Index;
                if (r.IsCanister)
                {
                    bool selected = selectedStash == index;
                    stashList.Add(Row(r, selected ? "Selected" : "Select", () => { selectedStash = selected ? -1 : index; Refresh(); },
                                      "Take", () => m.Withdraw(index), selected));
                }
                else stashList.Add(Row(r, "Take", () => m.Withdraw(index), null, null, false));
            }
        }

        void BuildBag()
        {
            bagList.contentContainer.Clear();
            var bag = m.Bag();
            if (bag.Count == 0) bagList.Add(EmptyLabel("The bag is empty."));
            foreach (var r in bag)
            {
                int index = r.Index;
                string a1 = null, a2 = null;
                Action c1 = null, c2 = null;
                if (r.IsCanister) { a1 = "Equip"; c1 = () => m.EquipCanisterFromBag(index); }
                else if (r.IsArmor) { a1 = "Equip"; c1 = () => m.EquipArmor(index); }
                else if (r.IsWeapon) { a1 = "Equip"; c1 = () => m.EquipWeapon(index); }
                if (m.AtStash && r.Category != "Quest")
                {
                    if (a1 == null) { a1 = "Store"; c1 = () => m.Deposit(index); }
                    else { a2 = "Store"; c2 = () => m.Deposit(index); }
                }
                bagList.Add(Row(r, a1, c1, a2, c2, false));
            }
        }

        VisualElement Row(ItemRow r, string a1, Action c1, string a2, Action c2, bool selected)
        {
            var el = rowTemplate.Instantiate();
            el.Q<Label>("row-name").text = r.Name;
            el.Q<Label>("row-detail").text = r.Detail;
            var qty = el.Q<Label>("row-qty");
            qty.text = r.Quantity > 1 ? "x" + r.Quantity : "";
            el.Q<VisualElement>(className: "item-row").EnableInClassList("selected", selected);
            WireButton(el.Q<Button>("row-action"), a1, c1);
            WireButton(el.Q<Button>("row-action2"), a2, c2);
            return el;
        }

        static void WireButton(Button b, string text, Action click)
        {
            if (text == null) { Hide(b); return; }
            Show(b, text, click);
        }

        static void Show(Button b, string text, Action click)
        {
            b.text = text;
            b.style.display = DisplayStyle.Flex;
            b.clicked += click;
        }

        static void Hide(Button b) { b.style.display = DisplayStyle.None; }

        static Label EmptyLabel(string text)
        {
            var l = new Label(text);
            l.AddToClassList("hint");
            return l;
        }
    }
}
