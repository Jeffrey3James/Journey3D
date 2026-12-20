using System.Collections.Generic;
using System.Text;
using Conversations;
using GameModel;
using Quests;
using WSteps = GameModel.WinthorpeModel.Steps;
using WItems = GameModel.WinthorpeModel.Items;
using WFlags = GameModel.WinthorpeModel.Flags;
using WWho = GameModel.WinthorpeModel.Who;
using WPlace = GameModel.WinthorpeModel.Location;
using WEnemy = GameModel.WinthorpeModel.EnemyKeys;
using WPuzzle = GameModel.WinthorpeModel.PuzzleKeys;
using WEvents = GameModel.WinthorpeModel.StoryEvents;

namespace GameCore
{
  /// <summary>
  /// Plays the whole Winthorpe beat through the real engine, the way the scene would: raises the events the scene raises,
  /// ticks so the interruptions start, and clicks through every conversation (always the first visible option).
  /// No test framework needed: call WinthorpeSelfTest.Run() (menu: Tools > Game Engine > Run Winthorpe self-test)
  /// and read the report. It ends with "ALL PASSED" when everything held.
  /// </summary>
  public static class WinthorpeSelfTest {
    /*
    static int failures;
    static StringBuilder log;
    static readonly List<string> played = new List<string>();

    static void Check(bool ok, string what)
    {
      if (!ok) failures++;
      log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
    }

    public static string Run()
    {
      failures = 0;
      log = new StringBuilder();

      TreeAndContentAreSound();
      FullPlaythrough();
      ConfrontationWithMissingPaper();

      log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
      return log.ToString();
    }

    // ------------------------------------------------------------------ helpers

    static GameEngine NewEngine()
    {
      var e = new GameEngine(WinthorpeQuest.Campaign());
      WinthorpeContent.AddContent(e);
      played.Clear();
      e.Conversation.Started += def => played.Add(def.Id.Value);
      return e;
    }

    /// <summary>Clicks through the conversation on screen: first visible option, or Advance. Gives up after 400 clicks.</summary>
    static void Finish(GameEngine e)
    {
      int guard = 0;
      while (e.Conversation.Active && guard++ < 400)
      {
        if (e.Conversation.VisibleChoices.Count > 0) e.Conversation.Choose(0);
        else e.Conversation.Advance();
      }
      Check(guard < 400, "a conversation always finishes (no endless loop)");
    }

    /// <summary>Lets queued interruptions start and plays each one out.</summary>
    static void Drain(GameEngine e)
    {
      for (int i = 0; i < 12; i++)
      {
        e.Tick(0.016f, 0f, 0f);
        Finish(e);
      }
    }

    static void Talk(GameEngine e, ConversationId id)
    {
      Check(e.StartConversation(id), "'" + id + "' starts");
      Finish(e);
      Drain(e);
    }

    static bool Done(GameEngine e, QuestId id) { var n = e.Quests.Get(id); return n != null && n.State == NodeState.Completed; }
    static bool Active(GameEngine e, QuestId id) { var n = e.Quests.Get(id); return n != null && n.State == NodeState.Active; }

    static void Reach(GameEngine e, InteractableId place) { e.RaiseQuestEvent(ConditionTypes.Reach, place.Value); Drain(e); }

    // ------------------------------------------------------------------ tests

    static void TreeAndContentAreSound()
    {
      log.AppendLine("quest tree and content");
      bool valid = true;
      try { WinthorpeQuest.Campaign().Validate(); } catch (System.ArgumentException ex) { valid = false; log.AppendLine("    " + ex.Message); }
      Check(valid, "the quest tree has no duplicate or malformed step ids");

      var e = NewEngine();
      var problems = ContentValidator.Validate(e);
      for (int i = 0; i < problems.Count; i++) log.AppendLine("    " + problems[i]);
      Check(problems.Count == 0, "ContentValidator finds nothing wrong (every step, conversation and speaker the content names exists)");

      int convoCount = 0;
      foreach (var kv in e.ConversationLibrary) convoCount++;
      Check(convoCount == 30, "all 30 conversations are registered (found " + convoCount + ")");
    }

    static void FullPlaythrough()
    {
      log.AppendLine("full playthrough");
      var e = NewEngine();
      var C = WinthorpeConversations.Convos;

      // ---- Embers on the Road ----
      Drain(e);
      Check(Active(e, WSteps.FollowSmoke), "the mission opens on 'Follow the Smoke'");
      Reach(e, WPlace.BurningTown);
      Check(played.Contains(C.GarrickIntro.Value), "Garrick's intro plays when the fire fight starts");

      var keys = new[] { WPuzzle.Tenement, WPuzzle.Almshouse, WPuzzle.Stable, WPuzzle.Flock, WPuzzle.Firebreak, WPuzzle.BucketLine };
      for (int i = 0; i < keys.Length; i++)
      {
        e.RaiseQuestEvent(WEvents.Puzzle, keys[i]);
        Check(i < 5 ? !Done(e, WSteps.FightFire) : Done(e, WSteps.FightFire), "puzzle " + (i + 1) + " of 6 (" + keys[i] + ")" + (i < 5 ? ": the fire is not out yet" : ": the fire is out"));
      }
      Check(Done(e, WSteps.SavePeople) && Done(e, WSteps.SaveAnimals) && Done(e, WSteps.SaveProperty), "people, animals and property groups each complete");

      // Before the fire is out an NPC pleads; after it, thanks.
      Talk(e, C.Garrick);
      Check(Done(e, WSteps.TownThanks), "talking to Garrick after the fire completes his step");

      Talk(e, C.BobbiNotHome);
      Check(Done(e, WSteps.BobbiOpensUp), "Bobbi's 'haven't been home' talk completes");
      Check(played.Contains(C.JedburgLeaveOffer.Value), "Jedburg's offer plays right after");
      Check(Done(e, WSteps.LeaveOffer) && e.Facts.HasFlag(WFlags.WinthorpeBound), "the offer completes and sets winthorpe_bound");
      Check(Done(e, WSteps.EmbersOnTheRoad), "Embers on the Road is complete");

      // ---- Winthorpe Valley: travel and part 1.1 ----
      Check(played.Contains(C.WinthorpeLore.Value), "Bobbi's lore plays on the road");
      Reach(e, WPlace.WinthorpeGate);
      Check(played.Contains(C.BobbiArrives.Value), "Bobbi's arrival talk plays at the gate");

      Reach(e, WPlace.MarketRow);
      Reach(e, WPlace.Schoolhouse);
      Check(!played.Contains(C.Mugging.Value), "no mugging before all three places have been seen");
      Reach(e, WPlace.WatchPost);
      Check(played.Contains(C.NoticeMarket.Value) && played.Contains(C.NoticeSchool.Value) && played.Contains(C.NoticeWatchPost.Value), "each place has its notice");
      Check(played.Contains(C.Mugging.Value) && Active(e, WSteps.CatchThief), "the third place sets off the mugging and the chase");

      e.RaiseQuestEvent(ConditionTypes.Defeat, WEnemy.Thief);
      Drain(e);
      Check(played.Contains(C.ThiefCaught.Value), "catching the thief plays Fenn's talk");
      Check(e.Facts.Count(WItems.sylvestersBag) == 1 && Done(e, WSteps.RecoverBag), "Fenn hands over the bag, which completes 'Recover the Bag'");
      Check(Done(e, WSteps.Part11), "part 1.1 is complete");

      // ---- parts 1.2 and 1.3 ----
      Talk(e, C.Ines);
      Check(Done(e, WSteps.AskNeighbor) && Done(e, WSteps.Part12), "Ines points to the shelter (part 1.2)");
      Reach(e, WPlace.Shelter);
      Check(played.Contains(C.ShelterArrival.Value), "the shelter has its arrival notice");

      Talk(e, C.Sylvester);
      Check(e.Facts.Count(WItems.sylvestersBag) == 0 && e.Facts.Count(WItems.treasuryPages) == 1, "Sylvester takes his bag and hands over the treasury pages");
      Talk(e, C.Marta);
      Check(e.Facts.Count(WItems.tonicInvoice) == 1, "Marta hands over the tonic invoice");
      Check(!Done(e, WSteps.ShelterStories), "three of five is not enough");
      Talk(e, C.Tobias);
      Talk(e, C.Wren);
      Check(e.Facts.Count(WItems.levyDecree) == 1, "Wren hands over the levy decree");
      Talk(e, C.Grace);
      Check(Done(e, WSteps.ShelterStories) && Done(e, WSteps.Part13), "all five told: part 1.3 is complete");

      // Visiting again must not hand out a second copy.
      Talk(e, C.Marta);
      Check(e.Facts.Count(WItems.tonicInvoice) == 1, "a second visit hands over nothing more");

      // ---- part 2.1 ----
      Talk(e, C.BobbiSquare);
      Check(e.Facts.HasFlag(WFlags.ExplainedShelter) && e.Facts.HasFlag(WFlags.ExplainedWatch)
        && e.Facts.HasFlag(WFlags.ExplainedAlchemists) && e.Facts.HasFlag(WFlags.ExplainedElection), "Bobbi's four topics are all covered");
      Check(Done(e, WSteps.MeetBobbi), "'Meet Bobbi' completes once she is ready to go up the hill");

      Reach(e, WPlace.BurgomasterQuarters);
      Check(played.Contains(C.QuartersArrival.Value), "the quarters have their arrival notice");

      Talk(e, C.Lucille);
      Check(e.Facts.HasFlag(WFlags.PresentedPages) && e.Facts.HasFlag(WFlags.PresentedDecree) && e.Facts.HasFlag(WFlags.PresentedInvoice), "all three papers were put in front of Lucille");
      Check(Done(e, WSteps.ConfrontLucille) && Done(e, WSteps.Part21), "part 2.1 is complete");

      // ---- part 2.2 ----
      Check(played.Contains(C.BanishLucille.Value), "the banishment plays after the confrontation");
      Check(Done(e, WSteps.BanishLucille) && e.Facts.HasFlag(WFlags.LucilleBanished), "Lucille is banished (flag set)");
      Check(played.Contains(C.GraceProclaimed.Value), "the Valley proclaims Grace");
      Check(Done(e, WSteps.ProclaimGrace) && e.Facts.HasFlag(WFlags.GraceBurgomaster), "Grace is Burgomaster (flag set)");
      Check(e.Facts.Count(WItems.treasuryPages) == 0 && e.Facts.Count(WItems.levyDecree) == 0 && e.Facts.Count(WItems.tonicInvoice) == 0, "the evidence is handed to Grace, so the bag is clean");
      Check(Done(e, WSteps.Part22) && Done(e, WSteps.WinthorpeValley) && Done(e, WSteps.Campaign), "Winthorpe Valley and the whole beat are complete");
    }

    /// <summary>The player can't get stuck in front of Lucille even if a paper was somehow lost.</summary>
    static void ConfrontationWithMissingPaper()
    {
      log.AppendLine("confrontation with a missing paper");
      var e = NewEngine();
      e.Facts.Give(WItems.treasuryPages);   // only one of the three papers
      Check(e.StartConversation(WinthorpeConversations.Convos.Lucille), "Lucille's conversation starts");
      Finish(e);
      Check(!e.Conversation.Active, "it still reaches the end, skipping the papers the player doesn't hold");
      Check(e.Facts.HasFlag(WFlags.PresentedPages) && !e.Facts.HasFlag(WFlags.PresentedDecree), "only the paper that was held was shown");
    }*/
  }
  }
