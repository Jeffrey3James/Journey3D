using GameModel;

namespace Quests
{
    /// <summary>Example tree. The whole game is one root quest; every level uses the same node type.</summary>
    public static class SampleQuests
    {
    static readonly Item WoodenSword = new Item("wooden_sword", "Wooden Sword");
    static readonly Item BasicHerb = new Item("basic_herb","Basic Herb");
    static readonly Item CommonOre = new Item("common_ore", "Common Ore");

    public static QuestNodeDef FinishTheGame () {
      return Q.Group("finish_game", "Finish the Game").Sequential().Add(

          Q.Group("act1", "The Meadow").Sequential().Grants(Experience.XP, 50).Add(
              Q.Talk("talk_whiskers", "Speak with Old Whiskers", "old_whiskers").Grants(Experience.XP, 30),
              Q.Group("clear_meadow", "Clear the Meadow").Parallel().Grants(WoodenSword, 1).Add(
                  Q.Defeat("slimes", "Defeat slimes", "slime", 5).Grants(Experience.XP, 20),
                  Q.Collect("herbs", "Gather herbs", BasicHerb, 3))),

          // Player picks any 2 of 3; the third locks out when the threshold is met.
          Q.Group("act2", "Choose Your Allies").Parallel().AtLeast(2).Choice().Grants(Experience.XP, 100).Add(
              Q.Collect("ally_smith", "Help the blacksmith", CommonOre, 3).Grants(new Unlock("smithy", "Smithy")),
              Q.Defeat("ally_witch", "Help the witch", "bat", 4).Grants(new Unlock("potions", "Potions")),
              Q.Reach("ally_thief", "Find the thief's den", "thief_den").Grants(new Unlock("shortcuts", "Shortcuts"))),

          Q.Group("act3", "The Final Battle").Sequential().Add(
              Q.Defeat("defeat_boss", "Defeat the Shadow King", "shadow_king", 1).Grants(new Title("hero", "Hero"))));
    }
  }
}
