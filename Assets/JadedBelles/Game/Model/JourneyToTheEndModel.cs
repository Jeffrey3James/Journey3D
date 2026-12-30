using System;

namespace GameModel {
  /// <summary>
  /// Every handle the Journey To The End content shares: items, flags, and things in the scene.
  /// Declare each one here once; quests, conversations and the scene check all point at these values.
  /// A new game gets a new model file like this one and leaves the engine alone.
  /// Content files bring these names in with:  using static GameModel.JourneyToTheEndModel;
  /// </summary>
  public static class JourneyToTheEndModel {
    // [InteractableIds] on Items too, so an item can double as an interactable id (InteractableId.Of(Items.potato))
    public const int MAX_STACKS = 20;
    [InteractableIds]
    public static class Items {
      // As = what it is, Stacks = how many fit in one bag slot, Worth = base gold value. The engine does the rest.
      public static readonly Item rabbitMeat = new Item("rabbit_meat", "Rabbit Meat").As(ItemKind.Material).Worth(8);
      public static readonly Item rabbitfur = new Item("rabbit_fur", "Rabbit Fur").As(ItemKind.Material).Worth(4);
      public static readonly Item potato = new Item("potato", "Potato")
        .As(ItemKind.Material).Worth(4);
      public static readonly Item basicHerb = new Item("basic_herb", "Basic Herb")
        .As(ItemKind.Material).Worth(8);
      public static readonly Item wheat = new Item("wheat")
        .As(ItemKind.Material)
        .As(ItemKind.Consumable)
        .Worth(1);

      // What wheat mills into. White flour is the existing "flour" item (GameItems).
      public static readonly Item wholeWheatFlour = new Item("whole_wheat_flour", "Whole Wheat Flour").As(ItemKind.Material).Worth(7);
      public static readonly Item crackedWheat = new Item("cracked_wheat", "Cracked Wheat").As(ItemKind.Material).Worth(4);

      public static readonly Item chickenMeat = new Item("chicken_meat","Chicken Meat")
        .As(ItemKind.Material).Worth(12);
      public static readonly Item chickenFeather = new Item("chicken_feather","Chicken Feather")
       .As(ItemKind.Material).Worth(1);

      public static readonly Item noodle = new Item("noodle", "Noodle")
        .As(ItemKind.Material).Worth(1);

      public static readonly Item direWolfMeat = new Item("dire_wolf_meat", "Dire Wolf Meat").As(ItemKind.Material).Worth(20);
      public static readonly Item direWolfPelt = new Item("dire_wolf_pelt", "Dire Wolf Pelt").As(ItemKind.Material).Worth(15);
      public static readonly Item oldSilver = new Item("old_silver", "Old Silver").As(ItemKind.Material).Worth(40);
    }

    [InteractableIds]
    public static class OneTimeItems {
      // The stored id stays "starter_sword" (saves and the cave pickup use it); only the C# name and display name changed.
      public static readonly Item starterAxe = new Item("starter_axe", "Dad's Axe")
        .As(ItemKind.Weapon).
        Stacks(1)
        .Worth(40);

      public static readonly Item CanisterOne = new Item("canister_one", "Standard Pot")
        .As(ItemKind.Canister)
        .Stacks(1);    

      public static readonly Item worldMap = new Item("world_map", 
        "World Map")
        .As(ItemKind.Quest)
        .Stacks(1)
        .NeverInBag();

      public static readonly Item dadsList = new Item("dads_list", 
        "Dad's List")
        .As(ItemKind.Quest)
        .Stacks(1)
        .NeverInBag();
    }

    public static class CraftableConsumables { 
      
      public static Item rabbitStew = new Item("rabbit_stew","Rabbit Stew")
        .As(ItemKind.Consumable)
        .Stacks(MAX_STACKS)
        .Worth(2);

      public static Item bread = new Item("bread", "Bread")
        .As(ItemKind.Consumable).Stacks(MAX_STACKS);

