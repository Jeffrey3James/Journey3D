using GameModel;
using static GameModel.SkojoldborgModel;

namespace Quests {
  public static class SkojoldborgQuest {

    /// <summary>The whole campaign slice: take the Reach, then Reign of Glory. Attach under your chapter group.</summary>
    public static QuestNodeDef Campaign () {
      return Q.Group(new QuestId("skojoldborg_campaign"), "Skojoldborg").Sequential().Add(
        RegainSkojoldborgReach(),
        ReignOfGloryMission());
    }

    public static QuestNodeDef RegainSkojoldborgReach () {
      return Q.Group(Steps.RegainReach, "Regain Skojoldborg Reach").Sequential().Add(

        // Part 1.1 (sequential): library puzzles for the key, then clear the atrium
        Q.Group(Steps.Part11, "The Library and the Atrium").Sequential().Add(
          Q.Leaf(Steps.LibraryPuzzles, "Solve the Library Puzzles", StoryEvents.Puzzle, "library", LibraryPuzzleCount),
          Q.Defeat(Steps.ClearAtrium, "Clear the Atrium", EnemyKeys.AtriumGuard, 1)),   // PLACEHOLDER count

        // Part 1.2: defeat Lt. Thornyell, then Christian points to the four towers
        Q.Group(Steps.Part12, "Lt. Thornyell").Sequential().Add(
          Q.Defeat(Steps.DefeatThornyell, "Defeat Lt. Thornyell", EnemyKeys.Thornyell, 1)
            .Sets(Flags.ThornyellDefeated),
          Q.Talk(Steps.TalkChristianTowers, "Talk to Christian", Who.Christian)),

        // Part 1.3: four towers, any order. Each: puzzle in, group of elites, puzzle out.
        Q.Group(Steps.Part13, "Clear the Four Towers").Parallel().Add(
          Tower(0), Tower(1), Tower(2), Tower(3)),

        // Part 1.4: on the way back to the atrium, Mary the Fogger (dungeon final boss)
        Q.Group(Steps.Part14, "The Fogger").Sequential().Add(
          Q.Defeat(Steps.DefeatMary, "Defeat Mary The Fogger", EnemyKeys.Mary, 1)
            .Sets(Flags.SkojoldborgReclaimed)));
    }

    static QuestNodeDef Tower (int i) {
      return Q.Group(Steps.TowerGroup[i], "Tower " + (i + 1)).Sequential().Add(
        Q.Leaf(Steps.TowerPuzzleIn[i], "Open the Tower", StoryEvents.Puzzle, "tower_" + (i + 1) + "_in"),
        Q.Defeat(Steps.TowerElites[i], "Defeat the Elites", EnemyKeys.TowerElite, ElitesPerTower),
        Q.Leaf(Steps.TowerPuzzleOut[i], "Find the Way Out", StoryEvents.Puzzle, "tower_" + (i + 1) + "_out"));
    }

    public static QuestNodeDef ReignOfGloryMission () {
      return Q.Group(Steps.ReignOfGlory, "Reign of Glory").Sequential().Add(
        Q.Talk(Steps.FeastWalk, "The Feast", Who.Jedburg),
        Q.Leaf(Steps.ReadLetter, "Read Jedburg's Letter", StoryEvents.Letter, StoryEvents.LetterRead),
        StormfangRaid());
    }

    public static QuestNodeDef StormfangRaid () {
      return Q.Group(Steps.Stormfang, "Raid on Stormfang").Sequential().Add(
        Q.Reach(Steps.EnterStormfang, "Enter Stormfang", Location.StormfangCity.Value),

        // Part 1.1 (parallel): starve them out
        Q.Group(Steps.Part11Storm, "Cut Their Supplies").Parallel().Add(
          Q.Leaf(Steps.BurnFoodBank, "Set the Food Bank on Fire", StoryEvents.Sabotage, "food_bank"),
          Q.Leaf(Steps.FeedHorses, "Taint the Horses' Feed", StoryEvents.Sabotage, "stable")),

        // Part 1.2 (sequential): the armory
        Q.Group(Steps.Part12Storm, "The Armory").Sequential().Add(
          Q.Reach(Steps.ReachArmory, "Get to the Armory", Location.Armory.Value),
          Q.Leaf(Steps.CaptureArmory, "Capture the Armory", StoryEvents.Survive, "armory"),   // the survival minigame
          Q.Leaf(Steps.LockpickManifest, "Learn About the Munitions Transport", StoryEvents.Puzzle, "lockpick_manifest")),

        // Part 1.3 (parallel): the 8 locations
        Q.Group(Steps.Part13Storm, "Destroy the Munitions").Parallel().Add(
          Q.Leaf(Steps.DestroyMunitions, "Destroy the Munitions Caches", StoryEvents.Munitions, StoryEvents.CacheDestroyed, MunitionsCacheCount)),

        // Part 1.4 (sequential): the gate, then General #4 Antzy Ansly, then the finale
        Q.Group(Steps.Part14Storm, "The Transport Gate").Sequential().Add(
          Q.Reach(Steps.LocateMechanism, "Locate the Gate Mechanism", Location.GateMechanismRoom.Value),
          Q.Collect(Steps.StealMechanism, "Steal the Mechanism", Items.gateMechanism, 1)
            .Sets(Flags.GateMechanismStolen),
          Q.Defeat(Steps.DefeatAnsly, "Defeat Antzy Ansly", EnemyKeys.AntzyAnsly, 1),
          Q.Cutscene(Steps.GateOpens, "The Gate Opens", CutsceneIds.GateOpens)));
    }

    /// <summary>PLACEHOLDER side quest: Abraham's past. Real steps to be designed. Started by the feast conversation's flag.</summary>
    public static QuestNodeDef AbrahamsPastPlaceholder () {
      return Q.Group(Steps.AbrahamsPast, "PLACEHOLDER: Abraham's Past").Sequential()
        .Describe("PLACEHOLDER. Jedburg says to seek out Sinessa, who used to live on the path to Dragonmoor.")
        .Add(Q.Talk(Steps.TalkSinessa, "PLACEHOLDER: Find Sinessa", Who.Sinessa),
        BouncingBobbiQuest.Mission());      
    }
  }
}
