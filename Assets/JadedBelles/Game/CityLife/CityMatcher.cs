using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Conversations;
using GameModel;
using Quests;

namespace CityLife {
  public enum NeedKind { Entry, Place, Task, Pickup, Enemy, Talk }

  /// <summary>One thing the story needs this city to contain, read from a quest step.</summary>
  public sealed class Need {
    public NeedKind Kind;
    public string StepId, Title, EventType, Key;
    public int Count = 1;
    public override string ToString () { return Kind + " " + EventType + "/" + Key + (Count > 1 ? " x" + Count : "") + "  (" + Title + ")"; }
  }

  /// <summary>Everything the story says about one city.</summary>
  public sealed class CityPlan {
    public WorldSites.Site Site;
    public readonly List<string> Missions = new List<string>();
    public readonly List<string> MissionIds = new List<string>();
    public readonly List<Need> Needs = new List<Need>();
    /// <summary>Conversations that name the city, as "conversation id: line".</summary>
    public readonly List<string> Mentions = new List<string>();

    /// <summary>Story conversations that could not be built, so they were not searched.</summary>
    public readonly List<string> Broken = new List<string>();

    /// <summary>Quests that name the city but are not part of the live story yet.</summary>
    public readonly List<string> Unhooked = new List<string>();

    public string Report () {
      var sb = new StringBuilder(Site.Name + " (" + Site.Id + ") at map " + Site.X + "," + Site.Y + "\n");
      sb.Append("Story: " + (Missions.Count == 0 ? "no quest names this city" : string.Join(", ", Missions)) + "\n");
      foreach (var u in Unhooked) sb.Append("Written but not hooked into the game: " + u + "\n");
      foreach (var n in Needs) sb.Append("  " + n + "\n");
      foreach (var m in Mentions) sb.Append("Mentioned: " + m + "\n");
      foreach (var b in Broken) sb.Append("Could not read: " + b + "\n");
      return sb.ToString();
    }
  }

  /// <summary>Takes a city name (typos allowed) and finds what the story says about it.</summary>
  public static class CityMatcher {
    public static IEnumerable<WorldSites.Site> Cities { get { return WorldSites.All.Where(s => s.Kind == WorldSites.SiteKind.City); } }

    // Story steps staged somewhere other than the city their names suggest: step id -> city id.
    // The Skojoldborg Reach raid, from the secret passage through Mary, is fought in Hrafnsby village.
    static readonly Dictionary<string, string> StagedAt = new[] {
        "sk_hall", "sk_camp", "sk_plan",
        SkojoldborgModel.Steps.Part11.Value, SkojoldborgModel.Steps.Part12.Value,
        SkojoldborgModel.Steps.Part13.Value, SkojoldborgModel.Steps.Part14.Value,
      }.ToDictionary(id => id, id => BouncingBobbiModel.Location.HrafsnbyVillage.Value);

    static string Norm (string s) { return new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()); }

    /// <summary>The word that identifies a city in story text: "Winthorpe Valley" is "winthorpe".</summary>
    public static string Token (WorldSites.Site s) { return Norm(s.Name.Split(' ')[0]); }

