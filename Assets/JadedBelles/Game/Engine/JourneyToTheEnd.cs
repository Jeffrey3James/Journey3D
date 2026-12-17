using Conversations;
using GameModel;
using CraftingSystem.Cooking.Liquids;

using Quests;
using Items = GameModel.JourneyToTheEndModel.Items;
using static GameModel.JourneyToTheEndModel;
using CraftingSystem.Cooking.Kitchen;

namespace GameCore
{
  public static class JourneyToTheEnd {
    const float S = 0.025f;
    public static GameEngine Create () {
        var e = new GameEngine(JourneyToTheEndQuest.JourneyToTheCapital());
        AddContent(e);
        return e;
    }

    public static void AddContent(GameEngine e) {
          AddConversations(e);
          AddInterruptions(e);
          AddRecipes(e);
        }

    static void AddConversations ( GameEngine e ) {
      e.Register(JourneyToTheEndConversations.AbrahamConversation());
      e.Register(JourneyToTheEndConversations.AbrahamSwordTipConversation());
      //e.Register(JourneyToTheEndConversations.AbrahamStartingConversation());
    }

    /// <summary>
    /// Conversations the game forces on the player (they stop, turn to look at the speaker if close, and the dialogue opens).
    /// Same shape as PlayCutsceneWhen: a quest step reaching a state starts it, once.
    /// </summary>
    static void AddInterruptions ( GameEngine e ) {
      // Picking up Dad's sword completes "get_starter_sword". Dad speaks right then; no walking back to him.
      e.InterruptWhen(Steps.GetStarterSword, NodeState.Completed, JourneyToTheEndConversations.Convos.AbrahamSwordTip, Who.Abraham);

      e.InterruptWhen(Steps.TalkAbraham, NodeState.Available,
        JourneyToTheEndConversations.Convos.AbrahamStartingDialogue, Who.Abraham);
    }

    static void AddRecipes ( GameEngine e ) {
      QualityTable<int> journeyWaterQualityTable = new QualityTable<int>(10, 15, 20, 30);

      e.Recipes.Add(
          new CookedRecipe(
              "rabbit_stew",
              "Rabbit Stew",
              8f,    // cook seconds
              20f,   // burn window: seconds you have to take it once it is done
              journeyWaterQualityTable
          )
          .Need(Items.rabbitMeat, 1)
          .Need(Items.potato, 1)
          .NeedLiquid(Liquid.Water, 1)
          .Give(CraftableConsumables.rabbitStew, 1)
      );
    }
  }
}
