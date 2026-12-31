using GameModel;
using static GameModel.DireWolfDenModel;
using Enemies = GameModel.JourneyToTheEndModel.EnemyKeys;
using Loot = GameModel.JourneyToTheEndModel.Items;

namespace Quests {
  public static class DireWolfDenQuest {

    public static QuestNodeDef TheDenBelow () {
      return Q.Group(Steps.Den, "The Den Below").Sequential()
        .With(QuestTracking.SideKey, "1")
        .With("map_area", "DireWolfCave")
        .Grants(Loot.direWolfPelt, 10)
        .Add(
          // Opening the sealed gate raises Use/den_gate_seal.
          Q.Leaf(Steps.BreakSeal, "Open the Sealed Passage in the Dire Wolf Cave", ConditionTypes.Use, Den.SealGate.Value)
            .With("map_area", "DireWolfCave"),
          Q.Leaf(Steps.HowlBraziers, "Light the Howling Fires in Order", PuzzleEvent, Steps.HowlBraziers.Value),
          Q.Defeat(Steps.Elites, "Defeat the Pack Elites", Enemies.DireWolfElite, EliteCount),
          Q.Leaf(Steps.BoneStones, "Wake All the Bone Stones", PuzzleEvent, Steps.BoneStones.Value),
          Q.Defeat(Steps.MiniBoss, "Defeat the Alpha's Guard", Enemies.DireWolfMiniBoss, 1),
          Q.Defeat(Steps.Boss, "Slay the Dire Wolf Alpha", Enemies.DireWolfBoss, 1));
    }
  }
}
