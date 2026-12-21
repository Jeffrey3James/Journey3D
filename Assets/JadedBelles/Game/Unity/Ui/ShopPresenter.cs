using System;
using GameCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>Binds ShopScreenModel to ShopScreen.uxml. Presentation only: buttons call model commands, Changed redraws.</summary>
    public sealed class ShopPresenter : UiToolkitPresenter
    {
        ShopScreenModel m;
        Label title, gold, message;
        ScrollView buyList, sellList;
        Button closeButton;
        VisualTreeAsset rowTemplate;

        public override void Bind(VisualElement root, IUiModel model)
        {
            m = (ShopScreenModel)model;
            rowTemplate = Resources.Load<VisualTreeAsset>("UI/ItemRow");
            title = root.Q<Label>("title");
            gold = root.Q<Label>("gold");
            message = root.Q<Label>("message");
            buyList = root.Q<ScrollView>("buy");
            sellList = root.Q<ScrollView>("sell");
            closeButton = root.Q<Button>("close");

            closeButton.clicked += m.RequestClose;
            m.Changed += Refresh;
            Refresh();
        }

        public override void Unbind()
        {
            m.Changed -= Refresh;
            closeButton.clicked -= m.RequestClose;
        }

        void Refresh()
        {
            title.text = m.Title;
            gold.text = m.Gold + " g";
            message.text = m.Message ?? "";
            message.EnableInClassList("hidden", string.IsNullOrEmpty(message.text));

            buyList.contentContainer.Clear();
            var buy = m.BuyList();
            if (buy.Count == 0) buyList.Add(Hint("Nothing for sale."));
            foreach (var r in buy)
            {
                string id = r.Id;
                string detail = r.Price + " g" + (r.Unlimited ? "" : "   (" + r.Stock + " left)");
                var row = Row(r.Name, detail, "", "Buy", () => m.Buy(id));
                if (!r.Affordable) row.Q<Button>("row-action").SetEnabled(false);
                buyList.Add(row);
            }

            sellList.contentContainer.Clear();
            var sell = m.SellList();
            if (sell.Count == 0) sellList.Add(Hint("Nothing in your bag they want."));
            foreach (var r in sell)
            {
                string id = r.Id;
                sellList.Add(Row(r.Name, r.Price + " g each", "x" + r.Stock, "Sell", () => m.Sell(id)));
            }
        }

        VisualElement Row(string name, string detail, string qty, string action, Action click)
        {
            var el = rowTemplate.Instantiate();
            el.Q<Label>("row-name").text = name;
            el.Q<Label>("row-detail").text = detail;
            el.Q<Label>("row-qty").text = qty;
            var button = el.Q<Button>("row-action");
            button.text = action;
            button.clicked += click;
            el.Q<Button>("row-action2").style.display = DisplayStyle.None;
            return el;
        }

        static Label Hint(string text)
        {
            var l = new Label(text);
            l.AddToClassList("hint");
            return l;
        }
    }
}
