using GameModel;
using static GameModel.BouncingBobbiModel;

namespace Quests {
  public static class BouncingBobbiQuest {

    public static QuestNodeDef Mission () {
      return Q.Group(Steps.BouncingBobbi, "Bouncing Bobbi").Sequential().Add(
        // The long scene that joins the Stormfang raid to this mission (MainStoryContent starts it).
        Q.Cutscene(Steps.RoadFromStormfang, "The Road from Stormfang", CutsceneIds.RoadFromStormfang),
        Q.Talk(Steps.TalkJedburgBoard, "Talk to Jedburg", SkojoldborgModel.Who.Jedburg),
        Q.Leaf(Steps.ReadMoleLetter, "Read the Mole's Letter", StoryEvents.Letter, StoryEvents.MoleLetter),
        Q.Reach(Steps.TravelToHrafsnby, "Travel to Hrafsnby Village", Location.HrafsnbyVillage.Value),

        // Part 1.1: get arrested. Any one route is enough; the others lock out.
        // A minigame raises Arrest/<key> whether it was passed or failed (the flag records which way). Failed ones can't be retried.
        // If all three are failed, the host plays the tavern cutscene, which is the fourth route.
        Q.Group(Steps.GetArrested, "Get Arrested").Parallel().AtLeast(1).Add(
          Q.Leaf(Steps.ArrestTrespass, "Trespass", StoryEvents.Arrest, "trespass").Sets(Flags.ArrestedTrespass),
          Q.Leaf(Steps.ArrestPickpocket, "Pick a Pocket", StoryEvents.Arrest, "pickpocket").Sets(Flags.ArrestedPickpocket),
          Q.Leaf(Steps.ArrestOfficial, "Harass a Government Official", StoryEvents.Arrest, "official").Sets(Flags.ArrestedOfficial),
          Q.Cutscene(Steps.ArrestTavern, "Get Thrown Out of the Tavern", CutsceneIds.TavernBrawl).Sets(Flags.ArrestedTavern)),

        // Part 1.2: she is only a marker on the screen until you talk to her.
        Q.Group(Steps.LocateBobbiGroup, "Find the Prisoner").Sequential().Add(
          Q.Talk(Steps.LocateBobbi, "Locate Bobby", Who.Bobbi)),

        // Part 1.3: incite a riot, one of three ways.
        Q.Group(Steps.IncitedRiot, "Incite a Riot").Parallel().AtLeast(1).Add(
          Q.Leaf(Steps.RiotBribe, "Bribe Someone", StoryEvents.Riot, "bribe").Sets(Flags.RiotBribe),
          Q.Leaf(Steps.RiotSelf, "Start It Yourself", StoryEvents.Riot, "self").Sets(Flags.RiotSelf),
          Q.Leaf(Steps.RiotFrame, "Frame Someone", StoryEvents.Riot, "frame").Sets(Flags.RiotFrame)),

        // Part 1.4: escape.
        Q.Group(Steps.Escape, "Escape").Sequential().Add(
          Q.Defeat(Steps.BeatGuards, "Beat Up the Guards", EnemyKeys.PrisonGuard, PrisonGuardCount),
          Q.Leaf(Steps.HideBody, "Hide the Bodies", StoryEvents.Hide, "body"),
          Q.Defeat(new QuestId("bb_joshua"), "Defeat Joshua, the Jailer", "joshua_jailer", 1),
          Q.Reach(Steps.WalkOut, "Walk Out the Front Door", Location.PrisonFrontDoor.Value)));
    }

    /// <summary>
    /// Jedburg's board: Bobby is first (the mission above); the other 11 founders are PLACEHOLDER side quests.
    /// Completing all 12 grants the "amazing award" (PLACEHOLDER: add .Grants(...) once the reward exists).
    /// Attach next to the mission, not inside it, so the side quests stay optional.
    /// </summary>
    public static QuestNodeDef FoundersBoardQuest () {
      var board = Q.Group(Steps.FoundersBoard, "The Founders").Parallel().AllOf()
        .Describe("PLACEHOLDER. Rescue the 11 other captured founders. Jedburg's board has 12 pictures; Bobby is the first.");
      for (int i = 0; i < Steps.FounderRescue.Length; i++) {
        board.Add(Q.Manual(Steps.FounderRescue[i], "PLACEHOLDER: Rescue Founder " + (i + 2)));
      }
      return board;
    }
  }
}
