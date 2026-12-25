using GameModel;
using static GameModel.WinthorpeModel;

namespace Quests {
  public static class WinthorpeQuest {

    /// <summary>
    /// The whole beat: the fire on the road, then Winthorpe Valley. It starts the moment the Bouncing Bobbi escape ends,
    /// so attach it right after BouncingBobbiQuest.Mission() under your chapter group.
    /// </summary>
    public static QuestNodeDef Campaign () {
      return Q.Group(Steps.Campaign, "Winthorpe Valley").Sequential().Add(
        EmbersOnTheRoad(),
        WinthorpeValleyMission());
    }

    // =====================================================================================================
    // Mission 1: A Town in Flames (tab 4). Rescue, investigation, Maddrick Manor, Valeria.
    // =====================================================================================================

    public static QuestNodeDef EmbersOnTheRoad () {
      return Q.Group(Steps.EmbersOnTheRoad, "A Town in Flames").Sequential()
        .Describe("A town is burning. Save who you can, then find out who did it.")
        .Add(
          Q.Reach(Steps.FollowSmoke, "Follow the Smoke", Location.BurningTown.Value),

          // Pump house before water lines, water lines before houses. The school door and stables run alongside.
          Q.Group(Steps.FightFire, "Fire Rescue").Sequential().Add(
            Q.Group(Id("tf_rescue"), "Save the Town").Parallel().Add(
              FirePuzzle(Steps.SchoolDoor, "Clear the School Door", PuzzleKeys.SchoolDoor),
              Q.Group(Id("tf_water"), "Get Water to the Houses").Sequential().Add(
                FirePuzzle(Steps.PumpHouse, "Restart the Pump House", PuzzleKeys.PumpHouse),
                Q.Leaf(Steps.WaterLines, "Repair the Water Lines", StoryEvents.Puzzle, PuzzleKeys.WaterLines, 3),
                Q.Group(Id("tf_houses"), "Four House Fires").Parallel().Add(
                  FirePuzzle(Steps.HouseSmoke, "The Smoke-Filled House", PuzzleKeys.HouseSmoke),
                  FirePuzzle(Steps.HouseFloor, "The Weak Floor", PuzzleKeys.HouseFloor),
                  FirePuzzle(Steps.HouseGrease, "The Grease Fire", PuzzleKeys.HouseGrease),
                  FirePuzzle(Steps.HouseGrandparent, "The Trapped Grandparent", PuzzleKeys.HouseGrandparent))),
              FirePuzzle(Steps.Stables, "Open the Stables", PuzzleKeys.Stables)),
            FirePuzzle(Steps.TownGates, "Raise the Town Gates", PuzzleKeys.TownGates)),

          // Part 2: the investigation
          Q.Talk(Steps.TownThanks, "Question the Survivors", Who.Garrick),
          Q.Group(Id("tf_investigate"), "The Investigation").Sequential().Add(
            Q.Group(Id("tf_burns"), "Compare Where It Started").Parallel().Add(
              Q.Reach(Id("tf_burn_1"), "Examine the Tannery", "burn_site_tannery"),
              Q.Reach(Id("tf_burn_2"), "Examine the Granary", "burn_site_granary"),
              Q.Reach(Id("tf_burn_3"), "Examine the Mill", "burn_site_mill")),
            Q.Defeat(Id("tf_sprites"), "Follow the Scorch Trail", "fire_sprite", 6),   // PLACEHOLDER count
            Q.Reach(Id("tf_manor"), "Reach Maddrick Manor", "maddrick_manor")),

          // Part 3: Maddrick Manor
          Q.Group(Id("tf_part3"), "Maddrick Manor").Sequential().Add(
            Q.Leaf(Id("tf_burning_rooms"), "Cross the Burning Rooms", StoryEvents.Puzzle, "manor_rooms"),
            Q.Reach(Id("tf_summoning"), "Find the Summoning Room", "maddrick_summoning_room"),
            Q.Defeat(Id("tf_valeria"), "Defeat Valeria, 2nd General", "valeria", 1)),

          Q.Talk(Steps.BobbiOpensUp, "Talk to Bobbi", BouncingBobbiModel.Who.Bobbi),

          // Jedburg's offer (an interruption when the Bobbi talk ends). Every answer ends up here.
          Q.Leaf(Steps.LeaveOffer, "Decide Where to Go", StoryEvents.Leave, StoryEvents.LeaveForWinthorpe)
            .Sets(Flags.WinthorpeBound));
    }

    static QuestId Id (string id) { return new QuestId(id); }

    /// <summary>Solved by the puzzle's Unity adapter, which raises Puzzle/&lt;key&gt; (see PuzzleKeys).</summary>
    static QuestNodeDef FirePuzzle (QuestId step, string title, string puzzleKey) {
      return Q.Leaf(step, title, StoryEvents.Puzzle, puzzleKey);
    }

