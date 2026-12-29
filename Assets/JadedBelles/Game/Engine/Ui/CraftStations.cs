using System;
using System.Collections.Generic;
using CraftingSystem;
using InventorySystem;

namespace GameCore.Ui
{
    /// <summary>
    /// One tab of a table's recipe book ("Head", "Potions"...). A table that lists categories shows only the selected
    /// one's recipes in its book; the first one registered starts selected, so register an "all" category first if you want one.
    /// The session publishes each as a control named cat-&lt;Id&gt;, so a layout shows it with a button named ctl-cat-&lt;Id&gt;.
    /// </summary>
    public sealed class CraftCategoryDef
    {
        public readonly string Id;
        public readonly string Label;
        /// <summary>(engine, recipe) -> does this recipe belong in this category? Null = everything.</summary>
        public readonly Func<GameEngine, RecipeBase, bool> Includes;

        public CraftCategoryDef(string id, string label, Func<GameEngine, RecipeBase, bool> includes)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A category needs an id.", "id");
            Id = id;
            Label = string.IsNullOrEmpty(label) ? id : label;
            Includes = includes;
        }
    }

    /// <summary>Ready-made recipe tests for CraftCategoryDef (and anything else that sorts recipes by what they make).</summary>
    public static class CraftFilters
    {
        public static readonly Func<GameEngine, RecipeBase, bool> Any = (e, r) => true;

        /// <summary>True when the recipe gives at least one item that passes the test. Items are looked up in the engine's item database, so a recipe declared with a plain id still sorts correctly.</summary>
        public static Func<GameEngine, RecipeBase, bool> Gives(Func<ItemDefinition, bool> test)
        {
            if (test == null) throw new ArgumentNullException("test");
            return (e, r) =>
            {
                foreach (var g in r.Gives)
                {
                    ItemDefinition def;
                    if (e.ItemDb.TryGet(g.Key.Id, out def) && test(def)) return true;
                }
                return false;
            };
        }

        public static Func<GameEngine, RecipeBase, bool> GivesCategory(ItemCategory category) { return Gives(d => d.Category == category); }

        public static Func<GameEngine, RecipeBase, bool> GivesArmor(ArmorSlot slot) { return Gives(d => d.Category == ItemCategory.Armor && d.ArmorSlot == slot); }
    }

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
    ///   Categories:    optional tabs that filter the recipe book (see CraftCategoryDef). None = one flat book.
    ///   Styles:        optional extra USS files (Resources paths) for this table's own look, so it never has to edit the shared CraftScreenStyle.uss.
    ///   CreateSession: only when the RULES differ (the stove pours, heats and cooks). Null = the normal shapeless grid.
    /// </summary>
    public sealed class CraftStationDef
    {
        public readonly string Id;
        public string Title;
        public string Layout;
        public string RecipeStation;
        public readonly List<CraftSlotDef> Slots = new List<CraftSlotDef>();
        public readonly List<CraftCategoryDef> Categories = new List<CraftCategoryDef>();
        public readonly List<string> Styles = new List<string>();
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

        /// <summary>Adds a tab to the recipe book. The first one added starts selected.</summary>
        public CraftStationDef WithCategory(string id, string label, Func<GameEngine, RecipeBase, bool> includes = null)
        {
            Categories.Add(new CraftCategoryDef(id, label, includes));
            return this;
        }

        /// <summary>Loads this USS (a Resources path, no extension) onto the table's layout.</summary>
        public CraftStationDef WithStyle(string resourcePath)
        {
            if (!string.IsNullOrEmpty(resourcePath)) Styles.Add(resourcePath);
            return this;
        }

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
        public const string Armor = "armor";
        public const string Spit = "spit";

        public static void RegisterAll(CraftStationBook book)
        {
            // The stove runs on the engine's per-stove state: pour liquid from the active canister, add ingredients, heat, take the dish.
            book.Register(new CraftStationDef(Stove, "Stove", "UI/CraftLayout_Cooking")
                .WithSlots(3)
                .Using((engine, def, id) => new StoveCraftSession(engine, def, id)));

            book.Register(new CraftStationDef(Spit, "Cooking Spit", "UI/CraftLayout_Grid3x3").WithSlots(9));

            book.Register(new CraftStationDef(Workbench, "Workbench", "UI/CraftLayout_Grid3x3").WithSlots(9));

            book.Register(new CraftStationDef(Alchemy, "Alchemy Table", "UI/CraftLayout_Alchemy")
                .WithSlot("base")
                .WithSlot("reagent")
                .WithSlot("catalyst", d => d.Category == ItemCategory.Material));   // sample rule: the catalyst slot only takes materials

            // The armor table is the plain shapeless grid (no custom session): what makes it an armor table is its layout
            // (a paper doll that doubles as the piece filter), its tabs, and the stats the session shows for armor results.
            // Four slots is plenty: the same item stacks into one slot, so a recipe needs one slot per KIND of ingredient.
            book.Register(new CraftStationDef(Armor, "Armor Table", "UI/CraftLayout_Armor")
                .WithSlots(4)
                .WithStyle("UI/CraftLayout_Armor")
                .WithCategory("all", "All", CraftFilters.Any)
                .WithCategory("head", "Head", CraftFilters.GivesArmor(ArmorSlot.Head))
                .WithCategory("chest", "Chest", CraftFilters.GivesArmor(ArmorSlot.Chest))
                .WithCategory("hands", "Hands", CraftFilters.GivesArmor(ArmorSlot.Hands))
                .WithCategory("legs", "Legs", CraftFilters.GivesArmor(ArmorSlot.Legs))
                .WithCategory("feet", "Feet", CraftFilters.GivesArmor(ArmorSlot.Feet)));
        }
    }
}
