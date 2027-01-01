namespace GameModel {
  /// <summary>
  /// Handles for the "Bouncing Bobbi" mission (Wolfmoor prison break) and Jedburg's board of 12 founders.
  /// Reuses Jedburg from SkojoldborgModel.Who rather than declaring him again.
  /// Content files bring these names in with:  using static GameModel.BouncingBobbiModel;
  /// </summary>
  public static class BouncingBobbiModel {

    public static class Flags {
      // How the player got arrested (set by the arrest steps) and which attempts were failed (set by the minigames: a failed one can't be retried).
      public static readonly Flag ArrestedTrespass = new Flag("arrested_trespass");
      public static readonly Flag ArrestedPickpocket = new Flag("arrested_pickpocket");
      public static readonly Flag ArrestedOfficial = new Flag("arrested_official");
      public static readonly Flag ArrestedTavern = new Flag("arrested_tavern");
      public static readonly Flag FailedTrespass = new Flag("failed_trespass");
      public static readonly Flag FailedPickpocket = new Flag("failed_pickpocket");
      public static readonly Flag FailedOfficial = new Flag("failed_official");

      /// <summary>Set once she is identified as a girl. Until then every line spells her name "Bobby".</summary>
      public static readonly Flag BobbiRevealed = new Flag("bobbi_revealed");

      public static readonly Flag RiotBribe = new Flag("riot_bribe");
      public static readonly Flag RiotSelf = new Flag("riot_self");
      public static readonly Flag RiotFrame = new Flag("riot_frame");
    }

    public static class Steps {
      public static readonly QuestId BouncingBobbi = new QuestId("bouncing_bobbi");
      public static readonly QuestId RoadFromStormfang = new QuestId("bobbi_road_from_stormfang");
      public static readonly QuestId TalkJedburgBoard = new QuestId("bobbi_talk_jedburg_board");
      public static readonly QuestId ReadMoleLetter = new QuestId("bobbi_read_mole_letter");
      public static readonly QuestId TravelToHrafsnby = new QuestId("bobbi_travel_to_hrafsnby");

      public static readonly QuestId GetArrested = new QuestId("bobbi_1_1_get_arrested");
      public static readonly QuestId ArrestTrespass = new QuestId("bobbi_arrest_trespass");
      public static readonly QuestId ArrestPickpocket = new QuestId("bobbi_arrest_pickpocket");
      public static readonly QuestId ArrestOfficial = new QuestId("bobbi_arrest_official");
      public static readonly QuestId ArrestTavern = new QuestId("bobbi_arrest_tavern");

      public static readonly QuestId LocateBobbiGroup = new QuestId("bobbi_1_2_locate");
      public static readonly QuestId LocateBobbi = new QuestId("bobbi_locate_bobbi");

      public static readonly QuestId IncitedRiot = new QuestId("bobbi_1_3_incite_riot");
      public static readonly QuestId RiotBribe = new QuestId("bobbi_riot_bribe");
      public static readonly QuestId RiotSelf = new QuestId("bobbi_riot_self");
      public static readonly QuestId RiotFrame = new QuestId("bobbi_riot_frame");

      public static readonly QuestId Escape = new QuestId("bobbi_1_4_escape");
      public static readonly QuestId BeatGuards = new QuestId("bobbi_beat_guards");
      public static readonly QuestId HideBody = new QuestId("bobbi_hide_body");
      public static readonly QuestId WalkOut = new QuestId("bobbi_walk_out");

      // The board of 12: Bobby is first, the other 11 founders are PLACEHOLDER side quests.
      public static readonly QuestId FoundersBoard = new QuestId("founders_board");
      public static readonly QuestId[] FounderRescue = MakeFounders();

      static QuestId[] MakeFounders() {
        var ids = new QuestId[FoundersOnBoard - 1];
        for (int i = 0; i < ids.Length; i++) ids[i] = new QuestId("PLACEHOLDER_founder_" + (i + 2));
        return ids;
      }
    }

    [InteractableIds]
    public static class Who {
      public static readonly InteractableId Bobbi = new InteractableId("bobbi");   // the scene marker; Jedburg is SkojoldborgModel.Who.Jedburg
    }

    [InteractableIds]
    public static class Location {
      public static readonly InteractableId HrafsnbyVillage = new InteractableId("hrafsnby_village");
      public static readonly InteractableId Wolfmoor = new InteractableId("wolfmoor");
      public static readonly InteractableId PrisonFrontDoor = new InteractableId("wolfmoor_prison_front_door");
    }

    public static class EnemyKeys {
      public const string PrisonGuard = "wolfmoor_guard";
    }

    public static class CutsceneIds {
      public const string RoadFromStormfang = "stormfang_to_bobbi";
      public const string TavernBrawl = "bobbi_tavern_brawl";   // plays when all the arrest minigames have been failed
    }

    public static class StoryEvents {
      public const string Letter = "Letter";
      public const string MoleLetter = "bobbi_moved";
      public const string Arrest = "Arrest";   // Key = trespass | pickpocket | official; raised pass OR fail (both end in jail)
      public const string Riot = "Riot";       // Key = bribe | self | frame
      public const string Hide = "Hide";       // Key = body
    }

    public const int FoundersOnBoard = 12;
    public const int PrisonGuardCount = 4;   // PLACEHOLDER
  }
}
