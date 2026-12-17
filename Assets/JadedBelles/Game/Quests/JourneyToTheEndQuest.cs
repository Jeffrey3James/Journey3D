using GameModel;
using static GameModel.JourneyToTheEndModel;

namespace Quests {
  public static class JourneyToTheEndQuest {

    // Opens canister loadout slot 1 so the Standard Pot can be equipped. This id is what
    // InventorySystem.CanisterLoadout.UnlockId(0) returns; Quests can't reference the Inventory
    // assembly, so it is spelled out here. Slots 2 and 3 are "canister_slot_2" / "canister_slot_3".
    static readonly Unlock CanisterSlotOne = new Unlock("canister_slot_1", "Canister Slot 1");
    static readonly Unlock CanisterSlotTwo = new Unlock("canister_slot_2", "Canister Slot 2");
    static readonly Unlock CanisterSlotThree = new Unlock("canister_slot_3", "Canister Slot 3");


    public static QuestNodeDef JourneyToTheCapital () {
      return Q.Group("journey-to-the-capital", "Journey To The Capital").Sequential().Add(
        Chapter1()
        );
    }

    public static QuestNodeDef Chapter1 () {
      return 
        
        Q.Group("chapter-1", "Chapter 1").Sequential()
        .Add(
          Q.Cutscene("opening-cutscene","Opening", "TestCutscene"),          

          Q.Group("Collect Items", "Gather Items").Parallel().Add(
            Q.Collect("get_map","Pick Up the Map",OneTimeItems.worldMap, 1),
            Q.Collect("get_list", "Collect Dad's List", OneTimeItems.dadsList, 1),

            Q.Group("Get Dad's Old Sword","").Sequential().Add(
              Q.Collect("get_starter_sword","Collect Dad's Old Sword", OneTimeItems.starterSword, 1)

              .Sets(Flags.SwordCollected)
              .UnlocksOpening(Openings.BackRock)              
              .UnlocksOpening(Openings.RabbitGate)),


          MakeRations())); 
    }

    public static QuestNodeDef DireWolfCavern() {
      return MakeRations();
    }

    public static QuestNodeDef TalkToDad () {
      return Q.Group("collect-travel-items", "Welcome").Sequential().Grants(Experience.XP, 15).Add(
        Q.Talk("talk_abraham", "Talk to Dad", Who.Abraham)
        .Grants(OneTimeItems.CanisterOne, 1)
        .Grants(CanisterSlotOne, 1),
        

        Q.Group("Collect Items", "Collect").Parallel().Add(
          Q.Collect("get_map", "Pick Up the Map", OneTimeItems.worldMap, 1),

          Q.Group("sword_training", "Dad's Sword").Sequential().Add(
            Q.Collect("get_starter_sword", "Collects Dad's Sword", OneTimeItems.starterSword, 1),
            Q.Talk("talk_abraham_sword", "Show Dad the sword", Who.Abraham)
              .Sets(Flags.SwordCollected)
              .UnlocksOpening(Openings.RabbitGate),

            Q.Talk("talk_abraham_sword", "Show Dad the sword", Who.Abraham),
            Q.Leaf("practice_sword", "Practice with your Sword", ConditionTypes.Defeat, "rabbit", 3)
              .Sets(Flags.SwordPracticed)),

          Q.Collect("get_list", "Collect Dad's List", OneTimeItems.dadsList, 1)));
    }

    public static QuestNodeDef MakeRations () {
      return Q.Group("make_rations", "Make Rations").Sequential().Sets(Flags.HudHealth).Add(
        Q.Talk("talk_abraham_rations", "Talk to Dad", Who.Abraham)
          .Grants(OneTimeItems.CanisterOne, 1)
          .Grants(CanisterSlotOne,2),
        
        Q.Collect("get_potato", "Dig up a Potato", Items.potato, 1),
        Q.Leaf("make_stew", "Make the Rabbit Stew", JourneyEvents.Craft, "rabbit_stew"));
    }
  }

  public static class JourneyEvents {
    public const string Herd = "Herd";     // an animal reached where it belongs; Key = animal id
    public const string Dodge = "Dodge";   // rolled through an incoming attack; Key = what attacked
    public const string Draw = "Draw";     // finished a pattern stroke; Key = swipe | v | l | z
    public const string Cast = "Cast";     // cast an ability; Key = ability id
    public const string Craft = "Craft";   // finished crafting; Key = recipe id
  }
}