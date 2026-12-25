using Conversations;
using GameModel;

namespace GameCore
{
  /// <summary>
  /// Registers the conversations for the Skojoldborg campaign and the Bouncing Bobbi mission.
  /// Nothing calls it yet: add  SkojoldborgContent.AddConversations(e);  where the campaign's engine is built.
  /// The quests are attached separately: SkojoldborgQuest.Campaign() and BouncingBobbiQuest.Mission() / FoundersBoardQuest().
  /// </summary>
  public static class SkojoldborgContent {
    public static void AddConversations ( GameEngine e ) {
      e.Register(SkojoldborgConversations.FeastWalkConversation());
      e.Register(SkojoldborgConversations.LetterConversation());
      e.Register(SkojoldborgConversations.AnslyGateConversation());
      e.Register(SkojoldborgConversations.AnslyShedsPackConversation());
      e.Register(SkojoldborgConversations.AnslyDefeatedConversation());

      e.Register(BouncingBobbiConversations.JedburgBoardConversation());
      e.Register(BouncingBobbiConversations.MoleLetterConversation());
      e.Register(BouncingBobbiConversations.DropOffConversation());
      e.Register(BouncingBobbiConversations.BobbyCellConversation());
    }
  }
}