      public static Item wholeWheatBread = new Item("whole_wheat_bread", "Whole Wheat Bread")
        .As(ItemKind.Consumable).Stacks(MAX_STACKS).Worth(16);
      public static Item crackedWheatBread = new Item("cracked_wheat_bread", "Cracked Wheat Bread")
        .As(ItemKind.Consumable).Stacks(MAX_STACKS).Worth(14);
      public static Item wheatFlatbread = new Item("wheat_flatbread", "Wheat Flatbread")
        .As(ItemKind.Consumable).Stacks(MAX_STACKS).Worth(8);

      public static Item chickenNoodleSoup = new Item("chicken_noodle_soup", "Chicken Noodle Soup")
        .As(ItemKind.Consumable)
        .Stacks(MAX_STACKS)
        .Worth(5);
    }

    /// <summary>Flags quests flip (.Sets / .Clears) and conversations read (Condition.HasFlag).</summary>
    public static class Flags {
      public static readonly Flag AxeCollected = new Flag("axe_collected");   // stored text unchanged: the wolf spawner in the cave scene reads it
      public static readonly Flag AxePracticed = new Flag("sword_practiced");
      public static readonly Flag AbrahamThanked = new Flag("abraham_thanked");
      public static readonly Flag RabbitMeatCollected = new Flag ("rabbit_meat_collected");
      public static readonly Flag AbrahamStepOne = new Flag("abraham_step_one");

      public static readonly Flag OpeningCompleted = new Flag("opening_completed");

      // Chapter 2
      public static readonly Flag AmbushSurvived = new Flag("ambush_survived");   // set when the bandit ambush cutscene ends
      public static readonly Flag DawnbreakRevealed = new Flag("dawnbreak_revealed");   // set by the orb cutscene: he is the anomaly, no branch of his own
      public static readonly Flag SkillTreeUnlocked = new Flag("skill_tree_unlocked");   // the skill tree screen opens once this is set
      public static readonly Flag HideoutKnown = new Flag("hideout_known");               // Simone told him where Banyorp is; the map marker appears

      // Chapter 3
      public static readonly Flag TookTheMoney = new Flag("took_the_money");
      public static readonly Flag SeekingTruth = new Flag("seeking_truth");
      public static readonly Flag CastleGateOpen = new Flag("castle_gate_open");     // the elites are down (end of part 1)
      public static readonly Flag CastleInnerOpen = new Flag("castle_inner_open");   // Penelope is down (end of part 2)

      // HUD reveals: the story turns these on when a piece of the screen should appear. CombatHud reads "hud_health".
      public static readonly Flag HudHealth = new Flag("hud_health");
      public static readonly Flag HudMana = new Flag("hud_mana");   // the mana bar appears once the affinity is chosen
    }

    /// <summary>
    /// Quest step ids (leaves and groups). The quest tree defines each step with its id, and conversations, interruptions and
    /// cutscene triggers point at the same value, so a mistyped id is a compile error. The text is what saves store: never rename one.
    /// </summary>
    public static class Steps {
     public static readonly QuestId JourneyToTheCapital = new QuestId("journey-to-the-capital");

      // Chapter 1 
      public static readonly QuestId Chapter1 = new QuestId("chapter-1");
      public static readonly QuestId TalkAbraham = new QuestId("talk_abraham");
      public static readonly QuestId CollectItems = new QuestId("Collect Items");
      public static readonly QuestId GetMap = new QuestId("get_map");
      public static readonly QuestId GetList = new QuestId("get_list");
      public static readonly QuestId GetDadsAxe = new QuestId("Get Dad's Old Axe");   // stored text unchanged (saves)
      public static readonly QuestId GetStarterAxe = new QuestId("get_starter_axe");   // stored text unchanged: the cave pickup's Requires Active uses it
      public static readonly QuestId DefeatDireWolves = new QuestId("defeat_dire_wolves");

