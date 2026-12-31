using GameCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>
    /// Binds FoodScreenModel to FoodScreen.uxml. Presentation only: Eat calls a model command,
    /// and the model's Changed event redraws the list. Rows reuse the bag's ItemRow template.
    /// </summary>
    public sealed class FoodPresenter : UiToolkitPresenter
    {
        FoodScreenModel m;
        Label count, message;
        ScrollView list;
        Button closeButton, tabBag;
        VisualTreeAsset rowTemplate;

        public override void Bind(VisualElement root, IUiModel model)
        {
            m = (FoodScreenModel)model;
            rowTemplate = Resources.Load<VisualTreeAsset>("UI/ItemRow");

            count = root.Q<Label>("count");
            message = root.Q<Label>("message");
            list = root.Q<ScrollView>("foods");
            closeButton = root.Q<Button>("close");

            tabBag = root.Q<Button>("tab-bag");
            closeButton.clicked += m.RequestClose;
            if (tabBag != null) tabBag.clicked += OpenBag;
            m.Changed += Refresh;
            Refresh();
        }

        public override void Unbind()
        {
            m.Changed -= Refresh;
            closeButton.clicked -= m.RequestClose;
            if (tabBag != null) tabBag.clicked -= OpenBag;
        }

        void OpenBag() { m.RequestSwitch(UiPanelIds.Bag); }

        void Refresh()
        {
            count.text = m.CountText;
            message.text = m.Message ?? "";
            message.EnableInClassList("hidden", string.IsNullOrEmpty(message.text));

            list.contentContainer.Clear();
            var foods = m.Foods();
            if (foods.Count == 0)
            {
                var empty = new Label("You are not carrying any food.");
                empty.AddToClassList("hint");
                list.Add(empty);
                return;
            }

            foreach (var food in foods)
            {
                var row = food;
                var el = rowTemplate.Instantiate();
                el.Q<Label>("row-name").text = row.Name;
                el.Q<Label>("row-detail").text = row.IsQuickHeal ? row.Detail + "  -  QUICK HEAL" : row.Detail;
                el.Q<Label>("row-qty").text = row.Quantity > 1 ? "x" + row.Quantity : "";

                var eat = el.Q<Button>("row-action");
                eat.text = "Eat";
                eat.style.display = DisplayStyle.Flex;
                eat.clicked += () => m.Eat(row.RecipeId, row.Quality);

                var quick = el.Q<Button>("row-action2");
                quick.text = row.IsQuickHeal ? "Unset" : "Quick";
                quick.style.display = DisplayStyle.Flex;
                quick.clicked += () => m.ToggleQuickHeal(row.RecipeId, row.Name, row.Quality);
                list.Add(el);
            }
        }
    }
}
