using System.Collections.Generic;

namespace Quests {
  /// <summary>
  /// Which quest the player is following. Null id = the main quest. Side quests are those added with AddSideQuest,
  /// plus any group marked .With("side", "1") inside the main tree.
  /// </summary>
  public sealed class QuestTracking {
    public const string SideKey = "side";
    readonly QuestManager quests;
    public string SideId;

    public QuestTracking (QuestManager quests) { this.quests = quests; }

    /// <summary>The side quest this step belongs to, or null for a main quest step.</summary>
    public QuestNode SideOf (QuestNode n) {
      var top = n;
      for (var p = n; p != null; p = p.Parent) {
        if (p.Def.Meta.ContainsKey(SideKey)) return p;
        top = p;
      }
      return top != quests.Root ? top : null;
    }

    /// <summary>Side quests with something to do right now.</summary>
    public List<QuestNode> ActiveSideQuests () {
      var list = new List<QuestNode>();
      foreach (var leaf in quests.ActiveLeaves()) {
        var side = SideOf(leaf);
        if (side != null && !list.Contains(side)) list.Add(side);
      }
      return list;
    }

    /// <summary>The tracked side quest, or null when the main quest is being followed (or the side quest is over).</summary>
    public QuestNode Tracked () {
      if (SideId == null) return null;
      foreach (var side in ActiveSideQuests())
        if (side.Id == SideId) return side;
      return null;
    }

    /// <summary>Active steps of the tracked quest. These are the only ones that get map markers.</summary>
    public List<QuestNode> TrackedLeaves () {
      var tracked = Tracked();
      var list = quests.ActiveLeaves().FindAll(n => SideOf(n) == tracked);
      return list.Count > 0 ? list : quests.ActiveLeaves();     // nothing left on the main quest: show what there is
    }

    /// <summary>Main, then each active side quest, then back to main.</summary>
    public void Next () {
      var sides = ActiveSideQuests();
      int i = sides.IndexOf(Tracked()) + 1;
      SideId = i < sides.Count ? sides[i].Id : null;
    }
  }
}
