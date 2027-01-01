using Characters;
using CraftingSystem;
using Conversations;
using GameModel;
using Gestures;
using Interactions;
using Quests;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using GW = global::Game.Weapons;
using GB = global::Game.WeaponBridge;
using CK = CraftingSystem.Cooking.Kitchen;
using CL = CraftingSystem.Cooking.Liquids;
using CF = CraftingSystem.Cooking.Food;

namespace GameCore
{
  /// <summary>
  /// Plain data for saving. Every field is something JsonUtility can write (numbers, strings, guids, lists of those and
  /// [Serializable] classes), and a self-test checks that. Items are saved by guid (Item.Uid), not as Item objects or strings.
  /// </summary>
  [Serializable]
  public sealed class EngineSave
    {
        public QuestSave Quests;
        public string TrackedSideQuest;                             // empty = following the main quest
        public List<string> Flags = new List<string>();
        public List<SerializableGuid> ItemIds = new List<SerializableGuid>();       // what is in the bag: item guid ...
        public List<int> ItemCounts = new List<int>();                              // ... and how many
        public List<SerializableGuid> PendingIds = new List<SerializableGuid>();    // items that did not fit in the bag and are waiting for room
        public List<int> PendingCounts = new List<int>();
        public GB.WeaponLinkSave Gear = new GB.WeaponLinkSave();   // level / rarity / rolled bonuses of the weapons the player owns
        public int Gold;
        public List<int> WornSlots = new List<int>();              // armor currently worn: slot (InventorySystem.ArmorSlot as a number) ...
        public List<SerializableGuid> WornItems = new List<SerializableGuid>();   // ... and the item guid in it
        public List<string> UsedInteractables = new List<string>();
        public List<string> OpeningIds = new List<string>();       // doors, gates and windows: id ...
        public List<bool> OpeningOpen = new List<bool>();          // ... is it open ...
        public List<bool> OpeningLocked = new List<bool>();        // ... and is it still locked
        public List<bool> CanisterUnlocked = new List<bool>();     // one entry per canister slot
        public List<SerializableGuid> CanisterEquipped = new List<SerializableGuid>(); // item guid per slot, Empty = no canister
        public int CanisterActive;                                 // the selected canister slot
        public List<SerializableGuid> CanisterContentIds = new List<SerializableGuid>();   // canisters that hold something: item guid ...
        public List<string> CanisterLiquids = new List<string>();      // ... liquid id ...
        public List<int> CanisterQualities = new List<int>();          // ... WaterQuality as a number ...
        public List<int> CanisterUnits = new List<int>();              // ... and how many units
        public List<SerializableGuid> StashItems = new List<SerializableGuid>();   // stash contents: item guid ...
        public List<int> StashCounts = new List<int>();            // ... and how many
        public List<string> FoodRecipes = new List<string>();      // carried dishes: recipe id ...
        public List<string> FoodNames = new List<string>();        // ... name ...
        public List<int> FoodQualities = new List<int>();          // ... WaterQuality as a number ...
        public List<int> FoodHeals = new List<int>();              // ... and how much it heals
        public string QuickHealRecipe;                             // empty = nothing in the quick heal slot
        public string QuickHealName;
        public int QuickHealQuality;
    }

    /// <summary>
    /// The whole engine in one object, with no UnityEngine anywhere. Create it, add your content, call StartGame(),
    /// then call Tick() and Interact() from your game loop and listen to the events.
    /// </summary>
    public sealed partial class GameEngine
    {
        /// <summary>Every item type that can exist. Content registers extra ones here; anything unknown is auto-registered as Misc.</summary>
        public readonly InventorySystem.ItemDatabase ItemDb = new InventorySystem.ItemDatabase();
        /// <summary>THE bag, gold and worn armor. Quests, conversations, crafting and shops all read and write this one container.</summary>
        public readonly InventorySystem.PlayerInventory Inventory;
        public readonly GameFacts Facts;
        /// <summary>Weapon data (damage, combos). The bag only holds weapon ITEMS; Gear ties each one to a WeaponInstance.</summary>
        public readonly GW.WeaponDatabase WeaponDb = new GW.WeaponDatabase();
        /// <summary>Keeps the bag and the weapon system in step: items in the bag are weapon instances, equip/unequip move them.
        /// Set Gear.Player to your player's WeaponController so saves keep what is equipped.</summary>
        public readonly GB.WeaponLink Gear;

        /// <summary>Vendors by id. "blacksmith" is a sample from GameItems; add your own with RegisterShop.</summary>
        public readonly Dictionary<string, InventorySystem.Market> Shops = new Dictionary<string, InventorySystem.Market>();
        /// <summary>Liquid sources by id: a well, a cow. A Draw interactable looks its supply up here. Add yours with RegisterSupply.</summary>
        public readonly Dictionary<string, CraftingSystem.Cooking.Liquids.LiquidSupply> Supplies = new Dictionary<string, CraftingSystem.Cooking.Liquids.LiquidSupply>();
        /// <summary>What is inside each canister item. The canister in the selected loadout slot is ActiveCanister.</summary>
        public readonly CanisterBank CanisterContents = new CanisterBank();
        /// <summary>The cooking state of every stove used so far, by interactable id. Get one with GetStove.</summary>
        public readonly Dictionary<string, CK.Stove> Stoves = new Dictionary<string, CK.Stove>();
        /// <summary>Id of the interactable whose panel was opened last (the stove the Craft panel is about). Null before any.</summary>
        public string ActiveStationId { get; private set; }
        /// <summary>Which KIND of table the Craft panel is about ("stove", "workbench", "alchemy"): the OpenAction's target, else the table's own id.</summary>
        public string ActiveStationType { get; private set; }
        /// <summary>The kinds of crafting table: their layout, slots and rules. Register your own; see GameCore.Ui.CraftStationDefaults.</summary>
        public readonly GameCore.Ui.CraftStationBook Stations = new GameCore.Ui.CraftStationBook();
        /// <summary>Cooked dishes the player carries (each keeps its quality).</summary>
        public readonly CF.FoodInventory Food = new CF.FoodInventory(30);
        /// <summary>The shop whose panel is open right now (null when none). Set when the player uses a Shop interactable.</summary>
        public InventorySystem.Market ActiveShop { get; private set; }
        public readonly QuestManager Quests;
        public readonly QuestTracking Tracking;
        public readonly ConversationRunner Conversation;
        public readonly InteractionSystem Interactions = new InteractionSystem();
        public readonly GestureRecognizer<int> Gestures = new GestureRecognizer<int>();
        public readonly Dictionary<ConversationId, ConversationDef> ConversationLibrary = new Dictionary<ConversationId, ConversationDef>();
        /// <summary>Every recipe: plain ones, cooked ones (CraftingSystem.Cooking) and later armor, weapons, potions. Every Stove reads this same book.</summary>
        public readonly RecipeBook Recipes = new RecipeBook();

