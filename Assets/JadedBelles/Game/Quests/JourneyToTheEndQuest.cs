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
      return Q.Group(Steps.JourneyToTheCapital, "Journey To The Capital").Sequential().Add(
        Chapter1()
        );
    }

    public static QuestNodeDef Chapter1 () {
      return Q.Group(Steps.Chapter1, "Chapter 1").Sequential()
        .Add(

          Q.Cutscene("opening-cutscene","Opening", "TestCutscene"),          

          Q.Talk(Steps.TalkAbraham, "Talk To Dad", Who.Abraham),

          Q.Group(Steps.CollectItems, "Gather Items").Parallel().Add(
            Q.Collect(Steps.GetMap,"Pick Up the Map",OneTimeItems.worldMap, 1),
            Q.Collect(Steps.GetList, "Collect Dad's List", OneTimeItems.dadsList, 1),

            Q.Group(Steps.GetDadsOldSword,"Get the Sword").Sequential().Add(
              Q.Collect(Steps.GetStarterSword,"Collect Dad's Old Sword", OneTimeItems.starterSword, 1)
              .Sets(Flags.SwordCollected)
              .UnlocksOpening(Openings.RabbitGate),

            Q.Group(Steps.TalkAbrahamRations,"Make Some Food").Sequential().Add(
              Q.Collect(Steps.GetPotato, "Collect A Potato", Items.potato, 3),
              Q.Collect(Steps.GetRabbitMeat, "Collect Some Rabbit Meat", Items.rabbitMeat, 1)
                .UnlocksOpening(Openings.BackRock)              
                ))));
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