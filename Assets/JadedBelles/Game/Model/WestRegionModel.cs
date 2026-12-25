namespace GameModel {
  /// <summary>
  /// Names for the western open-world region (Ravnholm, Wolfmoor, Ironfjord): people, secrets, quest spots and side quests.
  /// Everything marked PLACEHOLDER is meant to be renamed and rewritten; keep ids once a save file has seen them.
  /// </summary>
  public static class WestRegionModel {

    [InteractableIds]
    public static class Who {
      public static readonly InteractableId RavnholmSteward = new InteractableId("west_ravnholm_steward");
      public static readonly InteractableId RavnholmSmith = new InteractableId("west_ravnholm_smith");
      public static readonly InteractableId WolfmoorHunter = new InteractableId("west_wolfmoor_hunter");
      public static readonly InteractableId IronfjordFerryman = new InteractableId("west_ironfjord_ferryman");
      public static readonly InteractableId CairnKeeper = new InteractableId("west_cairn_keeper");
      public static readonly InteractableId HollowWidow = new InteractableId("west_hollow_widow");

      public static readonly InteractableId Secret1 = new InteractableId("west_secret_1");
      public static readonly InteractableId Secret2 = new InteractableId("west_secret_2");
      public static readonly InteractableId Secret3 = new InteractableId("west_secret_3");
      public static readonly InteractableId Secret4 = new InteractableId("west_secret_4");
      public static readonly InteractableId Secret5 = new InteractableId("west_secret_5");
      public static readonly InteractableId Secret6 = new InteractableId("west_secret_6");
    }

    /// <summary>One side quest: talk, accept, go to a marked spot, come back.</summary>
    public sealed class SideQuest {
      public readonly InteractableId Giver;
      public readonly string GiverName;
      public SideQuest (InteractableId giver, string giverName) { Giver = giver; GiverName = giverName; }

      public string Id { get { return "side_" + Giver.Value; } }
      public string TaskStep { get { return Id + "_task"; } }
      public string ReturnStep { get { return Id + "_return"; } }
      public string Spot { get { return Giver.Value + "_spot"; } }       // the Reach key of the marked spot
      public Flag Done { get { return new Flag(Id + "_done"); } }
    }

    public static readonly SideQuest[] Quests = {
      new SideQuest(Who.RavnholmSteward, "Ravnholm Steward"),
      new SideQuest(Who.RavnholmSmith, "Ravnholm Smith"),
      new SideQuest(Who.WolfmoorHunter, "Wolfmoor Hunter"),
      new SideQuest(Who.IronfjordFerryman, "Ironfjord Ferryman"),
      new SideQuest(Who.CairnKeeper, "Cairn Keeper"),
      new SideQuest(Who.HollowWidow, "Widow of the Hollow Fields"),
    };

    public static readonly InteractableId[] Secrets = { Who.Secret1, Who.Secret2, Who.Secret3, Who.Secret4, Who.Secret5, Who.Secret6 };

    public static Flag SecretFound (InteractableId secret) { return new Flag(secret.Value + "_found"); }
  }
}