        /// <summary>Set true while a menu is open so the player controller stops reading movement.</summary>
        bool uiBlocking;
        /// <summary>True while a menu is open or a cutscene is playing or waiting to play, or an interruption is about to start
        /// its conversation. The player controller, interact button and gestures all stand down while this is true.</summary>
        public bool UiBlocking { get { return uiBlocking || CutsceneBusy || InterruptStarting; } set { uiBlocking = value; } }

        public static readonly string[] SlotNames = { "swipe", "v", "l", "z" };

        public event Action<string> Toast;                       // short in-world hints ("Dad: Kid! Got a minute?")
        public event Action<QuestNode, Reward> RewardGranted;    // XP, Story... (Item rewards are already added to Facts)
        public event Action<int> SlotGestured;                   // recognized pattern -> ability slot
        public event Action<Item, int> ItemOverflow;             // item, how many did not fit in the bag
        public event Action<string> CutsceneRequested;           // show this cutscene now; call CutsceneFinished when it ends
        public event Action<string, bool> CutsceneEnded;         // cutscene id, was it skipped
        /// <summary>A door, gate or window refused to open (locked, needs its key, wrong code). The Unity side plays the rattle and the locked sound from this.</summary>
        public event Action<Interactable, OpenResult> OpeningRefused;
        public event Action<Interactable> PasscodeRequested;     // a door needs a code: show a keypad, then call SubmitPasscode(id, code)
        public event Action<UiPanel> UiRequested;                // an interactable asked for a menu (the stove opens Craft)
        public event Action<Interactable, CraftingSystem.Cooking.Liquids.LiquidDraw> LiquidDrawn;   // the player drew liquid from a reservoir (what was actually taken)

        /// <summary>Return true to swallow a recognized pattern (the tutorial uses this: strokes wash dishes instead of casting).</summary>
        public Func<int, bool> GestureInterceptor;

    public GameEngine(QuestNodeDef rootQuest, int bagCapacity = 30, int startingGold = 0)
        {
            GameItems.Register(ItemDb);
            Inventory = new InventorySystem.PlayerInventory(ItemDb, bagCapacity, startingGold);
            Facts = new GameFacts(ItemDb, Inventory);
            Gear = new GB.WeaponLink(Inventory, ItemDb, WeaponDb);
            GameItems.RegisterWeapons(WeaponDb, Gear);
            RegisterShop("blacksmith", GameItems.CreateBlacksmith(ItemDb));

            Quests = new QuestManager(rootQuest);
            Tracking = new QuestTracking(Quests);
            Quests.StateChanged += OnQuestStateChanged;
            Conversation = new ConversationRunner(new Host(this));

            Interactions.Gate = IsAvailable;
            Interactions.Interacted += OnInteracted;
            Interactions.Rejected += delegate (Interactable it) { if (Toast != null) Toast("Not now."); };

            Quests.StateChanged += OnQuestState;
            Quests.RewardGranted += OnReward;
            Quests.StateChanged += OnQuestStepXp;
            InitInterrupts();

            GameCore.Ui.CraftStationDefaults.RegisterAll(Stations);
            RegisterDefaultGestures();
        }

        // ------------------------------------------------------------------ lifecycle

        public void StartGame() { Quests.Start(); }

        public void ShowToast(string message) { if (Toast != null) Toast(message); }

        public void Tick(float dt, float playerX, float playerY)
        {
            lastPlayerX = playerX;
            lastPlayerY = playerY;
            Interactions.Update(playerX, playerY);

            foreach (var supply in Supplies.Values) supply.Tick(dt);
            foreach (var stove in Stoves.Values) stove.Tick(dt);

            PumpCutscenes();
            PumpInterrupts();

            // Rewards that did not fit earlier are handed over as soon as the bag has room.
            if (Facts.HasPending && Facts.DeliverPending() > 0) ShowToast("Picked up the items that didn't fit.");
        }

        /// <summary>
        /// Mode-aware tick: pass the player's full position. The ground plane the interactions live on is (x, y) for the 2D
        /// controller and (x, z) for the 3D one.
        /// </summary>
        public void Tick(float dt, float playerX, float playerY, float playerZ)
        {
            Tick(dt, playerX, controllerMode == ControllerMode.ThirdPerson3D ? playerZ : playerY);
        }

        // ------------------------------------------------------------------ controller mode

        ControllerMode controllerMode = ControllerMode.TopDown2D;

        /// <summary>Fires when ControllerMode actually changes. The scene-side ControllerModeSelector listens to it.</summary>
        public event Action<ControllerMode> ControllerModeChanged;

        /// <summary>
        /// The toggle: which pure C# controller engine the player runs on. TopDown2D uses PlayerCore on the screen X/Y plane,
        /// ThirdPerson3D uses PlayerCore3D on world X/Z. Interactions measure distance on that same ground plane.
        /// </summary>
        public ControllerMode ControllerMode
        {
            get { return controllerMode; }
            set
            {
                if (controllerMode == value) return;
                controllerMode = value;
                if (ControllerModeChanged != null) ControllerModeChanged(value);
            }
        }

        /// <summary>A fresh player controller core for the current mode.</summary>
        public ICharacterCore CreatePlayerCore() { return ControllerFactory.Create(controllerMode); }

        /// <summary>One button for everything: advances a conversation if one is open, otherwise uses the target.</summary>
        public bool Interact()
        {
            if (Conversation.Active) { Conversation.Advance(); return true; }
            if (InteractionBusy) return true;   // one at a time
            return Interactions.Interact();
        }

        // ------------------------------------------------------------------ content

        public void Register(ConversationDef conversation)
        {
            if (ConversationLibrary.ContainsKey(conversation.Id))
                throw new InvalidOperationException("A conversation with id '" + conversation.Id + "' is already registered.");
            ConversationLibrary[conversation.Id] = conversation;
        }

        public bool HasConversation(ConversationId id) { return ConversationLibrary.ContainsKey(id); }

        public bool StartConversation(ConversationId id)
        {
            ConversationDef def;
            return ConversationLibrary.TryGetValue(id, out def) && Conversation.Start(def);
        }

        public void RaiseQuestEvent(string type, string key, int amount = 1) { Quests.Raise(type, key, amount); }

        /// <summary>Item pickup: adds it to the bag and tells the quests (rabbit meat, herbs...).</summary>
        /// <returns>How many did NOT fit (0 = everything was picked up).</returns>
        public int GiveLoot(Item item, int amount = 1)
        {
            if (item.IsStoryOnly)
            {
                Facts.SetFlag("has_" + item.Id);
                Quests.Raise(ConditionTypes.Collect, item.GetId(), amount);
                return 0;
            }
            int left = Facts.Give(item, amount);
            int added = amount - left;
            if (added > 0) Quests.Raise(ConditionTypes.Collect, item.GetId(), added);
            if (left > 0) ReportOverflow(item, left, false);
            return left;
        }

