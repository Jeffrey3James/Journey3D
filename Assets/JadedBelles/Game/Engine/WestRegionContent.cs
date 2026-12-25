using Conversations;
using GameModel;
using Quests;

namespace GameCore {
  /// <summary>Registers the western region's side quests and conversations. JourneyToTheEnd.AddContent calls it.</summary>
  public static class WestRegionContent {
    public static void AddContent (GameEngine e) {
      foreach (var quest in WestRegionModel.Quests) {
        e.Quests.AddSideQuest(WestRegionQuest.Build(quest));
        e.Register(WestRegionConversations.Giver(quest));
      }
      foreach (var secret in WestRegionModel.Secrets) e.Register(WestRegionConversations.Secret(secret));
    }
  }
}
