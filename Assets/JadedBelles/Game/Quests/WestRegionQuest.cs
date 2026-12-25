using GameModel;
using static GameModel.WestRegionModel;

namespace Quests {
  public static class WestRegionQuest {
    /// <summary>
    /// PLACEHOLDER side quest: go to the marked spot, then report back. Replace the steps with the real ones;
    /// keep the group id (def.Id) and the last step (def.ReturnStep), which the NPC's conversation looks for.
    /// </summary>
    public static QuestNodeDef Build (SideQuest def) {
      return Q.Group(def.Id, "PLACEHOLDER: " + def.GiverName + "'s Request").Sequential()
        .Sets(def.Done)
        .Add(
          Q.Reach(def.TaskStep, "PLACEHOLDER: Go to the " + def.GiverName + "'s spot", def.Spot),
          Q.Talk(def.ReturnStep, "Return to the " + def.GiverName, def.Giver));
    }
  }
}
