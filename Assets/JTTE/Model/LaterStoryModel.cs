namespace GameModel {
  /// <summary>
  /// Handles for Thief in the Night, the Late Night Request and the three side quests
  /// (Sinessa's Session, the Penelope Cure, the Christian and Jebediah raid).
  /// Anything marked PLACEHOLDER is not decided in the story doc.
  /// </summary>
  public static class LaterStoryModel {

    [InteractableIds]
    public static class Items {
      public static readonly Item creationKey = new Item("creation_center_key", "Copied Artifact Key").As(ItemKind.Quest).Stacks(1);
      public static readonly Item codePhoto = new Item("code_photo", "Photo of Four Tattoos").As(ItemKind.Quest).Stacks(1);
      public static readonly Item emberBerry = new Item("ember_berry", "Ember Berry").As(ItemKind.Quest).Stacks(10);
    }

    public static class Flags {
      public static readonly Flag BribedDbt = new Flag("dbt_bribed");
      public static readonly Flag BarteredDbt = new Flag("dbt_bartered");
      public static readonly Flag ArtifactLeft = new Flag("artifact_left_behind");
      public static readonly Flag XterditeCurse = new Flag("xterdite_curse_revealed");
      public static readonly Flag HelpedBanyorp = new Flag("banyorp_raid_lab");
      public static readonly Flag BanyorpJoined = new Flag("banyorp_joined_resistance");
      public static readonly Flag ChristianSecondGear = new Flag("christian_second_gear");
      public static readonly Flag JebediahPresumedDead = new Flag("jebediah_presumed_dead");
    }

    [InteractableIds]
    public static class Who {
      public static readonly InteractableId Bjorndale = new InteractableId("bjorndale");
      public static readonly InteractableId Junberg = new InteractableId("junberg");
      public static readonly InteractableId Desmon = new InteractableId("desmon_diallo");
      public static readonly InteractableId Wesleyan = new InteractableId("wesleyan");
      public static readonly InteractableId Jebediah = new InteractableId("jebediah");
    }

    public static class EnemyKeys {
      public const string Dbt = "dbt";
      public const string Ebony = "ebony";
      public const string MineDemon = "mine_demon";
      public const string Desmon = "desmon_diallo";
      public const string CaveMonster = "ember_cave_monster";
      public const string JebediahSpar = "jebediah_spar";
      public const string Orc = "raid_orc";
      public const string RaidElite = "raid_elite";
      public const string RaidMiniBoss = "PLACEHOLDER_raid_miniboss";
      public const string RaidBoss = "PLACEHOLDER_raid_boss";
    }

    /// <summary>Full moon rules for the Penelope escort. Data only: the spawner has to read these.</summary>
    public static class FullMoon {
      public const float AttackMultiplier = 3f;
      public const float HealthMultiplier = 0.67f;
      public const float SpawnMultiplier = 2f;
    }

    /// <summary>StoryEvents Type values; the Key says which one. Scene adapters or dialogue raise them.</summary>
    public static class Events {
      public const string Puzzle = "Puzzle";
      public const string Minigame = "Minigame";
      public const string Story = "Story";
    }
  }
}
