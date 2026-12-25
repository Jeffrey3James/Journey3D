using System.Collections.Generic;
using System.Text;
using GameModel;
using Quests;

namespace GameCore {
  /// <summary>Plays the whole campaign by raising the events a scene would. Ends "ALL PASSED".</summary>
  public static class MainStorySelfTest {
    public static string Run () {
      var log = new StringBuilder(); int failures = 0;

      for (int choice = 0; choice < 2; choice++) {
        var def = JourneyToTheEndQuest.JourneyToTheCapital();
        var e = new GameEngine(def);
        JourneyToTheEnd.AddContent(e);
        var problems = ContentValidator.Validate(e);
        e.StartGame();
        var leaves = new List<QuestNodeDef>(); Collect(def, leaves);

        int round = 0;
        for (; round < 2000 && !Done(e, "main_story"); round++) {
          e.Tick(0.016f, 0f, 0f);
          var c = e.Conversation;
          if (c.Active) {
            if (c.VisibleChoices.Count > 0) c.Choose(c.VisibleChoices.Count > 1 ? choice : 0);
            else c.Advance();
            continue;
          }
          var step = leaves.Find(l => e.Quests.Get(l.Id).State == NodeState.Active);
          if (step == null) continue;
          e.RaiseQuestEvent(step.Condition.Type, step.Condition.Key);
        }

        bool ok = problems.Count == 0 && Done(e, "main_story");
        if (!ok) failures++;
        log.AppendLine((ok ? "  ok   " : "  FAIL ") + "whole campaign, choice " + choice);
        foreach (var p in problems) log.AppendLine("       " + p);
        if (!ok) foreach (var l in leaves) if (e.Quests.Get(l.Id).State == NodeState.Active) log.AppendLine("       stuck on " + l.Id);
      }
      log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
      return log.ToString();
    }

    static bool Done (GameEngine e, string id) { return e.Quests.Get(id).State == NodeState.Completed; }

    static void Collect (QuestNodeDef node, List<QuestNodeDef> into) {
      if (node.Children.Count == 0) into.Add(node);
      foreach (var child in node.Children) Collect(child, into);
    }
  }
}
