namespace GameModel
{
    /// <summary>
    /// Anything a quest can hand out. Implementations live in THIS assembly (Game.Model), which sits below
    /// Quests.Core, so quest content can name them directly (Experience.XP, new Item(...)).
    /// What a reward DOES is decided by whoever receives it: see GameEngine.OnReward.
    /// </summary>
    public interface IReward
    {
        string GetId();
    }

    /// <summary>
    /// Shared plumbing. Two rewards are the SAME reward when they are the same kind and have the same id, so
    /// new Item("herb") made in two different places is still one item (this is what makes Dictionary&lt;Item,int&gt; work).
    /// </summary>
    public abstract class RewardBase : IReward
    {
        public readonly string Id;
        public readonly string Name;

        protected RewardBase(string id, string name)
        {
            if (string.IsNullOrEmpty(id)) throw new System.ArgumentException("A reward needs an id.");
            Id = id;
            Name = string.IsNullOrEmpty(name) ? id : name;
        }

        public string GetId() { return Id; }

        SerializableGuid uid;
        bool hasUid;

        /// <summary>
        /// The same reward always has the same Uid: it is made from the kind ("Item", "Experience", ...) and the id, so a
        /// save can store it instead of a string and nothing has to be assigned by hand. Equality is still kind + id.
        /// </summary>
        public SerializableGuid Uid
        {
            get
            {
                if (!hasUid) { uid = SerializableGuid.FromName(UidKind, Id); hasUid = true; }
                return uid;
            }
        }

        /// <summary>The kind part of the guid. Fixed text, not the class name, so refactoring the class cannot orphan saved guids.</summary>
        protected virtual string UidKind { get { return GetType().Name; } }

        public override string ToString() { return Name; }

        public override bool Equals(object obj)
        {
            var other = obj as RewardBase;
            return other != null && other.GetType() == GetType() && other.Id == Id;
        }

        public override int GetHashCode() { return Id.GetHashCode(); }
    }

    /// <summary>Goes into the bag (GameFacts). Recipes need them, quests can grant them.</summary>
    /// <summary>What kind of thing an item is. The engine turns this into the bag's category when it first sees the item.</summary>
    public enum ItemKind { Misc, Consumable, Material, Weapon, Quest, Canister, Armor }   // appended: never reorder

    /// <summary>
    /// Where an armor item is worn. This assembly cannot see InventorySystem.ArmorSlot, so it has its own list;
    /// GameItems.SlotFor turns one into the other (and a self-test checks that every piece maps).
    /// </summary>
    public enum ArmorPiece { None, Head, Chest, Hands, Legs, Feet, Necklace, Ring, OffHand }   // appended: never reorder

    /// <summary>
    /// An item and everything the engine needs to know about it: declare it once, e.g.
    /// new Item("world_map", "World Map").As(ItemKind.Quest).Stacks(1). No separate registration step is needed;
    /// the engine defines it in the bag the first time it sees it (and GameItems preloads the declared ones).
    /// Armor is declared the same way: new Item("iron_chest", "Iron Chestplate").Wears(ArmorPiece.Chest).Bonus("Def", 5).Worth(120).
    /// Weapon data (damage, combos) still lives in GameItems, because it needs WeaponData.
    /// </summary>
    public sealed class Item : RewardBase
    {
        public ItemKind Kind { get; private set; }
        public int MaxStack { get; private set; }
        public int Value { get; private set; }   // base gold value: shops pay and charge from it
        public bool IsLocked { get; private set; }   // once in the bag it can't be sold, stashed or taken (see GameFacts.Take)
        public ArmorPiece Piece { get; private set; }   // where it is worn; only armor has one (set by Wears)
        readonly System.Collections.Generic.Dictionary<string, float> bonuses = new System.Collections.Generic.Dictionary<string, float>();
        /// <summary>Stats the item adds while worn or carried, by key: "Def", "Atk", ... (the keys Equipment and ArmorStatLink read).</summary>
        public System.Collections.Generic.IDictionary<string, float> Bonuses { get { return bonuses; } }

        public Item(string id, string name = null) : base(id, name) { MaxStack = 99; }

        protected override string UidKind { get { return "Item"; } }   // must match ItemDefinition.UidFor

        public Item As(ItemKind kind) { Kind = kind; return this; }
        public Item Stacks(int maxStack) { MaxStack = maxStack < 1 ? 1 : maxStack; return this; }
        public Item Worth(int gold) { Value = gold < 0 ? 0 : gold; return this; }
        public Item Locked() { IsLocked = true; return this; }

