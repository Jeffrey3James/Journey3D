using System;
using Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GameMenus
{
    /// <summary>Small uGUI builder so the menus need no prefabs. Text size and contrast follow the settings.</summary>
    public sealed class MenuUi
    {
        public readonly RectTransform Root;
        static Font font;

        public MenuUi(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Root = (RectTransform)go.transform;
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                // The Input System module sees every pad, including the GameCube one; the old module did not.
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        static bool Contrast { get { return GameSettings.Data.highContrast; } }
        static Color PanelColor { get { return Contrast ? Color.black : new Color(0.07f, 0.07f, 0.11f, 0.94f); } }
        static Color ButtonColor { get { return Contrast ? Color.white : new Color(0.20f, 0.20f, 0.30f, 1f); } }
        static Color ButtonText { get { return Contrast ? Color.black : Color.white; } }
        static Font Font { get { return font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")); } }
        static int Size(int size) { return Mathf.RoundToInt(size * GameSettings.Data.textScale); }

        public void Clear()
        {
            for (int i = Root.childCount - 1; i >= 0; i--)
            {
                var child = Root.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        static RectTransform Make(string name, Transform parent, params Type[] types)
        {
            var go = new GameObject(name, types);
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>A column of rows. anchor is where it sits on screen (0.5,0.5 = middle).</summary>
        public RectTransform Panel(Vector2 anchor, float width, string title)
        {
            var rt = Make("Panel", Root, typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, 0);
            rt.GetComponent<Image>().color = PanelColor;
            var layout = rt.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(32, 32, 24, 24);
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            rt.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (!string.IsNullOrEmpty(title)) Label(rt, title, 40, TextAnchor.MiddleCenter);
            return rt;
        }

        static void Height(RectTransform rt, float h)
        {
            var e = rt.gameObject.AddComponent<LayoutElement>();
            e.minHeight = e.preferredHeight = h * GameSettings.Data.textScale;
        }

        public Text Label(Transform parent, string text, int size = 24, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Make("Label", parent, typeof(Text));
            var t = rt.GetComponent<Text>();
            t.font = Font;
            t.fontSize = Size(size);
            t.alignment = align;
            t.color = Color.white;
            t.text = text;
            t.supportRichText = false;
            return t;
        }

        public Button Button(Transform parent, string text, Action click, bool enabled = true)
        {
            var rt = Make("Button", parent, typeof(Image), typeof(Button));
            rt.GetComponent<Image>().color = ButtonColor;
            var b = rt.GetComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1f, 0.82f, 0.35f);
            b.colors = colors;
            b.interactable = enabled;
            b.onClick.AddListener(() => click());
            Height(rt, 48);
            var label = Label(rt, text, 24, TextAnchor.MiddleCenter);
            label.color = ButtonText;
            label.raycastTarget = false;
            Stretch(label.rectTransform);
            return b;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public RectTransform Row(Transform parent, float height = 48)
        {
            var rt = Make("Row", parent, typeof(HorizontalLayoutGroup));
            var layout = rt.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;
            Height(rt, height);
            return rt;
        }

        /// <summary>"Name   &lt;  value  &gt;". The step is -1 or +1 and the text refreshes in place.</summary>
        public void Picker(Transform parent, string name, Func<string> value, Action<int> step)
        {
            var row = Row(parent);
            Label(row, name);
            Text shown = null;
            Button(row, "<", () => { step(-1); shown.text = value(); });
            shown = Label(row, value(), 22, TextAnchor.MiddleCenter);
            Button(row, ">", () => { step(1); shown.text = value(); });
        }

        public InputField Input(Transform parent, string value, int limit, Action<string> changed)
        {
            var rt = Make("Input", parent, typeof(Image), typeof(InputField));
            rt.GetComponent<Image>().color = Color.white;
            Height(rt, 48);
            var text = Label(rt, "", 24);
            text.color = Color.black;
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(12, 0);
            var field = rt.GetComponent<InputField>();
            field.textComponent = text;
            field.characterLimit = limit;
            field.text = value;
            field.onValueChanged.AddListener(v => changed(v));
            return field;
        }

        /// <summary>Selects the first button so a controller or keyboard can move from there.</summary>
        public void FocusFirst()
        {
            if (EventSystem.current == null) return;
            foreach (var b in Root.GetComponentsInChildren<Button>(false))
                if (b.interactable) { EventSystem.current.SetSelectedGameObject(b.gameObject); return; }
        }

        public void Confirm(string question, Action yes, Action no)
        {
            Clear();
            var p = Panel(new Vector2(0.5f, 0.5f), 720, "");
            Label(p, question, 28, TextAnchor.MiddleCenter);
            Button(p, "No, go back", no);
            Button(p, "Yes", yes);
            FocusFirst();
        }
    }
}
