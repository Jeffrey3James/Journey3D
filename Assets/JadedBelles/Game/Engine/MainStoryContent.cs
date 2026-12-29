using Conversations;
using GameModel;
using Quests;
using C = Conversations.MainStoryConversations;
using Ids = Conversations.MainStoryConversations.Convos;
using Bobbi = Conversations.BouncingBobbiConversations;

namespace GameCore {
  /// <summary>Conversations and forced dialogue for the main story. JourneyToTheEnd.AddContent calls it.</summary>
  public static class MainStoryContent {
    public static void AddContent (GameEngine e) {
      e.Register(C.PlanConversation()); e.Register(C.GateConversation()); e.Register(C.BooksConversation());
      e.Register(C.ValeriaConversation()); e.Register(C.NoCodeWordConversation()); e.Register(C.FerryConversation());
      e.Register(C.OneMoreFileConversation()); e.Register(C.HelgaConversation());

      // Tab 1 (Berber's plan and Montaclay's ferry are walk-up talks as well as usable from the NPC)
      On(e, "sk_plan", NodeState.Active, Ids.Plan);
      On(e, "sk_gate", NodeState.Completed, Ids.Gate);
      // Tab 3
      var road = BouncingBobbiModel.Steps.RoadFromStormfang;
      // Not "once": if the scene was already watched some other way, the step must still be able to finish.
      if (e.Quests.Get(road) != null) e.PlayCutsceneWhen(road, NodeState.Active, BouncingBobbiModel.CutsceneIds.RoadFromStormfang, false);
      On(e, "bobbi_talk_jedburg_board", NodeState.Active, Bobbi.Convos.JedburgBoard);
      On(e, "bobbi_read_mole_letter", NodeState.Active, Bobbi.Convos.MoleLetter);
      On(e, "bobbi_travel_to_hrafsnby", NodeState.Active, Bobbi.Convos.DropOff);
      // Tabs 4, 5
      On(e, "tf_valeria", NodeState.Completed, Ids.Valeria);
      On(e, "hc_books", NodeState.Completed, Ids.Books);
      // Tabs 7, 8
      On(e, "em_letter", NodeState.Active, Ids.NoCodeWord);
      On(e, "em_ferry", NodeState.Active, Ids.Ferry);
      On(e, "em_2_1", NodeState.Active, Ids.OneMoreFile);
      On(e, "ln_helga", NodeState.Completed, Ids.Helga);
    }

    static void On (GameEngine e, string step, NodeState state, ConversationId id) {
      var quest = new QuestId(step);
      if (e.Quests.Get(quest) != null) e.InterruptWhen(quest, state, id);
    }
  }
}