    // Whole words only: "Ice" must not match "Officers", "notice" or "choice".
    static bool Names (string text, string token) {
      var words = new string((text ?? "").ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : ' ').ToArray());
      return words.Split(' ').Contains(token);
    }

    public static WorldSites.Site Resolve (string name) {
      string q = Norm(name);
      if (q.Length < 3) return null;
      WorldSites.Site best = null;
      int bestScore = 3;   // at most two letters wrong
      foreach (var s in Cities) {
        foreach (var candidate in new[] { Norm(s.Name), Norm(s.Id), Token(s) }) {
          int score = candidate == q ? 0 : candidate.StartsWith(q) ? 1 : Distance(q, candidate);
          if (score < bestScore) { bestScore = score; best = s; }
        }
      }
      return best;
    }

    static int Distance (string a, string b) {
      var d = new int[a.Length + 1, b.Length + 1];
      for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
      for (int j = 0; j <= b.Length; j++) d[0, j] = j;
      for (int i = 1; i <= a.Length; i++)
        for (int j = 1; j <= b.Length; j++)
          d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
      return d[a.Length, b.Length];
    }

    public static CityPlan Plan (string name, QuestNodeDef story) {
      var site = Resolve(name);
      if (site == null) throw new ArgumentException("No city like '" + name + "'. Cities: " + string.Join(", ", Cities.Select(c => c.Name)));
      var plan = new CityPlan { Site = site };
      Walk(story, plan, false);

      // Every city can be arrived at, whether or not a quest asks for it.
      if (!plan.Needs.Any(n => n.Kind == NeedKind.Entry))
        plan.Needs.Insert(0, new Need { Kind = NeedKind.Entry, EventType = ConditionTypes.Reach, Key = site.Id, Title = "Arrive at " + site.Name });

      if (plan.Missions.Count == 0) FindUnhooked(plan, story);
      FindMentions(plan);
      return plan;
    }

    // A node belongs to the city when its title or id names it, or when it is a Reach step for the city's marker.
    static void Walk (QuestNodeDef node, CityPlan plan, bool inside) {
      bool enters;
      if (StagedAt.TryGetValue(node.Id, out var stage)) {             // the table wins over names
        inside = false;
        enters = stage == plan.Site.Id;
      } else {
        var named = Cities.Where(c => Names(node.Title, Token(c)) || Names(node.Id, Token(c))).ToList();
        bool mine = named.Any(c => c.Id == plan.Site.Id);
        if (inside && named.Count > 0 && !mine) inside = false;        // a nested mission that belongs to another city
        enters = !inside && (mine || (node.Condition != null && node.Condition.Type == ConditionTypes.Reach && node.Condition.Key == plan.Site.Id));
      }
      if (enters) {
        inside = true;
        plan.Missions.Add(node.Title);
        plan.MissionIds.Add(node.Id);
      }
      if (inside && node.IsLeaf && node.Condition != null) AddNeed(node, plan);
      foreach (var child in node.Children) Walk(child, plan, inside);
    }

    static void AddNeed (QuestNodeDef node, CityPlan plan) {
      var c = node.Condition;
      if (c.Type == ConditionTypes.Cutscene) return;   // the engine plays these itself
      var kind = c.Type == ConditionTypes.Reach ? (c.Key == plan.Site.Id ? NeedKind.Entry : NeedKind.Place)
        : c.Type == ConditionTypes.Defeat ? NeedKind.Enemy
        : c.Type == ConditionTypes.Collect ? NeedKind.Pickup
        : c.Type == ConditionTypes.Talk ? NeedKind.Talk
        : NeedKind.Task;
      plan.Needs.Add(new Need { Kind = kind, StepId = node.Id, Title = node.Title, EventType = c.Type, Key = c.Key, Count = Math.Max(1, c.Count) });
    }

    // Quests that are written but not attached to the live story. Reported, not built: their steps could never go active.
    static void FindUnhooked (CityPlan plan, QuestNodeDef story) {
      var token = Token(plan.Site);
      foreach (var type in typeof(QuestNodeDef).Assembly.GetTypes())
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static)) {
          if (method.ReturnType != typeof(QuestNodeDef) || method.GetParameters().Length != 0) continue;
          QuestNodeDef def;
          try { def = (QuestNodeDef)method.Invoke(null, null); }
          catch (TargetInvocationException) { continue; }
          if (Names(def.Title, token) || Names(def.Id, token)) plan.Unhooked.Add(type.Name + "." + method.Name + " (" + def.Title + ")");
        }
    }

    static void FindMentions (CityPlan plan) {
      var token = Token(plan.Site);
      foreach (var type in typeof(ConversationDef).Assembly.GetTypes()) {
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static)) {
          if (method.ReturnType != typeof(ConversationDef) || method.GetParameters().Length != 0) continue;
          ConversationDef def;
          try { def = (ConversationDef)method.Invoke(null, null); }
          catch (TargetInvocationException ex) {   // a conversation that fails its own checks: report it, carry on
            plan.Broken.Add(type.Name + "." + method.Name + ": " + ex.InnerException.Message);
            continue;
          }
          var seen = new HashSet<ConversationNode>();
          var pending = new Stack<ConversationNode>();
          pending.Push(def.Start);
          while (pending.Count > 0) {
            var node = pending.Pop();
            if (node == null || !seen.Add(node)) continue;
            if (node is Branch b) { foreach (var k in b.Cases) pending.Push(k.Next); continue; }
            var line = (Line)node;
            if (Norm(line.Text).Contains(token)) plan.Mentions.Add(def.Id.Value + ": " + line.Speaker.Name + " \"" + line.Text + "\"");
            pending.Push(line.Next);
            foreach (var choice in line.Choices) pending.Push(choice.Next);
          }
        }
      }
    }
  }
}
