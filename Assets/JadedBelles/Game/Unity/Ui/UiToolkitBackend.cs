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
        const string SkinResource = "UI/Synty";      // the Synty Interface pack look; added to every screen after its own sheets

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
        VisualElement hudLayer;
        readonly PadNavigator navigator = new PadNavigator();

        public string Name { get { return "UI Toolkit"; } }

        /// <summary>Says which UXML and USS (Resources paths, no extension) draw a panel id, and which presenter binds it.</summary>
        public void Register(string panelId, string uxmlResource, string[] ussResources, Func<UiToolkitPresenter> create)
        {
            registrations[panelId] = new Registration { Uxml = uxmlResource, Uss = ussResources ?? new string[0], Create = create };
        }

        // Controller navigation for whichever screen is on top (the last one added to the menu layer).
        void Update()
        {
            var top = layer != null && layer.childCount > 0 ? layer[layer.childCount - 1] : null;
            navigator.Tick(top);
        }

        public bool Supports(string panelId) { return registrations.ContainsKey(panelId); }

        public void Show(IUiModel model)
        {
            Registration reg;
            if (!registrations.TryGetValue(model.PanelId, out reg)) return;

            var root = BuildRoot(reg.Uxml, reg.Uss);
            if (root == null) return;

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

        /// <summary>
        /// Puts an always-on HUD piece (quest tracker, dialogue, health...) under the menus. Unlike a screen it has no model:
        /// the presenter that binds it reads the engine itself. Returns null when the UXML is missing.
        /// </summary>
        public VisualElement MountHud(string uxmlResource, string[] ussResources)
        {
            var root = BuildRoot(uxmlResource, ussResources);
            if (root == null) return null;
            root.AddToClassList("hud-root");
            root.pickingMode = PickingMode.Ignore;   // the HUD never blocks clicks; its own buttons still take them
            EnsureLayer();
            hudLayer.Add(root);
            return root;
        }

        public void UnmountHud(VisualElement root)
        {
            if (root != null) root.RemoveFromHierarchy();
        }

        VisualElement BuildRoot(string uxmlResource, string[] ussResources)
        {
            var tree = Resources.Load<VisualTreeAsset>(uxmlResource);
            if (tree == null) { Debug.LogError("[UI] Missing UXML at Resources/" + uxmlResource + ".uxml"); return null; }

            var root = tree.Instantiate();
            root.AddToClassList("panel-root");
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;

            // The screen's own sheets first, the pack skin last, so the skin wins ties without anyone editing the screens.
            if (ussResources != null)
            {
                for (int i = 0; i < ussResources.Length; i++)
                {
                    var sheet = Resources.Load<StyleSheet>(ussResources[i]);
                    if (sheet != null) root.styleSheets.Add(sheet);
                    else Debug.LogWarning("[UI] Missing USS at Resources/" + ussResources[i] + ".uss");
                }
            }
            var skin = Resources.Load<StyleSheet>(SkinResource);
            if (skin != null) root.styleSheets.Add(skin);
            else Debug.LogWarning("[UI] Missing Resources/" + SkinResource + ".uss (the Synty skin). Screens draw unstyled.");

            // Anything marked synty-plate gets the metal frame laid over it.
            var plates = root.Query<VisualElement>(className: "synty-plate").ToList();
            for (int i = 0; i < plates.Count; i++)
            {
                if (plates[i].Q(className: "synty-frame") != null) continue;
                var frame = new VisualElement { pickingMode = PickingMode.Ignore };
                frame.AddToClassList("synty-frame");
                plates[i].Add(frame);
            }
            return root;
        }

        // The document's root is rebuilt whenever the UIDocument is enabled again, so the layers are checked every time they are needed.
        VisualElement EnsureLayer()
        {
            if (document == null) document = GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            if (layer == null || layer.parent != root || hudLayer == null || hudLayer.parent != root)
            {
                var theme = Resources.Load<StyleSheet>(ThemeResource);
                if (theme != null) root.styleSheets.Add(theme);
                else Debug.LogWarning("[UI] Missing Resources/" + ThemeResource + ".uss");

                // The HUD sits under the menus, so an open menu always covers it.
                hudLayer = NewLayer("hud-layer");
                layer = NewLayer("ui-layer");
                layer.AddToClassList("ui-layer");
                hudLayer.AddToClassList("ui-layer");
                root.Add(hudLayer);
                root.Add(layer);
            }
            return layer;
        }

        static VisualElement NewLayer(string name)
        {
            var el = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            el.style.position = Position.Absolute;
            el.style.left = 0; el.style.right = 0; el.style.top = 0; el.style.bottom = 0;
            return el;
        }
    }
}
