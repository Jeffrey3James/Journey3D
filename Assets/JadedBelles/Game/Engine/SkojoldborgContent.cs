using Conversations;
using GameModel;
using Quests;

namespace GameCore
{
  /// <summary>
  /// Registers the conversations for the Skojoldborg campaign and the Bouncing Bobbi mission.
  /// JourneyToTheEnd.AddContent calls it.
  /// The quests are attached separately: SkojoldborgQuest.Campaign() and BouncingBobbiQuest.Mission() / FoundersBoardQuest().
  /// </summary>
  public static class SkojoldborgContent {
    public static void AddConversations ( GameEngine e ) {
      e.Register(SkojoldborgConversations.FeastWalkConversation());
      e.Register(SkojoldborgConversations.LetterConversation());
      e.Register(SkojoldborgConversations.AnslyGateConversation());
      e.Register(SkojoldborgConversations.AnslyShedsPackConversation());
      e.Register(SkojoldborgConversations.AnslyDefeatedConversation());

      AddReach(e);

      e.Register(BouncingBobbiConversations.JedburgBoardConversation());
      e.Register(BouncingBobbiConversations.MoleLetterConversation());
      e.Register(BouncingBobbiConversations.DropOffConversation());
      e.Register(BouncingBobbiConversations.BobbyCellConversation());
    }

    static void AddReach ( GameEngine e ) {
      e.Register(ReachConversations.Passage());
      e.Register(ReachConversations.Library());
      e.Register(ReachConversations.Result());
      On(e, new QuestId("sk_hall"), ReachConversations.Convos.Passage);
      On(e, SkojoldborgModel.Steps.LibraryPuzzles, ReachConversations.Convos.Library);
      for (int i = 0; i < 4; i++) {
        e.Register(ReachConversations.Report(i));
        On(e, SkojoldborgModel.Steps.TowerGroup[i], ReachConversations.Convos.Reports[i]);
      }
      On(e, SkojoldborgModel.Steps.DefeatMary, ReachConversations.Convos.Result);
    }

    static void On ( GameEngine e, QuestId step, ConversationId id ) {
      if (e.Quests.Get(step) != null) e.InterruptWhen(step, NodeState.Completed, id);
    }
  }
}
