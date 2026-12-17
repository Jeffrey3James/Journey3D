namespace GameModel {
  /// <summary>
  /// Every handle the Journey To The End content shares: items, flags, and things in the scene.
  /// Declare each one here once; quests, conversations and the scene check all point at these values.
  /// A new game gets a new model file like this one and leaves the engine alone.
  /// Content files bring these names in with:  using static GameModel.JourneyToTheEndModel;
  /// </summary>
  public static class JourneyToTheEndModel {
    // [InteractableIds] on Items too, so an item can double as an interactable id (InteractableId.Of(Items.potato))
    [InteractableIds]
    public static class Items {
      // As = what it is, Stacks = how many fit in one bag slot, Worth = base gold value. The engine does the rest.

      public static readonly Item rabbitMeat = new Item("rabbit_meat", "Rabbit Meat").As(ItemKind.Material).Worth(8);
      public static readonly Item rabbitfur = new Item("rabbit_fur", "Rabbit Fur").As(ItemKind.Material).Worth(4);
      public static readonly Item potato = new Item("potato", "Potato")
        .As(ItemKind.Material).Worth(4);
      public static readonly Item basicHerb = new Item("basic_herb", "Basic Herb")
        .As(ItemKind.Material).Worth(8);

      public static readonly Item direWolfMeat = new Item("dire_wolf_meat", "Dire Wolf Meat").As(ItemKind.Material).Worth(20);
      public static readonly Item direWolfPelt = new Item("dire_wolf_pelt", "Dire Wolf Pelt").As(ItemKind.Material).Worth(15);
    }

    [InteractableIds]
    public static class OneTimeItems {
      public static readonly Item starterSword = new Item("starter_sword", "Abraham's Blade")
        .As(ItemKind.Weapon).
        Stacks(1)
        .Worth(40);

      public static readonly Item CanisterOne = new Item("canister_one", "Standard Pot")
        .As(ItemKind.Canister)
        .Stacks(1)
        ;

      public static readonly Item worldMap = new Item("world_map", 
        "World Map")
        .As(ItemKind.Quest)
        .Stacks(1);

      public static readonly Item dadsList = new Item("dads_list", 
        "Dad's List")
        .As(ItemKind.Quest)
        .Stacks(1);




      public static readonly Item wagon = new Item("wagon", 
        "Wagon")
        .As(ItemKind.Quest)
        .Stacks(1);
    }

    public static class CraftableConsumables {
      public static Item rabbitStew = new Item("rabbit_stew","Rabbit Stew")
        .As(ItemKind.Consumable)
        .Stacks(1)
        .Worth(2);
    }

    /// <summary>Flags quests flip (.Sets / .Clears) and conversations read (Condition.HasFlag).</summary>
    public static class Flags {
      public static readonly Flag SwordCollected = new Flag("sword_collected");
      public static readonly Flag SwordPracticed = new Flag("sword_practiced");
      public static readonly Flag AbrahamThanked = new Flag("abraham_thanked");
      public static readonly Flag RabbitMeatCollected = new Flag ("rabbit_meat_collected");
      public static readonly Flag AbrahamStepOne = new Flag("abraham_step_one");

      public static readonly Flag OpeningCompleted = new Flag("opening_completed");

      // HUD reveals: the story turns these on when a piece of the screen should appear. CombatHud reads "hud_health".
      public static readonly Flag HudHealth = new Flag("hud_health");
    }

    /// <summary>
    /// Quest step ids (leaves and groups). The quest tree defines each step with its id, and conversations, interruptions and
    /// cutscene triggers point at the same value, so a mistyped id is a compile error. The text is what saves store: never rename one.
    /// </summary>
    public static class Steps {
      public static readonly QuestId JourneyToTheCapital = new QuestId("journey-to-the-capital");
      public static readonly QuestId Chapter1 = new QuestId("chapter-1");

      // Chapter 1
      public static readonly QuestId TalkAbraham = new QuestId("talk_abraham");
      public static readonly QuestId CollectItems = new QuestId("Collect Items");
      public static readonly QuestId GetMap = new QuestId("get_map");
      public static readonly QuestId GetList = new QuestId("get_list");
      public static readonly QuestId GetDadsOldSword = new QuestId("Get Dad's Old Sword");
      public static readonly QuestId GetStarterSword = new QuestId("get_starter_sword");

      public static readonly QuestId MakeRations = new QuestId("make_rations");
      public static readonly QuestId TalkAbrahamRations = new QuestId("talk_abraham_rations");
      public static readonly QuestId GetPotato = new QuestId("get_potato");
      public static readonly QuestId MakeStew = new QuestId("make_stew");

      // Only the unused JourneyToTheEndQuest.TalkToDad() layout has these
      public static readonly QuestId CollectTravelItems = new QuestId("collect-travel-items");
      public static readonly QuestId SwordTraining = new QuestId("sword_training");
      public static readonly QuestId TalkAbrahamSword = new QuestId("talk_abraham_sword");
      public static readonly QuestId PracticeSword = new QuestId("practice_sword");
    }

    /// <summary>Everyone and everything in the scene the content talks about. The Inspector's id on the object must match one of these.</summary>
    [InteractableIds]
    public static class Who {
      public static readonly InteractableId Abraham = new InteractableId("abraham");
    }

    [InteractableIds]
    public static class Location {
      public static readonly InteractableId RanchGate = new InteractableId("ranch_gate");
    }

    [InteractableIds]
    public static class Crafting {
      public static readonly InteractableId HomeStove = new InteractableId("home_stove");
    }

    [InteractableIds]
    public static class  LiquidSources {
      public static readonly InteractableId HomeWell = new InteractableId("home_well");
    }

    [InteractableIds]
    public static class Openings {
      public static readonly InteractableId PropertyGate = new InteractableId("property_gate");
      public static readonly InteractableId RabbitGate = new InteractableId("rabbit_gate");
      public static readonly InteractableId BackRock = new InteractableId("back_rock");
    }

    [InteractableIds]
    public static class Stashes {
      public static readonly InteractableId HomeStash = new InteractableId("home_stash");
    }
  }
}
