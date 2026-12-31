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

        /// <summary>True when the UI Toolkit HUD draws the quest tracker, toast, prompt, dialogue and health, so the old IMGUI/uGUI versions stay quiet.</summary>
        public static bool HudOwned { get { return Instance != null && Instance.useToolkitHud; } }

        [Tooltip("Keeps this object (and the UI Document on it) alive across scene loads, so every level has the same UI.")]
        public bool persistAcrossScenes = true;
        [Tooltip("Draws the quest tracker, toast, interact prompt, conversation box and health panel with UI Toolkit (Hud.uxml). Turn off to fall back to the old IMGUI/uGUI ones.")]
        public bool useToolkitHud = true;
        [Tooltip("The health bar stays hidden until the story sets this flag (a quest node's .Sets(flag)). Leave empty to always show it.")]
        public string showHealthWhenFlag = "hud_health";
        [Tooltip("Which corner the health / level / canister panel sits in, and how far in from that corner (x = from the side, y = from the top or bottom).")]
        public MapsUnity.HudCorner statusCorner = MapsUnity.HudCorner.BottomLeft;
        public Vector2 statusOffset = new Vector2(16f, 16f);
        [Tooltip("Folds the mission tab (under the minimap) out of the screen edge and back. The little handle next to it does the same with the mouse.")]
        public KeyCode missionTabKey = KeyCode.J;
        public KeyCode bagKey = KeyCode.I;
        [Tooltip("Switches to the next equipped canister. Keys 1, 2 and 3 pick a canister slot directly.")]
        public KeyCode cycleCanisterKey = KeyCode.Q;
        [Tooltip("Eats one of the food in the quick heal slot. On a controller this is D-pad down.")]
        public KeyCode quickHealKey = KeyCode.H;
        [Tooltip("Shortest time between two quick heals, so a double press doesn't eat two.")]
        public float quickHealCooldown = 1f;
        float nextQuickHeal;

        UiToolkitBackend backend;
        UiRouter router;
        GameEngine bound;
        HudPresenter hud;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            backend = GetComponent<UiToolkitBackend>();
            if (GetComponent<EnemyHud>() == null) gameObject.AddComponent<EnemyHud>();   // enemy health bars and damage numbers
            if (GetComponent<BossHud>() == null) gameObject.AddComponent<BossHud>();
            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);

          // UXML + USS (Resources paths) and the presenter that binds them. Add one line per migrated screen.
        backend.Register(UiPanelIds.Bag, "UI/InventoryScreen", new[] { "UI/InventoryScreenStyle" }, () => new InventoryPresenter());
        backend.Register(UiPanelIds.Stash, "UI/InventoryScreen", new[] { "UI/InventoryScreenStyle" }, () => new InventoryPresenter());
        backend.Register(UiPanelIds.Food, "UI/FoodScreen", new[] { "UI/InventoryScreenStyle", "UI/FoodScreenStyle" }, () => new FoodPresenter());
        backend.Register(UiPanelIds.Shop, "UI/ShopScreen", new[] { "UI/InventoryScreenStyle", "UI/ShopScreenStyle" }, () => new ShopPresenter());
        backend.Register(UiPanelIds.Craft, "UI/CraftScreen", new[] { "UI/CraftScreenStyle" }, () => new CraftPresenter());

           // The full map needs a visible, free mouse, the same as a menu.
          MapsUnity.MinimapHud.FullMapToggled += OnFullMapToggled;
        }

        /// <summary>Closes the bag or whatever panels are open.</summary>
        public void CloseAll() { if (router != null) router.CloseAll(); }

        void Update()
        {
            if (Time.timeScale == 0f) return;   // paused
            var e = EngineBootstrap.Engine;
            if (e != bound) Rebind(e);
            EnsureHud(e);
            if (hud != null) hud.Tick();
            if (router == null) return;

            router.Update();
            if ((Input.GetKeyDown(bagKey) || GamepadInput.Bag) && !MapsUnity.MinimapHud.FullMapOpen && !GameUnity.SkillTreeMenu.IsOpen) { if (router.AnyOpen) router.CloseTop(); else router.Open(UiPanelIds.Bag); }
            else if (Input.GetKeyDown(KeyCode.Escape) && !GameUnity.SkillTreeMenu.IsOpen) router.CloseTop();
            else if (router.AnyOpen && GamepadInput.Back) { GamepadInput.ClaimBack(); router.CloseTop(); }

            // Out in the world: pick which canister liquids go into (the loadout itself is only swapped at the stash).
            if (e != null && !router.AnyOpen && !MapsUnity.MinimapHud.FullMapOpen && !e.UiBlocking && !e.InteractionBusy && !e.Conversation.Active && !e.CutsceneActive)
            {
                if (!GameUnity.SkillTreeMenu.IsOpen && (Input.GetKeyDown(cycleCanisterKey) || GamepadInput.NextCanister)) e.CycleCanister();
                else if (Input.GetKeyDown(KeyCode.Z)) e.SelectCanister(0);
                else if (Input.GetKeyDown(KeyCode.X)) e.SelectCanister(1);
                else if (Input.GetKeyDown(KeyCode.C)) e.SelectCanister(2);

                if (!GameUnity.SkillTreeMenu.IsOpen && (Input.GetKeyDown(quickHealKey) || GamepadInput.QuickHeal)) QuickHeal(e);
            }
        }

        // Checks health first, so a press at full health doesn't waste food. The heal itself happens in OnDishEaten.
        void QuickHeal(GameEngine e)
        {
            if (Time.time < nextQuickHeal) return;
            var player = PlayerCombatLink.Combatant;
            if (player == null || !player.Health.IsAlive) return;
            if (!e.HasQuickHeal) { e.ShowToast("Pick a quick heal in your Bag, Food tab."); return; }
            if (player.Health.Fraction >= 1f) { e.ShowToast("You're already at full health."); return; }
            if (!e.EatQuickHeal()) { e.ShowToast("You're out of " + e.QuickHealName + "."); return; }
            nextQuickHeal = Time.time + quickHealCooldown;
            e.ShowToast("Ate " + e.QuickHealName + " (" + e.QuickHealCount + " left).");
        }

        // The HUD is mounted once per engine, and again if the UIDocument rebuilt its root (the old HUD went with it).
        void EnsureHud(GameEngine e)
        {
            if (e == null || !useToolkitHud) return;
            if (hud != null && hud.Root != null && hud.Root.panel != null) return;
            if (hud != null) { hud.Unbind(); hud = null; }

            var root = backend.MountHud("UI/Hud", new[] { "UI/HudStyle" });
            if (root == null) return;
            hud = new HudPresenter(showHealthWhenFlag, statusCorner, statusOffset, missionTabKey);
            hud.Bind(root, e);
        }

        void DropHud()
        {
            if (hud == null) return;
            hud.Unbind();
            backend.UnmountHud(hud.Root);
            hud = null;
        }

        void Rebind(GameEngine e)
        {
            DropHud();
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
            router.Register(UiPanelIds.Shop, ge => new ShopScreenModel(ge));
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
            DropHud();
            if (router != null) router.Dispose();   // closing the open screens also gives the mouse back (PanelClosed)
            if (Instance == this) Instance = null;
        }
    }
}
