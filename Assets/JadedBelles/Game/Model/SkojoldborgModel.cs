namespace GameModel {
  /// <summary>
  /// Every handle the Skojoldborg campaign shares (missions "Regain Skojoldborg Reach" and "Reign of Glory"):
  /// flags, quest step ids, scene things, enemy keys, cutscene ids and story events.
  /// Content files bring these names in with:  using static GameModel.SkojoldborgModel;
  /// Items marked PLACEHOLDER below are counts or ids still to be decided by design.
  /// </summary>
  public static class SkojoldborgModel {

    [InteractableIds]
    public static class Items {
      public static readonly Item libraryKey = new Item("library_key", "Library Key").As(ItemKind.Quest).Stacks(1);
      public static readonly Item gateMechanism = new Item("gate_mechanism", "Gate Mechanism").As(ItemKind.Quest).Stacks(1);
    }

    public static class Flags {
      public static readonly Flag ThornyellDefeated = new Flag("thornyell_defeated");
      public static readonly Flag SkojoldborgReclaimed = new Flag("skojoldborg_reclaimed");
      public static readonly Flag AbrahamPastStarted = new Flag("abraham_past_started");   // PLACEHOLDER side quest
      public static readonly Flag StormfangStarted = new Flag("stormfang_started");
      public static readonly Flag GateMechanismStolen = new Flag("gate_mechanism_stolen");
    }

    public static class Steps {
      // Mission: Regain Skojoldborg Reach
      public static readonly QuestId RegainReach = new QuestId("regain_skojoldborg_reach");
      public static readonly QuestId Part11 = new QuestId("reach_1_1_library_and_atrium");
      public static readonly QuestId LibraryPuzzles = new QuestId("reach_library_puzzles");
      public static readonly QuestId ClearAtrium = new QuestId("reach_clear_atrium");
      public static readonly QuestId Part12 = new QuestId("reach_1_2_thornyell");
      public static readonly QuestId DefeatThornyell = new QuestId("reach_defeat_thornyell");
      public static readonly QuestId TalkChristianTowers = new QuestId("reach_talk_christian_towers");
      public static readonly QuestId Part13 = new QuestId("reach_1_3_towers");
      public static readonly QuestId Part14 = new QuestId("reach_1_4_mary");
      public static readonly QuestId DefeatMary = new QuestId("reach_defeat_mary");

      // The four towers: each is a group of (puzzle in, elites, puzzle out), declared once here.
      public static readonly QuestId[] TowerGroup = MakeTower("tower_{0}");
      public static readonly QuestId[] TowerPuzzleIn = MakeTower("tower_{0}_puzzle_in");
      public static readonly QuestId[] TowerElites = MakeTower("tower_{0}_elites");
      public static readonly QuestId[] TowerPuzzleOut = MakeTower("tower_{0}_puzzle_out");

      static QuestId[] MakeTower(string pattern) {
        var ids = new QuestId[4];
        for (int i = 0; i < ids.Length; i++) ids[i] = new QuestId(string.Format(pattern, i + 1));
        return ids;
      }

      // Mission: Reign of Glory
      public static readonly QuestId ReignOfGlory = new QuestId("reign_of_glory");
      public static readonly QuestId FeastWalk = new QuestId("glory_feast_walk");
      public static readonly QuestId ReadLetter = new QuestId("glory_read_letter");
      public static readonly QuestId Stormfang = new QuestId("glory_stormfang");
      public static readonly QuestId EnterStormfang = new QuestId("storm_enter_city");
      public static readonly QuestId Part11Storm = new QuestId("storm_1_1_sabotage");
      public static readonly QuestId BurnFoodBank = new QuestId("storm_burn_food_bank");
      public static readonly QuestId FeedHorses = new QuestId("storm_feed_horses");
      public static readonly QuestId Part12Storm = new QuestId("storm_1_2_armory");
      public static readonly QuestId ReachArmory = new QuestId("storm_reach_armory");
      public static readonly QuestId CaptureArmory = new QuestId("storm_capture_armory");
      public static readonly QuestId LockpickManifest = new QuestId("storm_lockpick_manifest");
      public static readonly QuestId Part13Storm = new QuestId("storm_1_3_munitions");
      public static readonly QuestId DestroyMunitions = new QuestId("storm_destroy_munitions");
      public static readonly QuestId Part14Storm = new QuestId("storm_1_4_gate");
      public static readonly QuestId LocateMechanism = new QuestId("storm_locate_mechanism");
      public static readonly QuestId StealMechanism = new QuestId("storm_steal_mechanism");
      public static readonly QuestId DefeatAnsly = new QuestId("storm_defeat_ansly");
      public static readonly QuestId GateOpens = new QuestId("storm_gate_opens");

      // Side quest: PLACEHOLDER
      public static readonly QuestId AbrahamsPast = new QuestId("PLACEHOLDER_abrahams_past");
      public static readonly QuestId TalkSinessa = new QuestId("PLACEHOLDER_talk_sinessa");
    }

    [InteractableIds]
    public static class Who {
      public static readonly InteractableId Jedburg = new InteractableId("jedburg");
      public static readonly InteractableId Christian = new InteractableId("christian");
      public static readonly InteractableId Thornyell = new InteractableId("thornyell");
      public static readonly InteractableId Mary = new InteractableId("mary_the_fogger");
      public static readonly InteractableId Ansly = new InteractableId("antzy_ansly");
      public static readonly InteractableId Sinessa = new InteractableId("sinessa");
    }

    [InteractableIds]
    public static class Location {
      public static readonly InteractableId StormfangCity = new InteractableId("stormfang_city");
      public static readonly InteractableId Armory = new InteractableId("stormfang_armory");
      public static readonly InteractableId GateMechanismRoom = new InteractableId("stormfang_mechanism_room");
    }

    /// <summary>Must match the Quest Key on each enemy in the scene (case-sensitive).</summary>
    public static class EnemyKeys {
      public const string Thornyell = "thornyell";
      public const string Mary = "mary_the_fogger";
      public const string AntzyAnsly = "antzy_ansly";
      public const string AtriumGuard = "atrium_guard";
      public const string Cyprysis = "cyprysis";      // LT
      public const string Plavetus = "plavetus";      // SGT
      public const string Mes = "mes";                // SGT
      public const string ThornyellEmpowered = "thornyell_empowered";   // the Weather tower
      public const string ThornyellAlly = "thornyell_ally";             // returns in Mary's phase 2
      public const string MaryMinion = "mary_minion";
      public const string CloudMonster = "cloud_monster";
      public const string FogCube = "fog_cube";

      /// <summary>Quest event for one officer (or the empowered Thornyell) beaten at tower 0-3.</summary>
      public static string Squad (int tower) { return "tower_" + (tower + 1) + "_squad"; }
    }

    public static class CutsceneIds {
      public const string MaryEatsThornyell = "mary_eats_thornyell";   // Mary phase 3 (below 25%)
      public const string AnslyShedsPack = "ansly_sheds_pack";          // Ansly phase 3 (below 25%)
      public const string GateOpens = "stormfang_gate_opens";
    }

    /// <summary>Custom quest events raised by puzzles, minigames, conversations and Unity adapters.</summary>
    public static class StoryEvents {
      public const string Puzzle = "Puzzle";          // Key = puzzle id
      public const string Letter = "Letter";
      public const string LetterRead = "read";
      public const string Sabotage = "Sabotage";      // Key = food_bank | stable
      public const string Survive = "Survive";        // Key = armory (the capture minigame)
      public const string Munitions = "Munitions";    // Key = cache; raised once per destroyed cache
      public const string CacheDestroyed = "cache";
    }

    // PLACEHOLDER counts: design has not fixed these yet.
    public const int LibraryPuzzleCount = 3;
    public const int OfficersPerTower = 3;    // Cyprysis, Plavetus, Mes
    public const int MunitionsCacheCount = 8;   // the "8 locations"
  }
}
