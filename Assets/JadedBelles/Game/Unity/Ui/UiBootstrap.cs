using GameCore;
using GameCore.Ui;
using UnityEngine;

namespace GameUnity.Ui
{
    /// <summary>
    /// Connects the engine to the UI. Put it next to UiToolkitBackend and the UIDocument; it can live in a scene or persist across scenes.
    /// It follows EngineBootstrap.Engine: if the engine is replaced (new scene, load game) the router is rebuilt for the new one.
    /// To migrate another screen: write its model (GameCore.Ui), its UXML/USS, a presenter, then register all three below.
    /// </summary>
    [RequireComponent(typeof(UiToolkitBackend))]
    [DefaultExecutionOrder(-500)]
    public sealed class UiBootstrap : MonoBehaviour
    {
        public static UiBootstrap Instance { get; private set; }
        public static UiRouter Router { get { return Instance != null ? Instance.router : null; } }

        /// <summary>True when this UI draws the panel, so an older IMGUI menu for it should stay closed.</summary>
        public static bool Owns(string panelId) { return Router != null && Router.Has(panelId); }

        [Tooltip("Keeps this object (and the UI Document on it) alive across scene loads, so every level has the same UI.")]
        public bool persistAcrossScenes = true;
        public KeyCode bagKey = KeyCode.I;
        [Tooltip("Switches to the next equipped canister. Keys 1, 2 and 3 pick a canister slot directly.")]
        public KeyCode cycleCanisterKey = KeyCode.Q;

        UiToolkitBackend backend;
        UiRouter router;
        GameEngine bound;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            backend = GetComponent<UiToolkitBackend>();
            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);

            // UXML + USS (Resources paths) and the presenter that binds them. Add one line per migrated screen.
            backend.Register(UiPanelIds.Bag, "UI/InventoryScreen", new[] { "UI/InventoryScreen" }, () => new InventoryPresenter());
            backend.Register(UiPanelIds.Stash, "UI/InventoryScreen", new[] { "UI/InventoryScreen" }, () => new InventoryPresenter());
            backend.Register(UiPanelIds.Food, "UI/FoodScreen", new[] { "UI/InventoryScreen", "UI/FoodScreen" }, () => new FoodPresenter());
            // One screen for every crafting table: the table's own layout (UXML) is loaded into this shell by the presenter.
            backend.Register(UiPanelIds.Craft, "UI/CraftScreen", new[] { "UI/CraftScreen" }, () => new CraftPresenter());

            // The full map needs a visible, free mouse, the same as a menu.
            MapsUnity.MinimapHud.FullMapToggled += OnFullMapToggled;
        }

        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e != bound) Rebind(e);
            if (router == null) return;

            router.Update();
            if (Input.GetKeyDown(bagKey) && !MapsUnity.MinimapHud.FullMapOpen) { if (router.AnyOpen) router.CloseTop(); else router.Open(UiPanelIds.Bag); }
            else if (Input.GetKeyDown(KeyCode.Escape)) router.CloseTop();

            // Out in the world: pick which canister liquids go into (the loadout itself is only swapped at the stash).
            if (e != null && !router.AnyOpen && !MapsUnity.MinimapHud.FullMapOpen && !e.UiBlocking && !e.InteractionBusy && !e.Conversation.Active && !e.CutsceneActive)
            {
                if (Input.GetKeyDown(cycleCanisterKey)) e.CycleCanister();
                else if (Input.GetKeyDown(KeyCode.Alpha1)) e.SelectCanister(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) e.SelectCanister(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) e.SelectCanister(2);
            }
        }

        void Rebind(GameEngine e)
        {
            if (router != null) router.Dispose();
            router = null;
            if (bound != null) bound.DishEaten -= OnDishEaten;
            bound = e;
            if (e == null) return;
            e.DishEaten += OnDishEaten;

            router = new UiRouter(e);
            router.AddBackend(backend);
            router.Register(UiPanelIds.Bag, ge => new InventoryScreenModel(ge, false));
            router.Register(UiPanelIds.Stash, ge => new InventoryScreenModel(ge, true));
            router.Register(UiPanelIds.Food, ge => new FoodScreenModel(ge));
            router.Register(UiPanelIds.Craft, ge => new CraftScreenModel(ge, ge.ActiveStationId, ge.ActiveStationType));
            router.PanelOpened += id => SetMenuMode(true);
            router.PanelClosed += id => { if (!router.AnyOpen && !MapsUnity.MinimapHud.FullMapOpen) SetMenuMode(false); };
        }

        // Eating a dish heals the player. The engine only announces it; the player's health lives on PlayerCombat (2D) or PlayerCombat3D.
        void OnDishEaten(CraftingSystem.Cooking.Kitchen.Dish dish)
        {
            var player = PlayerCombatLink.Combatant;
            if (player != null) player.Health.Heal(dish.Heal);
        }

        // A menu needs a visible, free mouse. Same thing the old IMGUI menus did: tell the 3D input to stand down and unlock the cursor.
        void SetMenuMode(bool open)
        {
            PlayerInputSource3D.MenuOpen = open;
            var src = FindObjectOfType<PlayerInputSource3D>();
            if (src == null) return;                                   // 2D scenes keep the mouse as it is
            if (open) PlayerInputSource3D.ApplyCursor(false);
            else if (src.lockCursor) PlayerInputSource3D.ApplyCursor(true);
        }

        // Opening or closing the full map frees or re-grabs the mouse; a menu that is still open keeps it free.
        void OnFullMapToggled(bool open)
        {
            SetMenuMode(open || (router != null && router.AnyOpen));
        }

        void OnDestroy()
        {
            MapsUnity.MinimapHud.FullMapToggled -= OnFullMapToggled;
            if (router != null) router.Dispose();   // closing the open screens also gives the mouse back (PanelClosed)
            if (Instance == this) Instance = null;
        }
    }
}