        /// <summary>A story pickup, not a real item: picking it up counts for quests and sets "has_&lt;id&gt;", but it never enters the bag.</summary>
        public bool IsStoryOnly { get; private set; }
        public Item NeverInBag() { IsStoryOnly = true; return this; }

        /// <summary>Makes this a piece of armor worn in the given place (also sets the kind, and a stack of one).</summary>
        public Item Wears(ArmorPiece piece)
        {
            if (piece == ArmorPiece.None) throw new System.ArgumentException("Armor has to be worn somewhere.", "piece");
            Kind = ItemKind.Armor;
            Piece = piece;
            MaxStack = 1;
            return this;
        }

        /// <summary>A stat the item adds, e.g. .Bonus("Def", 5). Armor and canisters use these.</summary>
        public Item Bonus(string stat, float amount)
        {
            if (string.IsNullOrEmpty(stat)) throw new System.ArgumentException("A bonus needs a stat key.", "stat");
            bonuses[stat] = amount;
            return this;
        }
    }
  
  /// <summary>A kind of experience. Experience.XP is the main one; the Amount on the Reward says how much.</summary>
  public sealed class Experience : RewardBase
    {
        public static readonly Experience XP = new Experience("XP", "Experience");

        public Experience(string id, string name) : base(id, name) { }
    }

    /// <summary>Coins. The Amount on the Reward says how many; the engine adds them to the player's gold.</summary>
    public sealed class Gold : RewardBase
    {
        public static readonly Gold Coins = new Gold("gold", "Gold");

        public Gold(string id, string name = null) : base(id, name) { }
    }

    /// <summary>Opens something up: a shop, a recipe, a shortcut. Forwarded to the game through RewardGranted.</summary>
    public sealed class Unlock : RewardBase
    {
        public Unlock(string id, string name = null) : base(id, name) { }
    }

    /// <summary>
    /// Releases the lock on a door, gate or window when the quest node finishes. This is the quest's way to reach
    /// engine.UnlockOpening(id): quests can't see the engine, so they hand it this reward and the engine does the call.
    /// Build it with QuestNodeDef.UnlocksOpening(Openings.PropertyGate) instead of by hand.
    /// It only releases the lock; the player still opens the door themselves.
    /// </summary>
    public sealed class OpeningUnlock : RewardBase
    {
        /// <summary>The interactable id of the door, gate or window (the id on its OpeningAuthoring).</summary>
        public readonly InteractableId Opening;

        public OpeningUnlock(InteractableId opening) : base(IdFor(opening), "Unlock " + opening.Value)
        {
            Opening = opening;
        }

        static string IdFor(InteractableId opening)
        {
            if (!opening.IsValid) throw new System.ArgumentException("An opening unlock needs the id of the door, gate or window.", "opening");
            return "unlock_opening:" + opening.Value;
        }
    }

    /// <summary>A title the player can display.</summary>
    public sealed class Title : RewardBase
    {
        public Title(string id, string name = null) : base(id, name) { }
    }

    /// <summary>
    /// Flips a world flag when the quest node finishes, so conversations (Condition.HasFlag) can react to quest progress.
    /// Build it with QuestNodeDef.Sets(flag) / .Clears(flag) instead of by hand. The Amount on the Reward is ignored.
    /// </summary>
    public sealed class FlagReward : RewardBase
    {
        public readonly Flag Flag;
        public readonly bool Value;

        public FlagReward(Flag flag, bool value = true) : base(Describe(flag, value), Describe(flag, value))
        {
            Flag = flag;
            Value = value;
        }

        static string Describe(Flag flag, bool value)
        {
            if (flag == null) throw new System.ArgumentNullException("flag");
            return (value ? "set:" : "clear:") + flag.Name;
        }
    }

    /// <summary>Hands off to the story engine ("start chapter_1").</summary>
    public sealed class StoryChapter : RewardBase
    {
        public StoryChapter(string id, string name = null) : base(id, name) { }
    }


    [InteractableIds]
    public sealed class Liquid : RewardBase {
    public static readonly Liquid Water = new Liquid("water", "Water");
    public static readonly Liquid SaltWater = new Liquid("salt_water", "Salt Water");
    public static readonly Liquid Milk = new Liquid("milk", "Milk");

    public Liquid ( string id, string name = null ) : base(id, name) { }
  }
}
