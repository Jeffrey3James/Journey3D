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
    // Mission 1: Embers on the Road. Bobbi spots smoke on the way out of Hrafsnby, six puzzles, Jedburg's offer.
    // =====================================================================================================

    public static QuestNodeDef EmbersOnTheRoad () {
      return Q.Group(Steps.EmbersOnTheRoad, "Embers on the Road").Sequential()
        .Describe("A town on the road is burning. Bobbi has seen the smoke, and there is no walking past it.")
        .Add(
          Q.Reach(Steps.FollowSmoke, "Follow the Smoke", Location.BurningTown.Value),

          // The six puzzles, any order: two for the people, two for the animals, two for the property.
          Q.Group(Steps.FightFire, "Fight the Fire").Parallel().Add(
            Q.Group(Steps.SavePeople, "Save the People").Parallel().Add(
              FirePuzzle(Steps.SaveTenement, "Clear the Tenement", PuzzleKeys.Tenement),
              FirePuzzle(Steps.SaveAlmshouse, "Empty the Almshouse", PuzzleKeys.Almshouse)),
            Q.Group(Steps.SaveAnimals, "Save the Animals").Parallel().Add(
              FirePuzzle(Steps.SaveStable, "Free the Horses", PuzzleKeys.Stable),
              FirePuzzle(Steps.SaveFlock, "Herd the Flock", PuzzleKeys.Flock)),
            Q.Group(Steps.SaveProperty, "Save the Property").Parallel().Add(
              FirePuzzle(Steps.SaveGranary, "Cut a Firebreak", PuzzleKeys.Firebreak),
              FirePuzzle(Steps.SaveMill, "Run the Bucket Line", PuzzleKeys.BucketLine))),

          Q.Talk(Steps.TownThanks, "Talk to Garrick", Who.Garrick),
          Q.Talk(Steps.BobbiOpensUp, "Talk to Bobbi", BouncingBobbiModel.Who.Bobbi),

          // Jedburg's offer (an interruption when the Bobbi talk ends). Every answer ends up here.
          Q.Leaf(Steps.LeaveOffer, "Decide Where to Go", StoryEvents.Leave, StoryEvents.LeaveForWinthorpe)
            .Sets(Flags.WinthorpeBound));
    }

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
        Q.Talk(Steps.ConfrontLucille, "Confront Lucille", Who.Lucille));
    }

    /// <summary>Part 2.2: both steps are story events raised by conversations (the banishment, then the crowd choosing Grace).</summary>
    static QuestNodeDef ANewBurgomaster () {
      return Q.Group(Steps.Part22, "A New Burgomaster").Sequential().Add(
        Q.Leaf(Steps.BanishLucille, "Banish Lucille", StoryEvents.Verdict, StoryEvents.LucilleBanished)
          .Sets(Flags.LucilleBanished),
        Q.Leaf(Steps.ProclaimGrace, "Proclaim Grace Burgomaster", StoryEvents.Verdict, StoryEvents.GraceProclaimed)
          .Sets(Flags.GraceBurgomaster));
    }
  }
}
