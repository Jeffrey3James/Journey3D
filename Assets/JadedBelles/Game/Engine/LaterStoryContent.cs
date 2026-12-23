using GameModel;
using Conversations;
using Quests;
using C = Conversations.LaterStoryConversations;
using Ids = Conversations.LaterStoryConversations.Convos;

namespace GameCore {
  /// <summary>Call LaterStoryContent.AddContent(e) where the campaign engine is built.</summary>
  public static class LaterStoryContent {
    public static void AddContent (GameEngine e) {
      e.Register(C.MoleLetterConversation()); e.Register(C.FerryConversation()); e.Register(C.ArtifactConversation()); e.Register(C.DockReturnConversation());
      e.Register(C.JunbergConversation()); e.Register(C.SinessaFlashbackConversation()); e.Register(C.DesmonConversation());
      e.Register(C.BanyorpAsksConversation()); e.Register(C.WesleyanConversation()); e.Register(C.DiagnosisConversation());

      Start(e, "tn_mole_letter", Ids.MoleLetter);
      Start(e, "tn_leave_artifact", Ids.Artifact);
      Start(e, "ln_junberg", Ids.Junberg);
      Start(e, "ss_stranger", Ids.Desmon);
      // Walk-up talks (sinessa_flashback, bjorndale_1, bjorndale_2, banyorp_medicine, wesleyan_1, wesleyan_2) go on the NPC in the scene.
    }

    static void Start (GameEngine e, string step, ConversationId id) {
      var quest = new QuestId(step);
      if (e.Quests.Get(quest) != null) e.InterruptWhen(quest, NodeState.Active, id);   // side quests may not be attached
    }
  }
}