      public static readonly QuestId MakeRations = new QuestId("make_rations");
      public static readonly QuestId TalkAbrahamRations = new QuestId("talk_abraham_rations");
      public static readonly QuestId GatherFood = new QuestId("gather_food");
      public static readonly QuestId GetWater = new QuestId("get_water");
      public static readonly QuestId GetPotato = new QuestId("get_potato");
      public static readonly QuestId GetRabbitMeat = new QuestId("get_rabbit_meat");
      public static readonly QuestId MakeStew = new QuestId("make_stew");
      public static readonly QuestId TalkAbrahamReady = new QuestId("talk_abraham_ready");

      // Chapter 2
      public static readonly QuestId Chapter2 = new QuestId("chapter-2");
      public static readonly QuestId TravelToCapital = new QuestId("travel_to_capital");
      public static readonly QuestId BanditAmbush = new QuestId("bandit_ambush");
      public static readonly QuestId SimoneWake = new QuestId("simone_wake");
      public static readonly QuestId ProveYourself = new QuestId("prove_yourself");
      public static readonly QuestId SparLoss = new QuestId("spar_loss");
      public static readonly QuestId KidsBeatYou = new QuestId("kids_beat_you");
      public static readonly QuestId TryTheOrbs = new QuestId("try_the_orbs");
      public static readonly QuestId OrbDawnward = new QuestId("touch_orb_dawnward");
      public static readonly QuestId OrbDawnshift = new QuestId("touch_orb_dawnshift");
      public static readonly QuestId OrbDawnreach = new QuestId("touch_orb_dawnreach");
      public static readonly QuestId OrbDawnforge = new QuestId("touch_orb_dawnforge");
      public static readonly QuestId OrbDawnbind = new QuestId("touch_orb_dawnbind");
      public static readonly QuestId OrbReveal = new QuestId("orb_reveal");
      public static readonly QuestId BeatKids = new QuestId("beat_kids");
      public static readonly QuestId BeatCarter = new QuestId("beat_carter");
      public static readonly QuestId BeatCarson = new QuestId("beat_carson");
      public static readonly QuestId TalkSimoneHideout = new QuestId("talk_simone_hideout");

      // Chapter 3
      public static readonly QuestId Chapter3 = new QuestId("chapter-3");
      public static readonly QuestId TravelToCastle = new QuestId("travel_to_castle");
      public static readonly QuestId CastleFight = new QuestId("castle_fight");   // no longer in the tree; kept for old saves
      public static readonly QuestId CastlePart1 = new QuestId("castle_part_1");
      public static readonly QuestId CastlePart2 = new QuestId("castle_part_2");
      public static readonly QuestId ReachChapel = new QuestId("reach_penelope_chapel");
      public static readonly QuestId CastleFinale = new QuestId("castle_finale");
      public static readonly QuestId ReachThrone = new QuestId("reach_banyorp_throne");
      public static readonly QuestId DefeatElites = new QuestId("defeat_elites");
      public static readonly QuestId DefeatPenelope = new QuestId("defeat_penelope");
      public static readonly QuestId DefeatBanyorp = new QuestId("defeat_banyorp");
      public static readonly QuestId BanyorpFate = new QuestId("banyorp_fate");
      public static readonly QuestId TakeTheMoney = new QuestId("take_the_money");
      public static readonly QuestId SeekTheTruth = new QuestId("seek_the_truth");
      public static readonly QuestId TalkAbrahamHome = new QuestId("sk_talk_dad");   // the homecoming, after Banyorp

      //Dire Wolf Cave
      public static readonly QuestId DireWolfCave = new QuestId("dire_wolf_cave");
      public static readonly QuestId AfterBanyorp = new QuestId("after_banyorp");
      public static readonly QuestId DenBreakSeal = new QuestId("den_break_seal");
      public static readonly QuestId DenHowlBraziers = new QuestId("den_howl_braziers");
      public static readonly QuestId DenElites = new QuestId("den_elites");
      public static readonly QuestId DenBoneStones = new QuestId("den_bone_stones");
      public static readonly QuestId DenMiniBoss = new QuestId("den_miniboss");
      public static readonly QuestId DenBoss = new QuestId("den_boss");
      
    }

    /// <summary>Everyone and everything in the scene the content talks about. The Inspector's id on the object must match one of these.</summary>
    [InteractableIds]
    public static class Who {

