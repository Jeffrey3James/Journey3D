using Conversations;
using GameModel;
using CraftingSystem.Cooking.Liquids;

using Quests;
using Items = GameModel.JourneyToTheEndModel.Items;
using static GameModel.JourneyToTheEndModel;
using CraftingSystem.Cooking.Kitchen;
using CraftingSystem;

namespace GameCore
{
  public static class JourneyToTheEnd {
    const float S = 0.025f;
    public static GameEngine Create () {
        var e = new GameEngine(JourneyToTheEndQuest.JourneyToTheCapital());
        e.PlayerLevels.SkillPointsLocked = true;   // no Skill Points until the orb scene opens the tree
        AddContent(e);
        return e;
    }

    public static void AddContent(GameEngine e) {
          AddConversations(e);
          AddInterruptions(e);
          AddCutscenes(e);
          AddRecipes(e);
          WestRegionContent.AddContent(e);
          WinthorpeContent.AddContent(e);
          LaterStoryContent.AddContent(e);
          MainStoryContent.AddContent(e);
        }

    static void AddConversations ( GameEngine e ) {
      e.Register(JourneyToTheEndConversations.AbrahamConversation());
      e.Register(JourneyToTheEndConversations.AbrahamAxeTipConversation());
      e.Register(JourneyToTheEndConversations.SimoneConversation());
      e.Register(JourneyToTheEndConversations.OrbDawnwardConversation());
      e.Register(JourneyToTheEndConversations.OrbDawnshiftConversation());
      e.Register(JourneyToTheEndConversations.OrbDawnreachConversation());
      e.Register(JourneyToTheEndConversations.OrbDawnforgeConversation());
      e.Register(JourneyToTheEndConversations.OrbDawnbindConversation());
      e.Register(JourneyToTheEndConversations.PenelopeConversation());
      e.Register(JourneyToTheEndConversations.BanyorpConversation());
      e.Register(JourneyToTheEndConversations.BanyorpAftermathConversation());

      e.Register(SkojoldborgConversations.ChristianTowersConversation());
      SkojoldborgContent.AddConversations(e);
    }

    /// <summary>
    /// Conversations the game forces on the player (they stop, turn to look at the speaker if close, and the dialogue opens).
    /// Same shape as PlayCutsceneWhen: a quest step reaching a state starts it, once.
    /// </summary>
    static void AddInterruptions ( GameEngine e ) {
      // Picking up Dad's axe completes "get_starter_sword" (the stored id kept its old text) and wakes the wolves.
      // Dad speaks right then; no walking back to him.
      e.InterruptWhen(Steps.GetStarterAxe, NodeState.Completed, JourneyToTheEndConversations.Convos.AbrahamAxeTip, Who.Abraham);

      // Chapter 3: each boss speaks as their fight begins, and the choice comes up when Banyorp falls.
      e.InterruptWhen(Steps.DefeatPenelope, NodeState.Active, JourneyToTheEndConversations.Convos.Penelope, Who.Penelope);
      e.InterruptWhen(Steps.DefeatBanyorp, NodeState.Active, JourneyToTheEndConversations.Convos.BanyorpTaunt, Who.Banyorp);
      e.InterruptWhen(Steps.DefeatBanyorp, NodeState.Completed, JourneyToTheEndConversations.Convos.BanyorpAftermath, Who.Banyorp);

      // Reign of Glory: the letter arrives by itself, and Ansly speaks as her fight starts and when she falls.
      // The second one plays the gate cutscene, which completes the raid.
      e.InterruptWhen(SkojoldborgModel.Steps.ReadLetter, NodeState.Active, SkojoldborgConversations.Convos.Letter);
      e.InterruptWhen(SkojoldborgModel.Steps.DefeatAnsly, NodeState.Active, SkojoldborgConversations.Convos.AnslyGate, SkojoldborgModel.Who.Ansly);
      e.InterruptWhen(SkojoldborgModel.Steps.DefeatAnsly, NodeState.Completed, SkojoldborgConversations.Convos.AnslyDefeated, SkojoldborgModel.Who.Ansly);
    }

    /// <summary>
    /// Cutscenes the story starts by itself. The same shape as AddInterruptions: a quest step reaching a state starts it, once.
    /// </summary>
    static void AddCutscenes ( GameEngine e ) {
      // Reaching the pass completes "travel_to_capital", which makes "bandit_ambush" Active; the jump plays right then.
      // The step is a Q.Cutscene, so it completes when the cutscene ends and the quest moves on to "simone_wake".
      e.PlayCutsceneWhen(Steps.BanditAmbush, NodeState.Active, CutsceneIds.BanditAmbush);

      // After the scripted loss: "kids_beat_you" plays the moment it becomes Active, which is when "spar_loss" completes.
      // NOT here: "simone_wake". It has to wait for the SimoneProperty scene to load, so SceneTransitionOnCutscene starts it.
      e.PlayCutsceneWhen(Steps.KidsBeatYou, NodeState.Active, CutsceneIds.KidsBeatYou);

      // The fifth orb touched completes "try_the_orbs", which makes "orb_reveal" Active: the orb cutscene plays right then.
      e.PlayCutsceneWhen(Steps.OrbReveal, NodeState.Active, CutsceneIds.OrbReveal);
    }

    static void AddRecipes ( GameEngine e ) {
      QualityTable<int> journeyWaterQualityTable = new QualityTable<int>(10, 15, 20, 30);
      e.Recipes.Add(new Recipe("noodle", "Noodle").Give(Items.noodle, 4));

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
          .Give(CraftableConsumables.rabbitStew, 1));

      e.Recipes.Add(
        new CookedRecipe(
          "chicken_noodle_soup",
          "chicken Noodle Soup",
          10f, 15f, journeyWaterQualityTable)
        .Need(Items.chickenMeat, 2)
        .Need(Items.noodle, 2)
        .NeedLiquid(Liquid.Water, 1)
        );


    }
  }
}
