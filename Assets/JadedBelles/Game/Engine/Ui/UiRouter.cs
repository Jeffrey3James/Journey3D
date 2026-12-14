using System;
using System.Collections.Generic;
using Interactions;

namespace GameCore.Ui
{
    /// <summary>
    /// Opens and closes screens, keeps the stack of what is open, and owns GameEngine.UiBlocking while it has anything open.
    /// It is plain C#: it never touches Unity or any UI system. Backends draw; models hold the state.
    /// Screens it has no factory for (Craft and Shop while they are still IMGUI) are ignored, so migrating is one screen at a time.
    /// </summary>
    public sealed class UiRouter : IDisposable
    {
        sealed class OpenPanel
        {
            public IUiModel Model;
            public IUiBackend Backend;
            public Action Close;
            public Action<string> Switch;
        }

        readonly GameEngine engine;
        readonly List<IUiBackend> backends = new List<IUiBackend>();
        readonly Dictionary<string, Func<GameEngine, IUiModel>> factories = new Dictionary<string, Func<GameEngine, IUiModel>>();
        readonly List<OpenPanel> stack = new List<OpenPanel>();

        public event Action<string> PanelOpened;
        public event Action<string> PanelClosed;

        public UiRouter(GameEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            this.engine = engine;
            engine.UiRequested += OnUiRequested;
        }

        public bool AnyOpen { get { return stack.Count > 0; } }

        public string TopPanelId { get { return stack.Count > 0 ? stack[stack.Count - 1].Model.PanelId : null; } }

        public bool IsOpen(string panelId)
        {
            for (int i = 0; i < stack.Count; i++) if (stack[i].Model.PanelId == panelId) return true;
            return false;
        }

        /// <summary>Add a backend. Earlier ones win; pass first:true to put it in front of the others.</summary>
        public void AddBackend(IUiBackend backend, bool first = false)
        {
            if (backend == null || backends.Contains(backend)) return;
            if (first) backends.Insert(0, backend); else backends.Add(backend);
        }

        public void RemoveBackend(IUiBackend backend)
        {
            for (int i = stack.Count - 1; i >= 0; i--) if (stack[i].Backend == backend) Close(stack[i].Model.PanelId);
            backends.Remove(backend);
        }

        public void Register(string panelId, Func<GameEngine, IUiModel> factory) { factories[panelId] = factory; }

        public bool Has(string panelId) { return factories.ContainsKey(panelId); }

        /// <summary>Opens a screen. False when it cannot: unknown id, no backend draws it, or the game is busy (conversation, cutscene, someone else's menu).</summary>
        public bool Open(string panelId)
        {
            Func<GameEngine, IUiModel> factory;
            if (!factories.TryGetValue(panelId, out factory)) return false;
            if (IsOpen(panelId)) return false;
            if (engine.CutsceneBusy || engine.Conversation.Active) return false;
            if (engine.UiBlocking && stack.Count == 0) return false;   // a menu the router does not own is open

            IUiBackend backend = null;
            for (int i = 0; i < backends.Count; i++) if (backends[i].Supports(panelId)) { backend = backends[i]; break; }
            if (backend == null) return false;

            var model = factory(engine);
            var open = new OpenPanel { Model = model, Backend = backend };
            open.Close = delegate { Close(model.PanelId); };
            model.CloseRequested += open.Close;
            var ui = model as UiModel;
            if (ui != null)
            {
                // A tab: the new screen opens on top first, then this one goes away, so the mouse and input never flicker back to the game.
                open.Switch = target => { if (Open(target)) Close(model.PanelId); };
                ui.SwitchRequested += open.Switch;
            }
            stack.Add(open);

            model.Opened();
            backend.Show(model);
            Sync();
            if (PanelOpened != null) PanelOpened(panelId);
            return true;
        }

        public void Close(string panelId)
        {
            for (int i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i].Model.PanelId != panelId) continue;
                var open = stack[i];
                stack.RemoveAt(i);
                open.Model.CloseRequested -= open.Close;
                var ui = open.Model as UiModel;
                if (ui != null && open.Switch != null) ui.SwitchRequested -= open.Switch;
                open.Backend.Hide(open.Model);
                open.Model.Closed();
                Sync();
                if (PanelClosed != null) PanelClosed(panelId);
                return;
            }
        }

        public void CloseTop() { if (stack.Count > 0) Close(TopPanelId); }

        public void CloseAll() { while (stack.Count > 0) CloseTop(); }

        public bool Toggle(string panelId)
        {
            if (IsOpen(panelId)) { Close(panelId); return false; }
            return Open(panelId);
        }

        /// <summary>Call once per frame. A cutscene or conversation that starts takes the screen: everything closes so input is given back.</summary>
        public void Update()
        {
            if (stack.Count > 0 && (engine.CutsceneBusy || engine.Conversation.Active)) { CloseAll(); return; }
            for (int i = stack.Count - 1; i >= 0; i--)
                if (i < stack.Count) stack[i].Model.Update();   // a model may close itself, so the bounds are re-checked
        }

        public void Dispose()
        {
            CloseAll();
            engine.UiRequested -= OnUiRequested;
        }

        void Sync() { engine.UiBlocking = stack.Count > 0; }

        // An interactable asked for a menu (the stash chest opens Stash). Menus without a factory here are still somebody else's.
        void OnUiRequested(UiPanel panel)
        {
            switch (panel)
            {
                case UiPanel.Stash: Open(UiPanelIds.Stash); break;
                case UiPanel.Shop: Open(UiPanelIds.Shop); break;
                case UiPanel.Craft: Open(UiPanelIds.Craft); break;
            }
        }
    }
}