      public static readonly InteractableId Abraham = new InteractableId("abraham");
      public static readonly InteractableId Simone = new InteractableId("simone");

      /// <summary>The five orbs at the back of Simone's property, in ring order (Dawnbind wraps back round to Dawnward).</summary>
      public static readonly InteractableId OrbDawnward = new InteractableId("orb_dawnward");
      public static readonly InteractableId OrbDawnshift = new InteractableId("orb_dawnshift");
      public static readonly InteractableId OrbDawnreach = new InteractableId("orb_dawnreach");
      public static readonly InteractableId OrbDawnforge = new InteractableId("orb_dawnforge");
      public static readonly InteractableId OrbDawnbind = new InteractableId("orb_dawnbind");
      public static readonly InteractableId Penelope = new InteractableId("penelope");
      public static readonly InteractableId Banyorp = new InteractableId("banyorp");

      /// <summary>Simone's farm: the cooking spit, the milling table and the back well.</summary>
      public static readonly InteractableId SimoneSpit = new InteractableId("simone_spit");
      public static readonly InteractableId SimoneMill = new InteractableId("simone_mill");
      public static readonly InteractableId SimoneWell = new InteractableId("simone_well");
    }

    [InteractableIds]
    public static class Location {
      public static readonly InteractableId RanchGate = new InteractableId("ranch_gate");
      /// <summary>The narrow cut on the road to the capital. A trigger zone here raises Reach/"bandit_pass" and the ambush follows.</summary>
      public static readonly InteractableId BanditPass = new InteractableId("bandit_pass");
      /// <summary>Arriving at the castle (a QuestEventEmitter at the entrance in the BanyorpCastle scene raises Reach/"banyorp_castle").</summary>
      public static readonly InteractableId BanyorpCastle = new InteractableId("banyorp_castle");
      public static readonly InteractableId PenelopeChapel = new InteractableId("penelope_chapel");
      public static readonly InteractableId BanyorpThrone = new InteractableId("banyorp_throne");
    }

    /// <summary>Cutscene ids. Must match the cutscene graph's name (see Docs/Fantacode-Cutscenes.md).</summary>
    public static class CutsceneIds {
      public const string BanditAmbush = "bandit_ambush";
      public const string SimoneWake = "simone_wake";       // plays right after the scene change, not from a quest trigger (see SceneTransitionOnCutscene)
      public const string KidsBeatYou = "kids_beat_you";
      public const string OrbReveal = "orb_reveal";         // the orb scene: player, Simone and the twins Carter and Carson
    }

    /// <summary>The Defeat keys. Must match the "Quest Key" on each enemy's EnemyController3D in the scene (case-sensitive).</summary>
    public static class EnemyKeys {
      public const string DireWolf = "dire_wolf";   // the DireWolf prefab's Quest Key (the cave's Wolf Spawn makes these)
      public const string DireWolfElite = "dire_wolf_elite";
      public const string DireWolfMiniBoss = "dire_wolf_miniboss";
      public const string DireWolfBoss = "dire_wolf_boss";

      public const string Carter = "carter";   // Simone's son, Dawnbind. Twin of Carson
      public const string Carson = "carson";   // Simone's daughter, Dawnreach. Twin of Carter
      public const string BanyorpElite = "banyorp_elite";
      public const string Penelope = "penelope";
      public const string Banyorp = "banyorp";
    }

    /// <summary>Custom quest events. Raised by Unity adapters (ScriptedLoss) or by conversation effects, so they live here where both can see them.</summary>
    public static class StoryEvents {
      public const string Spar = "Spar";
      public const string SparLost = "lost";
      public const string Ending = "Ending";
      public const string TakeMoney = "take_money";
      public const string SeekTruth = "seek_truth";
    }


    [InteractableIds]
    public static class Crafting {
      public static readonly InteractableId HomeStove = new InteractableId("home_stove");
      public static readonly InteractableId SimoneCampfire = new InteractableId("simone_campfire");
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