        /// <summary>Quest rewards and conversation gifts: never lost. What does not fit is held until the bag has room.</summary>
        void GrantItem(Item item, int amount)
        {
            int left = Facts.Give(item, amount);
            if (left > 0) ReportOverflow(item, left, true);
        }

        void ReportOverflow(Item item, int left, bool held)
        {
            if (held) Facts.HoldForLater(item, left);
            if (ItemOverflow != null) ItemOverflow(item, left);
            ShowToast("Bag full: " + item.Name + (held ? " (waiting for room)" : " left behind"));
        }

        // ------------------------------------------------------------------ interactables that come and go with scenes
        //
        // Scene content is registered when its scene loads and removed when it unloads (see SceneInteractableSync).
        // A used one-shot interactable stays used while its scene is away, and across a save.

        readonly HashSet<string> usedWhileAway = new HashSet<string>();
        readonly Dictionary<string, OpeningState> openingsWhileAway = new Dictionary<string, OpeningState>();   // open / locked, same idea as used

        /// <summary>Registers an interactable (from a scene that just loaded). A one-shot that was already used stays used.</summary>
        public Interactable AddInteractable(Interactable it)
        {
            if (it == null) throw new ArgumentNullException("it");
            Interactions.Register(it);
            if (usedWhileAway.Contains(it.Id)) it.Used = true;
            OpeningState remembered;
            var door = it.Action as OpeningAction;
            if (door != null && openingsWhileAway.TryGetValue(it.Id, out remembered)) door.Opening.Restore(remembered);
            return it;
        }

        /// <summary>Removes an interactable (its scene unloaded). Returns false if there was none with that id.</summary>
        public bool RemoveInteractable(string id)
        {
            var it = Interactions.Get(id);
            if (it == null) return false;
            if (it.Used) usedWhileAway.Add(id);
            var door = it.Action as OpeningAction;
            if (door != null) openingsWhileAway[id] = door.Opening.State;
            return Interactions.Remove(id);
        }

        // ------------------------------------------------------------------ cutscenes
        //
        //   anything (quest, conversation, interactable, your code)  ->  PlayCutscene("id")
        //   next Tick, once no conversation is running                ->  CutsceneRequested("id")   (the view layer plays it)
        //   the view layer, when it ends                              ->  CutsceneFinished("id", skipped)
        //   the engine: sets the "seen" flag, raises a Cutscene quest event, and gives the player control back.
        // With no view layer listening (tests, console) a cutscene counts as skipped at once, so quests never hang.

        const string SeenPrefix = "cutscene:";
        readonly Queue<string> cutsceneQueue = new Queue<string>();
        readonly List<CutsceneTrigger> cutsceneTriggers = new List<CutsceneTrigger>();
        string currentCutscene;

        sealed class CutsceneTrigger
        {
            public string NodeId;
            public NodeState State;
            public string CutsceneId;
            public bool Once;
        }

        /// <summary>True while a cutscene is on screen.</summary>
        public bool CutsceneActive { get; private set; }

        /// <summary>True while one is on screen or queued. Input is blocked for all of it (see UiBlocking).</summary>
        public bool CutsceneBusy { get { return CutsceneActive || cutsceneQueue.Count > 0; } }

        public string CurrentCutscene { get { return currentCutscene; } }

        /// <summary>The flag set when a cutscene finishes. Conversations can test it: Condition.HasFlag(new Flag("cutscene:intro")).</summary>
        public bool HasSeenCutscene(string id) { return Facts.HasFlag(SeenPrefix + id); }

        /// <summary>Asks for a cutscene. It plays on the next Tick, after any conversation has ended. Several requests play in order.</summary>
        public void PlayCutscene(string id)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A cutscene needs an id.", "id");
            cutsceneQueue.Enqueue(id);
        }

        /// <summary>No-code trigger: plays the cutscene when a quest node enters the given state (usually Active or Completed).
        /// With once = true it plays only the first time, so reloading a save never replays it.</summary>
        public void PlayCutsceneWhen(QuestId questNode, NodeState state, string cutsceneId, bool once = true)
        {
            PlayCutsceneWhen(questNode.Value, state, cutsceneId, once);
        }

        /// <summary>The same by plain text (older content, tests).</summary>
        public void PlayCutsceneWhen(string questNodeId, NodeState state, string cutsceneId, bool once = true)
        {
            if (string.IsNullOrEmpty(questNodeId)) throw new ArgumentException("A quest node id is required.", "questNodeId");
            if (string.IsNullOrEmpty(cutsceneId)) throw new ArgumentException("A cutscene id is required.", "cutsceneId");
            cutsceneTriggers.Add(new CutsceneTrigger { NodeId = questNodeId, State = state, CutsceneId = cutsceneId, Once = once });

            var node = Quests.Get(questNodeId);
            if(node != null && node.State == state && !(once && HasSeenCutscene(cutsceneId)))
              PlayCutscene(cutsceneId);
    }

        /// <summary>Called by the view layer when the cutscene it was asked to play has ended.</summary>
        public void CutsceneFinished(string id, bool skipped)
        {
            if (!CutsceneActive || id != currentCutscene) return;
            FinishCutscene(id, skipped);
        }

        void FinishCutscene(string id, bool skipped)
        {
            CutsceneActive = false;
            currentCutscene = null;
            Facts.SetFlag(SeenPrefix + id);
            if (CutsceneEnded != null) CutsceneEnded(id, skipped);
            Quests.Raise(ConditionTypes.Cutscene, id);
        }

        void PumpCutscenes()
        {
            if (CutsceneActive || cutsceneQueue.Count == 0 || Conversation.Active || InteractionBusy) return;
            string id = cutsceneQueue.Dequeue();
            CutsceneActive = true;
            currentCutscene = id;
            if (CutsceneRequested == null) FinishCutscene(id, true);
            else CutsceneRequested(id);
        }

        void OnQuestStateChanged(QuestNode node, NodeState old, NodeState now)
        {
            for (int i = 0; i < cutsceneTriggers.Count; i++)
            {
                var trigger = cutsceneTriggers[i];
                if (trigger.NodeId != node.Id || trigger.State != now) continue;
                if (trigger.Once && HasSeenCutscene(trigger.CutsceneId)) continue;
                PlayCutscene(trigger.CutsceneId);
            }
        }

        // ------------------------------------------------------------------ shops

