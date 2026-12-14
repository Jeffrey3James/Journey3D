using System;

namespace GameCore.Ui
{
    /// <summary>Ids of the screens the router knows. Strings, not an enum, so new screens (and new UI systems) never touch engine code.</summary>
    public static class UiPanelIds
    {
        public const string Bag = "bag";
        public const string Stash = "stash";
        public const string Shop = "shop";
        public const string Craft = "craft";
        public const string Food = "food";
    }

    /// <summary>
    /// What a screen IS, with no drawing in it: its state, its commands, and a Changed event.
    /// A backend (UI Toolkit, uGUI, IMGUI, a console test) reads it and draws it. Nothing here references any UI system.
    /// </summary>
    public interface IUiModel
    {
        string PanelId { get; }
        event Action Changed;          // state changed: the backend redraws
        event Action CloseRequested;   // the screen wants to go away (its Close button)
        void Opened();                 // router calls these; subscribe to engine events here, not in the constructor
        void Closed();
        void Update();                 // once per frame while open (a screen with a live timer refreshes here)
    }

    /// <summary>Convenience base: events plus overridable open/close hooks.</summary>
    public abstract class UiModel : IUiModel
    {
        public string PanelId { get; private set; }
        public event Action Changed;
        public event Action CloseRequested;
        /// <summary>The screen asks to be swapped for another one (a tab). The router opens the other and closes this one.</summary>
        public event Action<string> SwitchRequested;

        protected UiModel(string panelId) { PanelId = panelId; }

        public void Opened() { OnOpened(); }
        public void Closed() { OnClosed(); }
        protected virtual void OnOpened() { }
        protected virtual void OnClosed() { }
        public virtual void Update() { }

        protected void Raise() { if (Changed != null) Changed(); }
        public void RequestClose() { if (CloseRequested != null) CloseRequested(); }
        public void RequestSwitch(string panelId) { if (SwitchRequested != null) SwitchRequested(panelId); }
    }

    /// <summary>
    /// One way of putting screens on the display. The game can have several at once: the router asks them in order
    /// and the first one that Supports a panel draws it. That is how UI Toolkit, uGUI and the old IMGUI can coexist
    /// while screens move over one at a time, and how a different UI system gets dropped in later.
    /// </summary>
    public interface IUiBackend
    {
        string Name { get; }
        bool Supports(string panelId);
        void Show(IUiModel model);
        void Hide(IUiModel model);
    }
}
