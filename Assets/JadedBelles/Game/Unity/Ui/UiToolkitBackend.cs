using System;
using System.Collections.Generic;
using GameCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameUnity.Ui
{
    /// <summary>Draws one screen with UI Toolkit: binds a model to the UXML that was instantiated for it.</summary>
    public abstract class UiToolkitPresenter
    {
        public abstract void Bind(VisualElement root, IUiModel model);
        public virtual void Unbind() { }
    }

    /// <summary>
    /// The UI Toolkit implementation of IUiBackend. Put it on the same GameObject as the UIDocument (and UiBootstrap).
    /// Every screen is a UXML file plus USS files under a Resources folder; this class instantiates them into one shared layer.
    /// The game never sees this class: it talks to UiRouter and models. Another UI system = another IUiBackend.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class UiToolkitBackend : MonoBehaviour, IUiBackend
    {
        const string ThemeResource = "UI/Theme";

        sealed class Registration
        {
            public string Uxml;
            public string[] Uss;
            public Func<UiToolkitPresenter> Create;
        }

        sealed class Shown
        {
            public VisualElement Root;
            public UiToolkitPresenter Presenter;
        }

        readonly Dictionary<string, Registration> registrations = new Dictionary<string, Registration>();
        readonly Dictionary<IUiModel, Shown> shown = new Dictionary<IUiModel, Shown>();
        UIDocument document;
        VisualElement layer;

        public string Name { get { return "UI Toolkit"; } }

        /// <summary>Says which UXML and USS (Resources paths, no extension) draw a panel id, and which presenter binds it.</summary>
        public void Register(string panelId, string uxmlResource, string[] ussResources, Func<UiToolkitPresenter> create)
        {
            registrations[panelId] = new Registration { Uxml = uxmlResource, Uss = ussResources ?? new string[0], Create = create };
        }

        public bool Supports(string panelId) { return registrations.ContainsKey(panelId); }

        public void Show(IUiModel model)
        {
            Registration reg;
            if (!registrations.TryGetValue(model.PanelId, out reg)) return;

            var tree = Resources.Load<VisualTreeAsset>(reg.Uxml);
            if (tree == null) { Debug.LogError("[UI] Missing UXML at Resources/" + reg.Uxml + ".uxml"); return; }

            var root = tree.Instantiate();
            root.AddToClassList("panel-root");
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;
            for (int i = 0; i < reg.Uss.Length; i++)
            {
                var sheet = Resources.Load<StyleSheet>(reg.Uss[i]);
                if (sheet != null) root.styleSheets.Add(sheet);
                else Debug.LogWarning("[UI] Missing USS at Resources/" + reg.Uss[i] + ".uss");
            }

            EnsureLayer().Add(root);
            var presenter = reg.Create();
            presenter.Bind(root, model);
            shown[model] = new Shown { Root = root, Presenter = presenter };
        }

        public void Hide(IUiModel model)
        {
            Shown s;
            if (!shown.TryGetValue(model, out s)) return;
            s.Presenter.Unbind();
            s.Root.RemoveFromHierarchy();
            shown.Remove(model);
        }

        // The document's root is rebuilt whenever the UIDocument is enabled again, so the layer is checked every time it is needed.
        VisualElement EnsureLayer()
        {
            if (document == null) document = GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            if (layer == null || layer.parent != root)
            {
                layer = new VisualElement { name = "ui-layer", pickingMode = PickingMode.Ignore };
                layer.AddToClassList("ui-layer");
                layer.style.position = Position.Absolute;
                layer.style.left = 0; layer.style.right = 0; layer.style.top = 0; layer.style.bottom = 0;

                var theme = Resources.Load<StyleSheet>(ThemeResource);
                if (theme != null) root.styleSheets.Add(theme);
                else Debug.LogWarning("[UI] Missing Resources/" + ThemeResource + ".uss");
                root.Add(layer);
            }
            return layer;
        }
    }
}