        public void RegisterShop(string id, InventorySystem.Market market)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A shop needs an id.", "id");
            if (market == null) throw new ArgumentNullException("market");
            Shops[id] = market;
        }

        // ------------------------------------------------------------------ canisters and stoves

        /// <summary>The canister in the selected loadout slot, or null when that slot has none. Liquid is drawn into it and poured out of it.</summary>
        public CL.Canister ActiveCanister { get { return CanisterContents.For(Inventory.Canisters.ActiveItemId); } }

        /// <summary>Makes the canister in a loadout slot the active one. False if the slot is locked or has no canister.</summary>
        public bool SelectCanister(int slot)
        {
            var canisters = Inventory.Canisters;
            if (!canisters.IsUnlocked(slot)) { ShowToast("That canister slot is still locked."); return false; }
            if (canisters.Get(slot) == null) { ShowToast("There is no canister in that slot."); return false; }
            canisters.SelectSlot(slot);
            ShowToast(ActiveCanisterSummary());
            return true;
        }

        /// <summary>Switches to the next equipped canister (the one before it with a negative step). False if there is nothing else to switch to.</summary>
        public bool CycleCanister(int step = 1)
        {
            var canisters = Inventory.Canisters;
            int count = InventorySystem.CanisterLoadout.SlotCount;
            step = step < 0 ? -1 : 1;
            for (int i = 1; i < count; i++)
            {
                int slot = ((canisters.ActiveSlot + step * i) % count + count) % count;
                if (canisters.IsUnlocked(slot) && canisters.Get(slot) != null) return SelectCanister(slot);
            }
            ShowToast("You have no other canister to switch to.");
            return false;
        }

        /// <summary>One line about the active canister for a HUD or toast: "Canister: Jar One (Clean Water 1/2)". Null when none is selected.</summary>
        public string ActiveCanisterSummary()
        {
            string id = Inventory.Canisters.ActiveItemId;
            return id == null ? null : "Canister: " + CanisterLabel(id);
        }

        /// <summary>"Jar One (empty)" or "Jar One (Clean Water 1/2)".</summary>
        public string CanisterLabel(string itemId)
        {
            var def = ItemDb.Get(itemId);
            return (def != null ? def.Name : itemId) + " (" + CanisterContentsText(itemId) + ")";
        }

        /// <summary>What is inside a canister: "empty" or "Clean Water 1/2".</summary>
        public string CanisterContentsText(string itemId)
        {
            var held = CanisterContents.For(itemId);
            if (held == null || held.IsEmpty) return "empty";
            return held.Quality + " " + held.Liquid.Name + " " + held.Units + "/" + CL.Canister.MaxUnits;
        }

        /// <summary>The cooking state of one stove. Made the first time it is asked for, so any stove interactable works with no setup.</summary>
        public CK.Stove GetStove(string interactableId)
        {
            if (string.IsNullOrEmpty(interactableId)) throw new ArgumentException("A stove needs an id.", "interactableId");
            CK.Stove stove;
            if (!Stoves.TryGetValue(interactableId, out stove))
            {
                stove = new CK.Stove(Recipes, CL.BoilSchedule.Default);
                Stoves[interactableId] = stove;
            }
            return stove;
        }

        /// <summary>The stove behind the Craft panel that is open (see ActiveStationId), or null before any panel opened.</summary>
        public CK.Stove ActiveStove { get { return string.IsNullOrEmpty(ActiveStationId) ? null : GetStove(ActiveStationId); } }

        /// <summary>Takes what a stove has finished (or throws out what burnt). Returns what to tell the player, or null.</summary>
        public string TakeFromStove(string stoveId)
        {
            var stove = GetStove(stoveId);
            if (stove.Phase == CK.StovePhase.Done && Food.IsFull)
            {
                ShowToast("Your food pocket is full.");
                return null;
            }
            CK.Dish dish;
            switch (stove.Take(out dish))
            {
                case CK.TakeResult.Served:
                    Food.TryAdd(dish);
                    ShowToast(dish.Name + " added to your food (Bag, Food tab).");
                    Quests.Raise(TutorialEvents.Craft, dish.RecipeId, 1);
                    return "Served " + dish.Name + " (" + dish.Quality + ", heals " + dish.Heal + ").";
                case CK.TakeResult.Burnt: return "It burned to a crisp. You throw it out.";
                case CK.TakeResult.NotReady: return "It isn't done yet.";
                default: return null;
            }
        }

        /// <summary>Raised when the player eats a dish from the food screen. The game applies the heal (see UiBootstrap).</summary>
        public event Action<CK.Dish> DishEaten;

        /// <summary>Eats a dish the player is carrying: removes it from the food pocket and raises DishEaten. False if it isn't there.</summary>
        public bool EatDish(CK.Dish dish)
        {
            if (dish == null || !Food.Remove(dish)) return false;
            if (DishEaten != null) DishEaten(dish);
            return true;
        }

        /// <summary>Pours one unit from the selected canister into a stove. Tells the player when it can't. The crafting panel's Pour button calls this.</summary>
        public CK.PourResult PourIntoStove(string stoveId)
        {
            var canister = ActiveCanister;
            if (canister == null)
            {
                ShowToast("You have no canister selected.");
                return CK.PourResult.CanisterEmpty;
            }
            var result = GetStove(stoveId).PourFrom(canister);
            switch (result)
            {
                case CK.PourResult.CanisterEmpty: ShowToast("Your canister is empty."); break;
                case CK.PourResult.Busy: ShowToast("The stove is busy."); break;
                case CK.PourResult.Mismatch: ShowToast("That won't mix with what is already in the pot."); break;
                case CK.PourResult.Enough: ShowToast("The pot has enough liquid."); break;
            }
            return result;
        }

        // ------------------------------------------------------------------ liquid supplies

        /// <summary>Adds (or replaces) the supply an interactable draws from. Use the interactable's own id unless Draw(id) names another.</summary>
        public void RegisterSupply(string id, CraftingSystem.Cooking.Liquids.LiquidSupply supply)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A liquid supply needs an id.", "id");
            if (supply == null) throw new ArgumentNullException("supply");
            Supplies[id] = supply;
        }

        /// <summary>Adds the supply only when nothing is registered under that id yet. A scene that comes back keeps what is left in its cow.</summary>
        public bool TryRegisterSupply(string id, CraftingSystem.Cooking.Liquids.LiquidSupply supply)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A liquid supply needs an id.", "id");
            if (supply == null) throw new ArgumentNullException("supply");
            if (Supplies.ContainsKey(id)) return false;
            Supplies[id] = supply;
            return true;
        }

        public void CloseShop() { ActiveShop = null; }

        /// <summary>Buys from the open shop into the bag. Tells the player when it fails.</summary>
        public InventorySystem.TradeResult Buy(string itemId, int quantity = 1)
        {
            if (ActiveShop == null) return InventorySystem.TradeResult.UnknownItem;
            var r = ActiveShop.TryBuy(Inventory, itemId, quantity);
            ReportTrade(r, itemId, "Bought ");
            return r;
        }

        /// <summary>Sells bag items to the open shop for gold.</summary>
        public InventorySystem.TradeResult Sell(string itemId, int quantity = 1)
        {
            if (ActiveShop == null) return InventorySystem.TradeResult.UnknownItem;
            var r = ActiveShop.TrySell(Inventory, itemId, quantity);
            ReportTrade(r, itemId, "Sold ");
            return r;
        }

        void ReportTrade(InventorySystem.TradeResult result, string itemId, string verb)
        {
            var def = ItemDb.Get(itemId);
            string name = def != null ? def.Name : itemId;
            switch (result)
            {
                case InventorySystem.TradeResult.Success: ShowToast(verb + name + "."); break;
                case InventorySystem.TradeResult.NotEnoughGold: ShowToast("Not enough gold for " + name + "."); break;
                case InventorySystem.TradeResult.BagFull: ShowToast("Your bag is full."); break;
                case InventorySystem.TradeResult.OutOfStock: ShowToast("Sold out."); break;
                case InventorySystem.TradeResult.MarketWontBuy: ShowToast("They won't buy that."); break;
                case InventorySystem.TradeResult.NotEnoughItems: ShowToast("You don't have that."); break;
                default: break;
            }
        }

        // ------------------------------------------------------------------ crafting

        RecipeBase FindRecipe(string id) { return Recipes.Get(id); }

        public bool CanCraft(string recipeId)
        {
            var r = FindRecipe(recipeId);
            if (r == null) return false;
            if (!string.IsNullOrEmpty(r.QuestNodeId))
            {
                var n = Quests.Get(r.QuestNodeId);
                if (n == null || (n.State != NodeState.Active && n.State != NodeState.Available)) return false;
            }
            foreach (var kv in r.Needs) if (Facts.Count(kv.Key) < kv.Value) return false;
            return true;
        }

        public bool Craft(string recipeId)
        {
            if (!CanCraft(recipeId)) return false;
            var r = FindRecipe(recipeId);
            if (!string.IsNullOrEmpty(r.QuestNodeId)) Quests.Pursue(r.QuestNodeId); // choosing a side dish IS the pursuit
            foreach (var kv in r.Needs) Facts.Take(kv.Key, kv.Value);
            foreach (var kv in r.Gives) GrantItem(kv.Key, kv.Value);   // what it makes; never lost (held if the bag is full)
            Quests.Raise(TutorialEvents.Craft, r.Id, 1);
            return true;
        }

        // ------------------------------------------------------------------ gestures

        /// <summary>Hand over a finished stroke (screen points). Fires SlotGestured on a match.</summary>
        public GestureResult<int> SubmitStroke(IList<GPoint> stroke)
        {
            var r = Gestures.Recognize(stroke);
            if (r.Matched)
            {
                bool handled = GestureInterceptor != null && GestureInterceptor(r.Payload);
                if (!handled && SlotGestured != null) SlotGestured(r.Payload);
            }
            return r;
        }

        void RegisterDefaultGestures()
        {
            Gestures.MinScore = 0.75f;
            Gestures.Register("swipe", Pts(0, 0, 100, 0), 0);
            Gestures.Register("v", Pts(0, 100, 50, 0, 100, 100), 1);
            Gestures.Register("l", Pts(0, 100, 0, 0, 60, 0), 2);
            Gestures.Register("z", Pts(0, 100, 100, 100, 0, 0, 100, 0), 3);
        }

        static List<GPoint> Pts(params float[] xy)
        {
            var list = new List<GPoint>();
            for (int i = 0; i + 1 < xy.Length; i += 2) list.Add(new GPoint(xy[i], xy[i + 1]));
            return list;
        }

        // ------------------------------------------------------------------ save / load

        /// <summary>Guids from the last Load that matched no registered item (removed or never declared). Empty means everything came back.</summary>
        public readonly List<SerializableGuid> SkippedOnLoad = new List<SerializableGuid>();

        /// <summary>The Item for a saved guid, or null (and noted in SkippedOnLoad) when no registered item has that guid.</summary>
        Item ItemFor(SerializableGuid uid)
        {
            InventorySystem.ItemDefinition def;
            if (ItemDb.TryGet(uid, out def)) return new Item(def.Id, def.Name);
            SkippedOnLoad.Add(uid);
            return null;
        }

        public EngineSave Save()
        {
            var s = new EngineSave { Quests = Quests.Save(), TrackedSideQuest = Tracking.SideId };
            foreach (var f in Facts.Flags) s.Flags.Add(f);
            foreach (var kv in Facts.Items) { s.ItemIds.Add(kv.Key.Uid); s.ItemCounts.Add(kv.Value); }
            foreach (var kv in Facts.Pending) { s.PendingIds.Add(kv.Key.Uid); s.PendingCounts.Add(kv.Value); }
            s.Gear = Gear.Save(Gear.Player);
            s.Gold = Inventory.Gold;
            foreach (var kv in Inventory.Equipment.Worn)
            {
                if (kv.Key == InventorySystem.ArmorSlot.MainHand) continue;   // the weapon is saved by Gear
                s.WornSlots.Add((int)kv.Key); s.WornItems.Add(InventorySystem.ItemDefinition.UidFor(kv.Value));
            }
            for (int i = 0; i < InventorySystem.CanisterLoadout.SlotCount; i++)
            {
                s.CanisterUnlocked.Add(Inventory.Canisters.IsUnlocked(i));
                string carried = Inventory.Canisters.Get(i);
                s.CanisterEquipped.Add(string.IsNullOrEmpty(carried) ? SerializableGuid.Empty : InventorySystem.ItemDefinition.UidFor(carried));
            }
            s.CanisterActive = Inventory.Canisters.ActiveSlot;
            foreach (var kv in CanisterContents.All)
            {
                GameModel.Liquid held;
                CL.WaterQuality heldQuality;
                if (!kv.Value.TryPeek(out held, out heldQuality)) continue;   // an empty canister saves nothing
                s.CanisterContentIds.Add(InventorySystem.ItemDefinition.UidFor(kv.Key));
                s.CanisterLiquids.Add(held.Id);
                s.CanisterQualities.Add((int)heldQuality);
                s.CanisterUnits.Add(kv.Value.Units);
            }
            for (int i = 0; i < Inventory.Stash.Capacity; i++)
            {
                var stack = Inventory.Stash[i];
                if (stack.IsEmpty) continue;
                s.StashItems.Add(InventorySystem.ItemDefinition.UidFor(stack.ItemId));
                s.StashCounts.Add(stack.Quantity);
            }
            var used = new HashSet<string>(usedWhileAway);   // includes one-shots whose scene is not loaded right now
            for (int i = 0; i < Interactions.All.Count; i++) if (Interactions.All[i].Used) used.Add(Interactions.All[i].Id);
            s.UsedInteractables.AddRange(used);
            var openings = new Dictionary<string, OpeningState>(openingsWhileAway);   // includes doors whose scene is not loaded right now
            for (int i = 0; i < Interactions.All.Count; i++)
            {
                var door = Interactions.All[i].Action as OpeningAction;
                if (door != null) openings[Interactions.All[i].Id] = door.Opening.State;
            }
            foreach (var kv in openings)
            {
                s.OpeningIds.Add(kv.Key);
                s.OpeningOpen.Add(kv.Value.IsOpen);
                s.OpeningLocked.Add(kv.Value.IsLocked);
            }
            foreach (var dish in Food.Items)
            {
                s.FoodRecipes.Add(dish.RecipeId); s.FoodNames.Add(dish.Name);
                s.FoodQualities.Add((int)dish.Quality); s.FoodHeals.Add(dish.Heal);
            }
            s.QuickHealRecipe = QuickHealRecipeId;
            s.QuickHealName = QuickHealName;
            s.QuickHealQuality = (int)QuickHealQuality;
            return s;
        }

        /// <summary>Call after registering your content, instead of StartGame().</summary>
        public void Load(EngineSave s)
        {
            if (s == null) return;
            CancelInteraction();
            SkippedOnLoad.Clear();
            Quests.Load(s.Quests);
            Tracking.SideId = string.IsNullOrEmpty(s.TrackedSideQuest) ? null : s.TrackedSideQuest;
            Facts.Clear();
            for (int i = 0; i < s.Flags.Count; i++) Facts.SetFlag(s.Flags[i]);
      UnlockSkillPointsIfOpen();
            for (int i = 0; i < s.ItemIds.Count && i < s.ItemCounts.Count; i++)
            {
                // Old saves may still carry a story pickup in the bag: keep the fact, drop the item.
                string savedId;
                var declared = ItemDb.TryGetId(s.ItemIds[i], out savedId) ? InteractableIds.FindItem(savedId) : null;
                if (declared != null && declared.IsStoryOnly) { Facts.SetFlag("has_" + declared.Id); continue; }
                var item = ItemFor(s.ItemIds[i]);
                if (item == null) continue;   // not registered in this build: see SkippedOnLoad
                int left = Facts.Give(item, s.ItemCounts[i]);
                if (left > 0) Facts.HoldForLater(item, left);   // e.g. a smaller bag than when the save was made
            }
            for (int i = 0; i < s.PendingIds.Count && i < s.PendingCounts.Count; i++)
            {
                var item = ItemFor(s.PendingIds[i]);
                if (item != null) Facts.HoldForLater(item, s.PendingCounts[i]);
            }
            Gear.Load(s.Gear, Gear.Player);   // after the bag is refilled: swaps the default weapon instances for the saved ones

            Inventory.SetGold(s.Gold);
            foreach (InventorySystem.ArmorSlot slot in Enum.GetValues(typeof(InventorySystem.ArmorSlot)))
            {
                if (slot == InventorySystem.ArmorSlot.MainHand) continue;   // Gear.Load already set the weapon
                string removed;
                Inventory.Equipment.Unequip(slot, out removed);   // start from nothing worn
            }
            for (int i = 0; i < s.WornSlots.Count && i < s.WornItems.Count; i++)
            {
                string replaced, wornId;
                if ((InventorySystem.ArmorSlot)s.WornSlots[i] == InventorySystem.ArmorSlot.MainHand) continue;
                // The armor's ItemDefinition must be registered before Load (same as every other item); an unknown one is skipped.
                if (!ItemDb.TryGetId(s.WornItems[i], out wornId)) { SkippedOnLoad.Add(s.WornItems[i]); continue; }
                Inventory.Equipment.Equip((InventorySystem.ArmorSlot)s.WornSlots[i], wornId, out replaced);
            }
            var carriedIds = new List<string>();
            for (int i = 0; i < s.CanisterEquipped.Count; i++)
            {
                string carriedId;
                if (s.CanisterEquipped[i].IsEmpty) carriedIds.Add("");
                else if (ItemDb.TryGetId(s.CanisterEquipped[i], out carriedId)) carriedIds.Add(carriedId);
                else { SkippedOnLoad.Add(s.CanisterEquipped[i]); carriedIds.Add(""); }
            }
            Inventory.Canisters.Restore(s.CanisterUnlocked, carriedIds, s.CanisterActive);
            CanisterContents.Clear();
            for (int i = 0; i < s.CanisterContentIds.Count && i < s.CanisterLiquids.Count && i < s.CanisterQualities.Count && i < s.CanisterUnits.Count; i++)
            {
                string canisterId;
                if (!ItemDb.TryGetId(s.CanisterContentIds[i], out canisterId)) { SkippedOnLoad.Add(s.CanisterContentIds[i]); continue; }
                var held = InteractableIds.FindLiquid(s.CanisterLiquids[i]) ?? new GameModel.Liquid(s.CanisterLiquids[i]);   // a liquid is the same liquid by id alone
                CanisterContents.For(canisterId).Restore(held, (CL.WaterQuality)s.CanisterQualities[i], s.CanisterUnits[i]);
            }
            Inventory.ClearStash();
            for (int i = 0; i < s.StashItems.Count && i < s.StashCounts.Count; i++)
            {
                string stashId;
                if (ItemDb.TryGetId(s.StashItems[i], out stashId)) Inventory.Stash.Add(stashId, s.StashCounts[i]);
                else SkippedOnLoad.Add(s.StashItems[i]);   // an item that is no longer registered cannot come back
            }
            Food.Clear();
            for (int i = 0; i < s.FoodRecipes.Count && i < s.FoodNames.Count && i < s.FoodQualities.Count && i < s.FoodHeals.Count; i++)
                Food.TryAdd(new CK.Dish(s.FoodRecipes[i], s.FoodNames[i], (CL.WaterQuality)s.FoodQualities[i], s.FoodHeals[i]));
            SetQuickHeal(s.QuickHealRecipe, s.QuickHealName, (CL.WaterQuality)s.QuickHealQuality);
            usedWhileAway.Clear();
            for (int i = 0; i < s.UsedInteractables.Count; i++)
            {
                usedWhileAway.Add(s.UsedInteractables[i]);   // so a scene loaded LATER still sees it as used
                var it = Interactions.Get(s.UsedInteractables[i]);
                if (it != null) it.Used = true;
            }
            openingsWhileAway.Clear();
            for (int i = 0; i < s.OpeningIds.Count && i < s.OpeningOpen.Count && i < s.OpeningLocked.Count; i++)
            {
                var state = new OpeningState { IsOpen = s.OpeningOpen[i], IsLocked = s.OpeningLocked[i] };
                openingsWhileAway[s.OpeningIds[i]] = state;
                var live = Interactions.Get(s.OpeningIds[i]);
                var door = live == null ? null : live.Action as OpeningAction;
                if (door != null) door.Opening.Restore(state);
            }
        }

        // ------------------------------------------------------------------ internals

        void OnInteracted(Interactable it)
        {
            if (!TryPresent(it)) RunAction(it);
        }

        void RunAction(Interactable it)
        {
            var action = it.Action;
            if (action == null) return;

            switch (action)
            {
                case TalkAction talk:
                    if (!StartConversation(talk.Conversation))
                        ShowToast("[No conversation '" + talk.Conversation + "' for " + it.Id + "]");
                    break;
                case UseAction use:
                    Quests.Raise(ConditionTypes.Use, use.EventKey ?? it.Id);
                    break;
                case DrawAction draw:
                    DrawFromSupply(it, draw);
                    break;
                case PickAction pick:
                    // A once-only plant must not be used up when the bag was too full to take the item.
                    if (GiveLoot(pick.Item, 1) > 0) it.Used = false;
                    break;
                case PursueAction pursue:
                    Quests.Pursue(pursue.QuestNodeId);
                    break;
                case CutsceneAction cutscene:
                    PlayCutscene(cutscene.CutsceneId);
                    break;

                case OpenAction open:
                    if (open.Panel == UiPanel.Shop)
                    {
                        InventorySystem.Market shop;
                        if (!Shops.TryGetValue(open.Target, out shop))
                        {
                            ShowToast("[No shop '" + open.Target + "' for " + it.Id + "]");
                            break;
                        }
                        ActiveShop = shop;
                    }
                    ActiveStationId = it.Id;
                    ActiveStationType = string.IsNullOrEmpty(open.Target) ? it.Id : open.Target;
                    if (UiRequested != null) UiRequested(open.Panel);
                    break;
                case OpeningAction door:
                    TryOpening(it, door, null);
                    break;
                case CustomAction custom:
                    custom.Run(it);
                    break;
                default:
                    throw new InvalidOperationException("The engine doesn't know how to run a " + action.GetType().Name + ".");
            }
        }

        void DrawFromSupply(Interactable it, DrawAction draw)
        {
            string key = draw.SupplyId ?? it.Id;
            CL.LiquidSupply supply;
            if (!Supplies.TryGetValue(key, out supply))
            {
                Refuse(it, "[No liquid supply '" + key + "' for " + it.Id + "]");
                return;
            }

            // The liquid goes into the canister in the selected slot, and only if it matches what is in there.
            var canister = ActiveCanister;
            if (canister == null) { Refuse(it, "You have no canister selected."); return; }
            var check = canister.CanFill(supply.Liquid, supply.Quality);
            if (check == CL.FillCheck.Full)
            {
                // Already carrying it (filled before the step opened): that still counts as collected.
                Quests.Raise(JourneyEvents.Liquid, canister.Liquid.Id, canister.Units);
                Refuse(it, "Your canister is full.");
                return;
            }
            if (check == CL.FillCheck.Mismatch) { Refuse(it, "It won't mix with what is in your canister."); return; }

            CL.LiquidDraw taken;
            if (!supply.TryDraw(out taken)) { Refuse(it, "There is nothing left to draw."); return; }

            int before = canister.Units;
            canister.TryFill(taken.Liquid, taken.Quality, taken.Units);
            int accepted = canister.Units - before;
            if (accepted < taken.Units) supply.Return(taken.Units - accepted);   // the canister only had room for part of it

            if (LiquidDrawn != null) LiquidDrawn(it, new CL.LiquidDraw(taken.Liquid, taken.Quality, accepted));
            if (accepted > 0) Quests.Raise(JourneyEvents.Liquid, taken.Liquid.Id, accepted);
            Quests.Raise(ConditionTypes.Use, it.Id);   // same event Use() raises, so a quest step "use the well" works for a reservoir too
        }

        /// <summary>A press that did nothing: a once-only source is not spent, and the player is told why.</summary>
        void Refuse(Interactable it, string message)
        {
            it.Used = false;
            ShowToast(message);
        }

        // ------------------------------------------------------------------ doors, gates and windows
        //
        // Every kind of opening runs through TryOpening, so a gate, a door and a window follow the same rules (see Opening).
        // A locked one that needs a code raises PasscodeRequested; your keypad then calls SubmitPasscode.

        void TryOpening(Interactable it, OpeningAction door, string passcode)
        {
            var o = door.Opening;
            bool hasKey = o.NeedsKey && Facts.Count(o.Key) > 0;
            var result = o.TryOpen(hasKey, passcode);
            switch (result)
            {
                case OpenResult.Opened:
                case OpenResult.Unlocked:
                    if (result == OpenResult.Unlocked)
                    {
                        if (o.NeedsKey && o.ConsumesKey) Facts.Take(o.Key, 1);
                        ShowToast(o.NeedsKey ? "Unlocked with the " + o.Key.Name + "." : "Unlocked.");
                    }
                    if (it.Once) it.Used = true;
                    Quests.Raise(ConditionTypes.Use, door.EventKey ?? it.Id);
                    return;
                case OpenResult.NeedsPasscode:
                    if (PasscodeRequested != null) PasscodeRequested(it); else ShowToast("It needs a code.");
                    break;
                case OpenResult.WrongPasscode: ShowToast("That's not the code."); if (OpeningRefused != null) OpeningRefused(it, result); break;
                case OpenResult.NeedsKey: ShowToast("It's locked. You need the " + o.Key.Name + "."); if (OpeningRefused != null) OpeningRefused(it, result); break;
                case OpenResult.Locked: ShowToast("It's locked."); if (OpeningRefused != null) OpeningRefused(it, result); break;
                case OpenResult.AlreadyOpen: ShowToast("It's already open."); break;
            }
            it.Used = false;   // a failed try must not use up a one-shot
        }

        /// <summary>Call this with what the player typed after PasscodeRequested. True if the opening is open now.</summary>
        public bool SubmitPasscode(string interactableId, string code)
        {
            var it = Interactions.Get(interactableId);
            var door = it == null ? null : it.Action as OpeningAction;
            if (door == null) return false;
            TryOpening(it, door, code ?? "");
            return door.Opening.IsOpen;
        }

        /// <summary>
        /// Releases the lock on a door, gate or window (from a quest step or your own code). Works while its scene is away
        /// too, as long as it has been loaded once. False if there is no such opening or it wasn't locked.
        /// </summary>
        public bool UnlockOpening(string interactableId)
        {
            var it = Interactions.Get(interactableId);
            if (it != null)
            {
                var door = it.Action as OpeningAction;
                return door != null && door.Opening.Unlock();
            }
            OpeningState away;
            if (!openingsWhileAway.TryGetValue(interactableId, out away) || !away.IsLocked) return false;
            away.IsLocked = false;
            openingsWhileAway[interactableId] = away;
            return true;
        }

        /// <summary>
        /// What the OpeningUnlock reward does. Same as UnlockOpening, plus one case a quest can hit that your own code can't
        /// mean: the quest finishes before the opening's scene has ever loaded. The engine has nothing to unlock yet, so it
        /// remembers "unlocked, closed" and the opening is restored that way when its scene arrives (and it is saved like
        /// any other remembered opening).
        /// </summary>
        void UnlockOpeningFromQuest(string interactableId)
        {
            if (UnlockOpening(interactableId)) return;
            if (Interactions.Get(interactableId) != null || openingsWhileAway.ContainsKey(interactableId)) return;   // known and already unlocked (or not an opening)
            openingsWhileAway[interactableId] = new OpeningState { IsOpen = false, IsLocked = false };
        }

    bool IsAvailable(Interactable it)
        {
            if (!string.IsNullOrEmpty(it.RequiresActive))
            {
                var n = Quests.Get(it.RequiresActive);
                if (n == null || n.State != NodeState.Active) return false;
            }
            if (!string.IsNullOrEmpty(it.RequiresStarted))
            {
                var m = Quests.Get(it.RequiresStarted);
                if (m == null || (m.State != NodeState.Active && m.State != NodeState.Completed)) return false;
            }
            return true;
        }

        void OnQuestState(QuestNode node, NodeState oldState, NodeState to)
        {
            if (to != NodeState.Active || Toast == null) return;
            string line;
            if (!node.Def.Meta.TryGetValue("line", out line)) return;
            string who;
            node.Def.Meta.TryGetValue("speaker", out who);
            Toast(string.IsNullOrEmpty(who) ? line : who + ": " + line);
        }

        /// <summary>Skill Points handed over when the skill tree opens; after that it is LevelSystem.SkillPointsPerLevel.</summary>
        public const int StartingSkillPoints = 2;

        /// <summary>
        /// The player's level, XP and points. The engine owns it because the player object is rebuilt in every gameplay scene.
        /// </summary>
        public readonly Game.Progression.LevelSystem PlayerLevels = new Game.Progression.LevelSystem();

        void UnlockSkillPointsIfOpen()
        {
            if (Facts.HasFlag(GameModel.JourneyToTheEndModel.Flags.SkillTreeUnlocked) && PlayerLevels.UnlockSkillPoints(StartingSkillPoints))
                ShowToast("Skill tree unlocked. " + StartingSkillPoints + " skill points (K).");
        }

        /// <summary>XP for finishing a quest step that doesn't name its own amount with .Grants(Experience.XP, n).</summary>
        public const int QuestStepXp = 25;

        void OnQuestStepXp(QuestNode node, NodeState old, NodeState now)
        {
            if (now != NodeState.Completed || !node.Def.IsLeaf) return;
            foreach (var r in node.Def.Rewards)
                if (r.Type == Experience.XP) return;   // OnReward pays that one
            GrantXp(QuestStepXp);
        }

        void GrantXp(int amount)
        {
            if (amount <= 0 || PlayerLevels.IsMaxLevel) return;
            int gained = PlayerLevels.AddXp(amount);
            ShowToast("+" + amount + " XP" + (gained > 0 ? "  Level " + PlayerLevels.Level + "!" : ""));
        }

        void OnReward(QuestNode node, Reward reward)
        {
            if (reward.Type == Experience.XP) GrantXp(reward.Amount);
            // Items go straight into the bag; everything else is the game's to interpret via RewardGranted.
            var item = reward.Type as Item;
            if (item != null) GrantItem(item, reward.Amount);
            if (reward.Type is Gold) Inventory.AddGold(reward.Amount);
            // A quest opens a canister slot with .Grants(new Unlock(CanisterLoadout.UnlockId(slot)), 1).
            var unlock = reward.Type as Unlock;
            int canisterSlot;
            if (unlock != null && InventorySystem.CanisterLoadout.TryParseUnlockId(unlock.Id, out canisterSlot)
                && Inventory.Canisters.Unlock(canisterSlot))
                ShowToast("Canister slot " + (canisterSlot + 1) + " unlocked.");
            var flagReward = reward.Type as FlagReward;
            if (flagReward != null)
            {
                if (flagReward.Value) Facts.SetFlag(flagReward.Flag); else Facts.ClearFlag(flagReward.Flag);
                UnlockSkillPointsIfOpen();
            }
            // A quest releases a door, gate or window with .UnlocksOpening(id): the quest hands over the id, the engine makes the call.
            var openingUnlock = reward.Type as OpeningUnlock;
            if (openingUnlock != null) UnlockOpeningFromQuest(openingUnlock.Opening.Value);
            if (RewardGranted != null) RewardGranted(node, reward);
        }

        /// <summary>Lets conversations read and change game state without knowing about the engine.</summary>
        sealed class Host : IConversationHost
        {
            readonly GameEngine e;
            public Host(GameEngine engine) { e = engine; }

            public bool Check(Condition c)
            {
                switch (c)
                {
                    case FlagCondition flag:
                        return e.Facts.HasFlag(flag.Flag);
                    case ItemCondition item:
                        return e.Facts.Count(item.Item) >= item.Amount;
                    case QuestActiveCondition active:
                        {
                            var n = e.Quests.Get(active.NodeId);
                            return n != null && n.State == NodeState.Active;
                        }
                    case QuestDoneCondition done:
                        {
                            var n = e.Quests.Get(done.NodeId);
                            return n != null && n.State == NodeState.Completed;
                        }
                    case NegatedCondition negated:
                        return !Check(negated.Inner);
                    case AllCondition all:
                        for (int i = 0; i < all.Parts.Count; i++) if (!Check(all.Parts[i])) return false;
                        return true;
                    case AnyCondition any:
                        for (int i = 0; i < any.Parts.Count; i++) if (Check(any.Parts[i])) return true;
                        return false;
                    default:
                        throw new InvalidOperationException("The engine doesn't know how to check a " + c.GetType().Name + ".");
                }
            }

            public void Apply(Effect f)
            {
                switch (f)
                {
                    case RaiseEffect raise: e.Quests.Raise(raise.EventType, raise.Key, raise.Amount); break;
                    case SetFlagEffect setFlag: e.Facts.SetFlag(setFlag.Flag); break;
                    case ClearFlagEffect clearFlag: e.Facts.ClearFlag(clearFlag.Flag); break;
                    case GiveEffect give: e.GrantItem(give.Item, give.Amount); break;
                    case TakeEffect take: e.Facts.Take(take.Item, take.Amount); break;
                    case CompleteQuestEffect complete: e.Quests.Complete(complete.NodeId); break;
                    case PlayCutsceneEffect cutscene: e.PlayCutscene(cutscene.CutsceneId); break;
                    default:
                        throw new InvalidOperationException("The engine doesn't know how to apply a " + f.GetType().Name + ".");
                }
            }
        }
    }
}
