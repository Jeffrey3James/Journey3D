namespace GameModel {
  /// <summary>Handles added when the numbered story tabs were joined into one campaign.</summary>
  public static class MainStoryModel {

    public static class Flags {
      public static readonly Flag MontaclayExtracted = new Flag("montaclay_extracted");
      public static readonly Flag IronfjordMineLost = new Flag("ironfjord_mine_lost");
    }

    [InteractableIds]
    public static class Who {
      public static readonly InteractableId Berber = new InteractableId("berber");
      public static readonly InteractableId Montaclay = new InteractableId("montaclay");
    }
  }
}
