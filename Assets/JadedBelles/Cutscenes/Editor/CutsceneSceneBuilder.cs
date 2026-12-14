using System;
using Cutscenes.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Cutscenes.EditorTools
{
    /// <summary>Creates a ready-wired cutscene UI so nothing has to be hooked up by hand.</summary>
    public static class CutsceneSceneBuilder
    {
        [MenuItem("GameObject/Cutscenes/Create Cutscene System", false, 10)]
        public static void Create()
        {
            var system = new GameObject("Cutscene System");
            Undo.RegisterCreatedObjectUndo(system, "Create Cutscene System");
            var view = system.AddComponent<UnityCutsceneView>();
            var audio = system.AddComponent<UnityCutsceneAudio>();
            var bootstrapper = system.AddComponent<CutsceneBootstrapper>();

            var canvasRect = NewRect("Cutscene Canvas", system.transform);
            var canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            // Full-screen click catcher. It sits first, so the other buttons are on top of it.
            var catcher = NewImage("Advance Area", canvasRect, new Color(0f, 0f, 0f, 0.55f), true);
            Place(catcher.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var advance = catcher.gameObject.AddComponent<Button>();
            advance.transition = Selectable.Transition.None;

            var left = NewPortrait("Left Portrait", canvasRect, 0f, 400f);
            var right = NewPortrait("Right Portrait", canvasRect, 1f, -400f);

            var box = NewImage("Dialogue Box", canvasRect, new Color(0.05f, 0.05f, 0.08f, 0.92f), false);
            Place(box.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(-160f, 280f));

            var body = NewText("Body", box.rectTransform, 42f, TextAlignmentOptions.TopLeft);
            Place(body.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-80f, -60f));

            var nameBox = NewImage("Name Box", box.rectTransform, new Color(0.18f, 0.18f, 0.28f, 1f), false);
            Place(nameBox.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f),
                new Vector2(40f, 0f), new Vector2(360f, 70f));
            var nameText = NewText("Name", nameBox.rectTransform, 38f, TextAlignmentOptions.Center);
            Place(nameText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);

            var skip = NewButton("Skip Button", canvasRect, "Skip", -40f, out _);
            var audioButton = NewButton("Audio Button", canvasRect, "Audio: On", -280f, out var audioLabel);

            Assign(view,
                ("root", canvasRect.gameObject), ("leftPortrait", left), ("rightPortrait", right),
                ("nameBox", nameBox.gameObject), ("nameText", nameText), ("bodyText", body));
            Assign(bootstrapper,
                ("view", view), ("audioOutput", audio), ("advanceButton", advance),
                ("skipButton", skip), ("audioButton", audioButton), ("audioButtonLabel", audioLabel));

            EnsureEventSystem();
            Selection.activeGameObject = system;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
                                  Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static Image NewImage(string name, Transform parent, Color color, bool clickable)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = clickable;
            return image;
        }

        private static Image NewPortrait(string name, Transform parent, float anchorX, float offsetX)
        {
            var image = NewImage(name, parent, Color.white, false);
            image.preserveAspect = true;
            // Bottom pivot: the highlight scales the character upward from the floor.
            Place(image.rectTransform, new Vector2(anchorX, 0f), new Vector2(anchorX, 0f),
                new Vector2(0.5f, 0f), new Vector2(offsetX, 200f), new Vector2(600f, 800f));
            return image;
        }

        private static TextMeshProUGUI NewText(string name, Transform parent, float size,
                                               TextAlignmentOptions alignment)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static Button NewButton(string name, Transform parent, string label, float x,
                                        out TextMeshProUGUI text)
        {
            var image = NewImage(name, parent, new Color(0.18f, 0.18f, 0.28f, 1f), true);
            Place(image.rectTransform, Vector2.one, Vector2.one, Vector2.one,
                new Vector2(x, -40f), new Vector2(220f, 70f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            text = NewText("Label", image.rectTransform, 30f, TextAlignmentOptions.Center);
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            text.text = label;
            return button;
        }

        private static void Assign(Object component, params (string field, Object value)[] values)
        {
            var serialized = new SerializedObject(component);
            foreach (var (field, value) in values)
                serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
            Undo.RegisterCreatedObjectUndo(go, "Create EventSystem");

            // Use the new Input System's UI module when the package is installed.
            var module = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            go.AddComponent(module ?? typeof(StandaloneInputModule));
        }
    }
}
