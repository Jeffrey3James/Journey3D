namespace GameModel {
  /// <summary>
  /// Every handle the Winthorpe beat shares: the burning-town mission "Embers on the Road" (six fire puzzles) and the
  /// Winthorpe Valley mission (the mugging, the shelter, the confrontation, the new Burgomaster).
  /// Flags, quest step ids, items, scene things, enemy keys and story events.
  /// Reuses Jedburg (SkojoldborgModel.Who) and Bobbi (BouncingBobbiModel.Who) rather than declaring them again.
  /// Content files bring these names in with:  using static GameModel.WinthorpeModel;
  /// </summary>
  public static class WinthorpeModel {

    /// <summary>
    /// The evidence trail. All four are quest items that stack to one. Fenn drops the bag, Sylvester hands over the pages,
    /// Wren the decree, Marta the invoice; the player lays the three papers in front of Lucille.
    /// </summary>
    [InteractableIds]
    public static class Items {
      public static readonly Item sylvestersBag = new Item("sylvesters_bag", "Sylvester's Bag").As(ItemKind.Quest).Stacks(1);
      public static readonly Item treasuryPages = new Item("treasury_pages", "Treasury Ledger Pages").As(ItemKind.Quest).Stacks(1);
      public static readonly Item levyDecree = new Item("levy_decree", "Emergency Levy Decree").As(ItemKind.Quest).Stacks(1);
      public static readonly Item tonicInvoice = new Item("tonic_invoice", "Tonic Purchase Invoice").As(ItemKind.Quest).Stacks(1);
    }

    public static class Flags {
      // Set by quest steps (the story outcomes later content branches on).
      public static readonly Flag WinthorpeBound = new Flag("winthorpe_bound");       // the player chose to go home with Bobbi
      public static readonly Flag LucilleBanished = new Flag("lucille_banished");
      public static readonly Flag GraceBurgomaster = new Flag("grace_burgomaster");

      // Set by the five shelter conversations the first time, so the papers are only handed over once.
      public static readonly Flag SylvesterHelped = new Flag("shelter_sylvester_helped");
      public static readonly Flag MartaHelped = new Flag("shelter_marta_helped");
      public static readonly Flag TobiasHelped = new Flag("shelter_tobias_helped");
      public static readonly Flag WrenHelped = new Flag("shelter_wren_helped");
      public static readonly Flag GraceHelped = new Flag("shelter_grace_helped");

      // Bobbi's "tell me everything" conversation: one flag per topic the player has covered.
      public static readonly Flag ExplainedShelter = new Flag("explained_shelter");
      public static readonly Flag ExplainedWatch = new Flag("explained_watch");
      public static readonly Flag ExplainedAlchemists = new Flag("explained_alchemists");
      public static readonly Flag ExplainedElection = new Flag("explained_election");

      // The confrontation: one flag per paper already laid in front of Lucille.
      public static readonly Flag PresentedPages = new Flag("presented_pages");
      public static readonly Flag PresentedDecree = new Flag("presented_decree");
      public static readonly Flag PresentedInvoice = new Flag("presented_invoice");
    }

    public static class Steps {
      /// <summary>Both missions together (WinthorpeQuest.Campaign()). Attach it under your chapter group.</summary>
      public static readonly QuestId Campaign = new QuestId("winthorpe_campaign");

      // ---------------------------------------------------------------- Mission 1: Embers on the Road
      public static readonly QuestId EmbersOnTheRoad = new QuestId("embers_on_the_road");
      public static readonly QuestId FollowSmoke = new QuestId("embers_follow_smoke");
      public static readonly QuestId FightFire = new QuestId("embers_fight_fire");

      public static readonly QuestId SavePeople = new QuestId("embers_save_people");
      public static readonly QuestId SaveTenement = new QuestId("embers_save_tenement");
      public static readonly QuestId SaveAlmshouse = new QuestId("embers_save_almshouse");

      public static readonly QuestId SaveAnimals = new QuestId("embers_save_animals");
      public static readonly QuestId SaveStable = new QuestId("embers_save_stable");
      public static readonly QuestId SaveFlock = new QuestId("embers_save_flock");

      public static readonly QuestId SaveProperty = new QuestId("embers_save_property");
      public static readonly QuestId SaveGranary = new QuestId("embers_save_granary");
      public static readonly QuestId SaveMill = new QuestId("embers_save_mill");

      public static readonly QuestId TownThanks = new QuestId("embers_town_thanks");
      public static readonly QuestId BobbiOpensUp = new QuestId("embers_bobbi_opens_up");
      public static readonly QuestId LeaveOffer = new QuestId("embers_leave_offer");

      // ---------------------------------------------------------------- Mission 2: Winthorpe Valley
      public static readonly QuestId WinthorpeValley = new QuestId("winthorpe_valley");
      public static readonly QuestId TravelToWinthorpe = new QuestId("wv_travel");

      // Part 1.1: look around, see the old man mugged, chase the thief, get the bag back
      public static readonly QuestId Part11 = new QuestId("wv_1_1_look_around");
      public static readonly QuestId NoticeTown = new QuestId("wv_notice_town");
      public static readonly QuestId NoticeMarket = new QuestId("wv_notice_market");
      public static readonly QuestId NoticeSchool = new QuestId("wv_notice_school");
      public static readonly QuestId NoticeWatchPost = new QuestId("wv_notice_watch_post");
      public static readonly QuestId CatchThief = new QuestId("wv_catch_thief");
      public static readonly QuestId RecoverBag = new QuestId("wv_recover_bag");

      // Part 1.2: nobody to give it to; a neighbor points at the shelter
      public static readonly QuestId Part12 = new QuestId("wv_1_2_return_bag");
      public static readonly QuestId AskNeighbor = new QuestId("wv_ask_neighbor");

      // Part 1.3: the shelter, five people, one picture of Lucille
      public static readonly QuestId Part13 = new QuestId("wv_1_3_shelter");
      public static readonly QuestId ReachShelter = new QuestId("wv_reach_shelter");
      public static readonly QuestId ShelterStories = new QuestId("wv_shelter_stories");
      public static readonly QuestId TalkSylvester = new QuestId("wv_talk_sylvester");
      public static readonly QuestId TalkMarta = new QuestId("wv_talk_marta");
      public static readonly QuestId TalkTobias = new QuestId("wv_talk_tobias");
      public static readonly QuestId TalkWren = new QuestId("wv_talk_wren");
      public static readonly QuestId TalkGrace = new QuestId("wv_talk_grace");

      // Part 2.1: Bobbi, then up the hill to Lucille
      public static readonly QuestId Part21 = new QuestId("wv_2_1_confront");
      public static readonly QuestId MeetBobbi = new QuestId("wv_meet_bobbi");
      public static readonly QuestId ReachQuarters = new QuestId("wv_reach_quarters");
      public static readonly QuestId ConfrontLucille = new QuestId("wv_confront_lucille");

      // Part 2.2: the banishment and the new Burgomaster
      public static readonly QuestId Part22 = new QuestId("wv_2_2_new_burgomaster");
      public static readonly QuestId BanishLucille = new QuestId("wv_banish_lucille");
      public static readonly QuestId ProclaimGrace = new QuestId("wv_proclaim_grace");
    }

    /// <summary>Everyone the content talks about. The Inspector's id on the NPC must match. Jedburg and Bobbi are declared elsewhere.</summary>
    [InteractableIds]
    public static class Who {
      // The burning town
      public static readonly InteractableId Garrick = new InteractableId("garrick");   // the town's reeve
      public static readonly InteractableId Dilys = new InteractableId("dilys");       // the tenement
      public static readonly InteractableId Anselm = new InteractableId("anselm");     // the almshouse
      public static readonly InteractableId Hollis = new InteractableId("hollis");     // the stable
      public static readonly InteractableId Perrin = new InteractableId("perrin");     // the flock
      public static readonly InteractableId Tamsin = new InteractableId("tamsin");     // the granary
      public static readonly InteractableId Maud = new InteractableId("maud");         // the mill

      // Winthorpe Valley
      public static readonly InteractableId Fenn = new InteractableId("fenn");         // the thief
      public static readonly InteractableId Ines = new InteractableId("ines");         // Sylvester's old neighbor
      public static readonly InteractableId Sylvester = new InteractableId("sylvester");
      public static readonly InteractableId Marta = new InteractableId("marta");       // runs the shelter
      public static readonly InteractableId Tobias = new InteractableId("tobias");     // captain of the Watch
      public static readonly InteractableId Wren = new InteractableId("wren");         // an alchemist
      public static readonly InteractableId Grace = new InteractableId("grace");       // Superintendent of Education
      public static readonly InteractableId Lucille = new InteractableId("lucille");   // the Burgomaster
    }

    [InteractableIds]
    public static class Location {
      public static readonly InteractableId BurningTown = new InteractableId("burning_town");
      public static readonly InteractableId WinthorpeGate = new InteractableId("winthorpe_valley_gate");
      public static readonly InteractableId MarketRow = new InteractableId("winthorpe_market_row");
      public static readonly InteractableId Schoolhouse = new InteractableId("winthorpe_schoolhouse");
      public static readonly InteractableId WatchPost = new InteractableId("winthorpe_watch_post");
      public static readonly InteractableId Shelter = new InteractableId("winthorpe_shelter");
      public static readonly InteractableId BurgomasterQuarters = new InteractableId("winthorpe_quarters");
    }

    /// <summary>Must match the Quest Key on the enemy in the scene (case-sensitive).</summary>
    public static class EnemyKeys {
      public const string Thief = "winthorpe_thief";   // the chase ends when he is caught (a takedown counts)
    }

    /// <summary>The Key of each Puzzle event. The puzzle's Unity adapter raises StoryEvents.Puzzle with the key when the puzzle is solved.</summary>
    public static class PuzzleKeys {
      public const string Tenement = "fire_tenement";
      public const string Almshouse = "fire_almshouse";
      public const string Stable = "fire_stable";
      public const string Flock = "fire_flock";
      public const string Firebreak = "fire_firebreak";
      public const string BucketLine = "fire_bucket_line";
    }

    public static class StoryEvents {
      public const string Puzzle = "Puzzle";      // Key = a PuzzleKeys value (same event the library and tower puzzles use)
      public const string Leave = "Leave";        // Key = winthorpe: Jedburg's offer was answered and the player is heading for Winthorpe Valley
      public const string Verdict = "Verdict";    // Key = lucille_banished | grace_proclaimed
      public const string LucilleBanished = "lucille_banished";
      public const string GraceProclaimed = "grace_proclaimed";
      public const string LeaveForWinthorpe = "winthorpe";
    }
  }
}
