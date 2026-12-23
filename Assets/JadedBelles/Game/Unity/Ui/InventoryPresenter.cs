using System;
using System.Collections.Generic;
using GameCore.Ui;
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
        ScrollView wornList, stashList, bagList;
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
            wornList = root.Q<ScrollView>("worn");
            stashList = root.Q<ScrollView>("stash");
            bagList = root.Q<ScrollView>("bag");
            closeButton = root.Q<Button>("close");

            root.EnableInClassList("at-stash", m.AtStash);
            tabFood = root.Q<Button>("tab-food");
            closeButton.clicked += m.RequestClose;
            if (tabFood != null) tabFood.clicked += OpenFood;
            m.Changed += Refresh;
            Refresh();
        }

        public override void Unbind()
        {
            m.Changed -= Refresh;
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
            BuildWorn();
            BuildStash(stash);
            BuildBag();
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
                box.RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.target is Button || !filledSlot || (m.AtStash && selectedStash >= 0)) return;
                    m.SelectCanister(index);   // click a canister to make it the active one
                });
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

        void BuildWorn()
        {
            wornList.contentContainer.Clear();
            var worn = m.Worn();
            if (worn.Count == 0) wornList.Add(EmptyLabel("(nothing worn)"));
            foreach (var r in worn)
            {
                var slot = r.ArmorSlot;
                wornList.Add(Row(r, "Take off", () => m.TakeOff(slot), null, null, false));
            }
        }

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