    // =====================================================================================================
    // Mission 2: Winthorpe Valley. Discover what Burgomaster Lucille has done and overthrow her.
    // =====================================================================================================

    public static QuestNodeDef WinthorpeValleyMission () {
      return Q.Group(Steps.WinthorpeValley, "Winthorpe Valley").Sequential()
        .Describe("Bobbi's hometown is in trouble. Find out why, and who is to blame.")
        .Add(
          Q.Reach(Steps.TravelToWinthorpe, "Travel to Winthorpe Valley", Location.WinthorpeGate.Value),
          LookAround(),
          ReturnTheBag(),
          TheShelter(),
          ConfrontTheBurgomaster(),
          ANewBurgomaster());
    }

    /// <summary>Part 1.1: see the state of the town, watch an old man get mugged, chase the thief, recover the bag.</summary>
    static QuestNodeDef LookAround () {
      return Q.Group(Steps.Part11, "Look Around").Sequential().Add(
        // Seeing all three is what sets the mugging off (an interruption when the group completes).
        Q.Group(Steps.NoticeTown, "See How the Valley Is Doing").Parallel().Add(
          Q.Reach(Steps.NoticeMarket, "Walk Market Row", Location.MarketRow.Value),
          Q.Reach(Steps.NoticeSchool, "Visit the Schoolhouse", Location.Schoolhouse.Value),
          Q.Reach(Steps.NoticeWatchPost, "Check the Watch Post", Location.WatchPost.Value)),
        Q.Defeat(Steps.CatchThief, "Catch the Thief", EnemyKeys.Thief, 1),
        // The thief's conversation hands the bag over (Effect.Give), which raises the Collect event.
        Q.Collect(Steps.RecoverBag, "Recover the Bag", Items.sylvestersBag, 1));
    }

    /// <summary>Part 1.2: Sylvester is not at home. A neighbor points to the shelter.</summary>
    static QuestNodeDef ReturnTheBag () {
      return Q.Group(Steps.Part12, "Return the Bag").Sequential().Add(
        Q.Talk(Steps.AskNeighbor, "Ask Around for Sylvester", Who.Ines));
    }

    /// <summary>Part 1.3: five people in the shelter, any order, and one picture of Burgomaster Lucille.</summary>
    static QuestNodeDef TheShelter () {
      return Q.Group(Steps.Part13, "The Shelter").Sequential().Add(
        Q.Reach(Steps.ReachShelter, "Find the Shelter", Location.Shelter.Value),
        Q.Group(Steps.ShelterStories, "Talk to the Five").Parallel().Add(
          Q.Talk(Steps.TalkSylvester, "Return Sylvester's Bag", Who.Sylvester),
          Q.Talk(Steps.TalkMarta, "Talk to Marta", Who.Marta),
          Q.Talk(Steps.TalkTobias, "Talk to Tobias", Who.Tobias),
          Q.Talk(Steps.TalkWren, "Talk to Wren", Who.Wren),
          Q.Talk(Steps.TalkGrace, "Talk to Grace", Who.Grace)));
    }

    /// <summary>Part 2.1: tell Bobbi everything, go up the hill, and put the evidence in front of Lucille.</summary>
    static QuestNodeDef ConfrontTheBurgomaster () {
      return Q.Group(Steps.Part21, "Confront the Burgomaster").Sequential().Add(
        Q.Talk(Steps.MeetBobbi, "Meet Bobbi at the Fountain", BouncingBobbiModel.Who.Bobbi),
        Q.Reach(Steps.ReachQuarters, "Go to the Burgomaster's Quarters", Location.BurgomasterQuarters.Value),
        Q.Leaf(Id("hc_books"), "Find the Second Set of Books", StoryEvents.Puzzle, "lucille_second_books"),
        Q.Talk(Steps.ConfrontLucille, "Confront Lucille", Who.Lucille));
    }

    /// <summary>Part 2.2: both steps are story events raised by conversations (the banishment, then the crowd choosing Grace).</summary>
    static QuestNodeDef ANewBurgomaster () {
      return Q.Group(Steps.Part22, "A New Burgomaster").Sequential().Add(
        Q.Leaf(Id("hc_inventory"), "Contain the Unstable Inventory", StoryEvents.Puzzle, "lucille_inventory"),
        Q.Leaf(Steps.BanishLucille, "Banish Lucille", StoryEvents.Verdict, StoryEvents.LucilleBanished)
          .Sets(Flags.LucilleBanished),
        Q.Leaf(Steps.ProclaimGrace, "Proclaim Grace Burgomaster", StoryEvents.Verdict, StoryEvents.GraceProclaimed)
          .Sets(Flags.GraceBurgomaster));
    }
  }
}
