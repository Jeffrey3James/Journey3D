using System.Collections.Generic;
using System.Text;
using Conversations;
using GameModel;
using Quests;
using Ids = Conversations.LaterStoryConversations.Convos;

namespace GameCore {
  /// <summary>Plays each new quest through the real engine by raising the events a scene would. Ends "ALL PASSED".</summary>
  public static class LaterStorySelfTest {
    static StringBuilder log;
    static int failures;

    public static string Run () {
      log = new StringBuilder(); failures = 0;
      var talks = new[] { Ids.Ferry, Ids.DockReturn };
      for (int choice = 0; choice < 3; choice++)
        Play("Thief in the Night + Late Night, DBT choice " + choice, LaterStoryQuest.Campaign, choice, talks,
          choice == 0 ? LaterStoryModel.Flags.BribedDbt : choice == 1 ? LaterStoryModel.Flags.BarteredDbt : null);
      Play("Sinessa's Session", LaterStoryQuest.SinessasSession, 0, new[] { Ids.Sinessa });
      for (int choice = 0; choice < 2; choice++)
        Play("Penelope Cure, choice " + choice, LaterStoryQuest.PenelopeCure, choice, new[] { Ids.BanyorpAsks, Ids.Wesleyan, Ids.Diagnosis },
          choice == 0 ? LaterStoryModel.Flags.HelpedBanyorp : LaterStoryModel.Flags.BanyorpJoined);
      Play("Christian's Raid", LaterStoryQuest.ChristianRaid, 0, new ConversationId[0]);
      log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
      return log.ToString();
    }

    /// <summary>
    /// Repeatedly satisfies whatever step is Active until the quest completes. Walk-up talks are started
    /// in the order given, each when a Talk step (or, for the diagnosis, the choice) is waiting.
    /// </summary>
    static void Play (string name, System.Func<QuestNodeDef> quest, int choice, ConversationId[] walkUps, Flag expected = null) {
      var def = quest();
      var e = new GameEngine(def);
      LaterStoryContent.AddContent(e);
      MainStoryContent.AddContent(e);
      var problems = ContentValidator.Validate(e);
      e.StartGame();
      var queue = new Queue<ConversationId>(walkUps);
      var leaves = new List<QuestNodeDef>();
      Collect(def, leaves);

      for (int round = 0; round < 300 && !Done(e, def.Id); round++) {
        e.Tick(0.016f, 0f, 0f);
        if (e.Conversation.Active) {
          var c = e.Conversation;
          if (c.VisibleChoices.Count > 0) c.Choose(System.Math.Min(choice, c.VisibleChoices.Count - 1));
          else c.Advance();
          continue;
        }
        var step = leaves.Find(l => e.Quests.Get(l.Id).State == NodeState.Active);
        if (step == null) continue;
        var w = step.Condition;
        bool walkUp = w.Type == ConditionTypes.Talk || step.Id == "pc_choice";
        if (walkUp && queue.Count > 0 && step.Id != "ln_get_up") e.StartConversation(queue.Dequeue());
        else if (w.Type != ConditionTypes.Talk) e.RaiseQuestEvent(w.Type, w.Key);
      }

      bool ok = problems.Count == 0 && Done(e, def.Id) && queue.Count == 0 && (expected == null || e.Facts.HasFlag(expected));
      if (!ok) failures++;
      log.AppendLine((ok ? "  ok   " : "  FAIL ") + name);
      foreach (var p in problems) log.AppendLine("       " + p);
      if (!ok) foreach (var l in leaves) if (e.Quests.Get(l.Id).State == NodeState.Active) log.AppendLine("       stuck on " + l.Id);
    }

    static bool Done (GameEngine e, string id) { return e.Quests.Get(id).State == NodeState.Completed; }

    static void Collect (QuestNodeDef node, List<QuestNodeDef> into) {
      if (node.Children.Count == 0) into.Add(node);
      foreach (var child in node.Children) Collect(child, into);
    }
  }
}
