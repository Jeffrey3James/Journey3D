using System;
using System.Collections.Generic;
using InventorySystem;

namespace GameCore.Ui
{
    /// <summary>One input slot of a crafting station.</summary>
    public sealed class CraftSlotDef
    {
        public readonly string Name;                           // "base", "reagent"... shown faintly on the empty slot
        public readonly Func<ItemDefinition, bool> Accepts;    // null = any item
        public readonly int MaxQuantity;

        public CraftSlotDef(string name = null, Func<ItemDefinition, bool> accepts = null, int maxQuantity = 99)
        {
            Name = name;
            Accepts = accepts;
            MaxQuantity = Math.Max(1, maxQuantity);
        }
    }

    /// <summary>
    /// What a KIND of crafting table is, as data. A table in the world (an interactable) opens one of these:
    ///   InteractionAction.Open(UiPanel.Craft, "alchemy")
    ///   Layout:        the UXML (a Resources path) that arranges its slots, output and buttons. Any shape you like.
    ///                  It only has to contain elements named slot-0, slot-1... (one per slot), output, and optionally
    ///                  ctl-xxx elements for the controls its session publishes (pour, heat, clear...).
    ///   Slots:         how many input slots, and what each one accepts.
    ///   RecipeStation: which recipes the book shows (recipe.At("..."); recipes with no station show everywhere).
    ///   CreateSession: only when the RULES differ (the stove pours, heats and cooks). Null = the normal shapeless grid.
    /// </summary>
    public sealed class CraftStationDef
    {
        public readonly string Id;
        public string Title;
        public string Layout;
        public string RecipeStation;
        public readonly List<CraftSlotDef> Slots = new List<CraftSlotDef>();
        /// <summary>(engine, this definition, the id of the table in the world) -> its session.</summary>
        public Func<GameEngine, CraftStationDef, string, CraftSession> CreateSession;

        public CraftStationDef(string id, string title, string layout)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A station needs an id.", "id");
            Id = id;
            Title = string.IsNullOrEmpty(title) ? id : title;
            Layout = layout;
            RecipeStation = id;
        }

        public CraftStationDef WithSlots(int count)
        {
            for (int i = 0; i < count; i++) Slots.Add(new CraftSlotDef());
            return this;
        }

        public CraftStationDef WithSlot(string name, Func<ItemDefinition, bool> accepts = null, int maxQuantity = 99)
        {
            Slots.Add(new CraftSlotDef(name, accepts, maxQuantity));
            return this;
        }

        public CraftStationDef ShowsRecipesOf(string station) { RecipeStation = station; return this; }

        public CraftStationDef Using(Func<GameEngine, CraftStationDef, string, CraftSession> create) { CreateSession = create; return this; }
    }

    /// <summary>Every kind of table the game has. The engine owns one (engine.Stations).</summary>
    public sealed class CraftStationBook
    {
        readonly Dictionary<string, CraftStationDef> stations = new Dictionary<string, CraftStationDef>();

        public void Register(CraftStationDef def)
        {
            if (def == null) throw new ArgumentNullException("def");
            stations[def.Id] = def;
        }

        public CraftStationDef Get(string id)
        {
            CraftStationDef def;
            return id != null && stations.TryGetValue(id, out def) ? def : null;
        }

        public IEnumerable<CraftStationDef> All { get { return stations.Values; } }
    }

    /// <summary>
    /// The tables that exist out of the box. Add or replace from your content code:
    /// engine.Stations.Register(new CraftStationDef("forge", "Forge", "UI/CraftLayout_Forge").WithSlots(4)).
    /// </summary>
    public static class CraftStationDefaults
    {
        public const string Stove = "stove";
        public const string Workbench = "workbench";
        public const string Alchemy = "alchemy";

        public static void RegisterAll(CraftStationBook book)
        {
            // The stove runs on the engine's per-stove state: pour liquid from the active canister, add ingredients, heat, take the dish.
            book.Register(new CraftStationDef(Stove, "Stove", "UI/CraftLayout_Cooking")
                .WithSlots(3)
                .Using((engine, def, id) => new StoveCraftSession(engine, def, id)));

            book.Register(new CraftStationDef(Workbench, "Workbench", "UI/CraftLayout_Grid3x3").WithSlots(9));

            book.Register(new CraftStationDef(Alchemy, "Alchemy Table", "UI/CraftLayout_Alchemy")
                .WithSlot("base")
                .WithSlot("reagent")
                .WithSlot("catalyst", d => d.Category == ItemCategory.Material));   // sample rule: the catalyst slot only takes materials
        }
    }
}
