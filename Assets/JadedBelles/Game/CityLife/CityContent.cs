using System;
using System.Collections.Generic;
using System.Linq;
using Conversations;
using GameCore;
using GameModel;

namespace CityLife {
  /// <summary>Goods the side quests move around.</summary>
  [InteractableIds]
  public static class CityItems {
    public static readonly Item parcel = new Item("city_parcel", "Sealed Parcel").As(ItemKind.Quest).Stacks(5);
    public static readonly Item grain = new Item("city_grain", "Sack of Grain").As(ItemKind.Quest).Stacks(20);
  }

  public enum Behaviour { Stand, Lean, Drink, Eat, Grumpy, Wander, Patrol, Spline }
  public enum PropLook { Crates, Barrels, Fire, Cart, Lantern, Sack, Parcel, Lever }

  public struct Spot {
    public float X, Z;
    public Spot (float x, float z) { X = x; Z = z; }
    public Spot Add (float x, float z) { return new Spot(X + x, Z + z); }
  }

  public sealed class NpcSpec {
    public string Id, Name, Conversation, Model;
    public bool Female;
    public Behaviour Behaviour;
    public Spot At;
    public float Yaw, Speed = 1.2f;
    /// <summary>Spline: smooth closed loop through these. Patrol: walked back and forth.</summary>
    public readonly List<Spot> Path = new List<Spot>();
  }

  public sealed class PropSpec {
    public string Id, Name, Prompt, Conversation, PickItem, RequiresActive;
    public PropLook Look;
    public Spot At;
    public Flag HideWhen;
  }

  public sealed class ZoneSpec { public string EventType, Key, StepId, Title; public Spot At; public float Size; public float HoldSeconds; }
  public sealed class EnemySpec { public string Key, Name, StepId; public int Count; public Spot At; public float Health; public bool Boss; }

  public sealed class SideQuest {
    public string Title;
    public Flag On, Done, Paid;
    public int Gold;
    public Func<GameFacts, string> Objective;
  }

  /// <summary>
  /// Turns a CityPlan into people, things and side quests. Pure and deterministic: the editor uses it to place objects and
  /// the game uses it again to register the same conversations, so ids always match.
  /// City space: 0,0 is the map marker, +Z is north (the main gate). Streets and features stay within 30 m of the centre.
  /// </summary>
  public sealed class CityContent {
    public const float Half = 45f;

    public readonly CityPlan Plan;
    public readonly List<NpcSpec> Npcs = new List<NpcSpec>();
    public readonly List<PropSpec> Props = new List<PropSpec>();
    public readonly List<ZoneSpec> Zones = new List<ZoneSpec>();
    public readonly List<EnemySpec> Enemies = new List<EnemySpec>();
    public readonly List<SideQuest> SideQuests = new List<SideQuest>();
    public readonly List<ConversationDef> Conversations = new List<ConversationDef>();

    readonly string prefix;
    readonly Random rng;
    readonly List<string> men, women;

    public CityContent (CityPlan plan) {
      Plan = plan;
      prefix = "city_" + plan.Site.Id;
      int seed = 17;
      foreach (var ch in plan.Site.Id) seed = unchecked(seed * 31 + ch);
      rng = new Random(seed);
      men = Shuffle("Aldo", "Bram", "Corin", "Dagfin", "Eskil", "Garrett", "Hale", "Ivar", "Jorund", "Kettil", "Orm", "Rurik");
      women = Shuffle("Astrid", "Brenna", "Dagny", "Elin", "Freya", "Gudrun", "Hilde", "Inga", "Liv", "Runa", "Sigrid", "Tova");
      Story();
      Quests();
      Townsfolk();
    }

    List<string> Shuffle (params string[] names) { return names.OrderBy(_ => rng.Next()).ToList(); }
    static string Take (List<string> names) { var n = names[0]; names.RemoveAt(0); names.Add(n); return n; }
    Flag F (string name) { return new Flag(prefix + "_" + name); }

    ConversationDef Talk (string key, ConversationNode start) {
      var def = new ConversationDef(new ConversationId(prefix + "_" + key), start);
      Conversations.Add(def);
      return def;
    }

    static Line Say (Speaker who, string text) { return Line.Of(who, text); }

    // ------------------------------------------------------------------ what the story asks for

    void Story () {
      var corners = new[] { new Spot(24, 24), new Spot(-24, 24), new Spot(-27, -27), new Spot(27, -27) };
      var places = new[] { new Spot(-27, -27), new Spot(27, -27), new Spot(27, 27), new Spot(-27, 27) };
      int corner = 0, place = 0, task = 0;
      Spot? zone = null;
      int inZone = 0;

      Spot Next () {
        if (zone == null) return corners[corner++ % corners.Length];
        var offsets = new[] { new Spot(0, 0), new Spot(-4, 3), new Spot(4, -3), new Spot(3, 4) };
        var o = offsets[inZone++ % offsets.Length];
        return zone.Value.Add(o.X, o.Z);
      }

      foreach (var need in Plan.Needs) {
        switch (need.Kind) {
          case NeedKind.Entry:
            Zones.Add(new ZoneSpec { EventType = need.EventType, Key = need.Key, StepId = need.StepId, Title = need.Title, At = new Spot(0, 40), Size = 16 });
            break;
          case NeedKind.Place:
            zone = places[place++ % places.Length];
            inZone = 0;
            Zones.Add(new ZoneSpec { EventType = need.EventType, Key = need.Key, StepId = need.StepId, Title = need.Title, At = zone.Value, Size = 12 });
            break;
          case NeedKind.Task:
            if (need.EventType == "Survive") {
              var at = Next();
              Zones.Add(new ZoneSpec { EventType = need.EventType, Key = need.Key, StepId = need.StepId, Title = need.Title, At = at, Size = 14, HoldSeconds = 45 });
              Enemies.Add(new EnemySpec { Key = prefix + "_guard", Name = "City Guard", StepId = need.StepId, Count = 3, At = at.Add(5, 5), Health = 25 });
            } else if (need.Count > 1) Spread(need);
            else TaskProp(need, task++, Next());
            break;
          case NeedKind.Pickup:
            Props.Add(new PropSpec { Id = prefix + "_pickup_" + need.Key, Name = need.Title, Prompt = "Take", PickItem = need.Key,
              RequiresActive = need.StepId, Look = PropLook.Lever, At = Next() });
            break;
          case NeedKind.Enemy:
            Enemies.Add(new EnemySpec { Key = need.Key, Name = need.Title.Replace("Defeat ", ""), StepId = need.StepId, Count = need.Count,
              At = need.Count == 1 ? new Spot(0, -33) : Next(), Health = need.Count == 1 ? 120 : 30, Boss = need.Count == 1 });
            break;
          case NeedKind.Talk: {
            var who = new Speaker(need.Title.Replace("Talk to ", "").Replace("Find ", ""));
            Talk("story_" + need.Key, Say(who, "I was told you would come."));
            Npcs.Add(new NpcSpec { Id = need.Key, Name = who.Name, Conversation = prefix + "_story_" + need.Key, Model = "Hunter_Male", At = new Spot(-3, 20), Yaw = 0 });
            break;
          }
        }
      }
    }

    void TaskProp (Need need, int index, Spot at) {
      var done = F("done_" + need.StepId);
      string verb = need.EventType == "Sabotage" ? "Sabotage it" : need.EventType == "Puzzle" ? "Work on it" : "Do it";
      var act = Say(Speaker.Narrator, "Done: " + need.Title + ".").Enter(Effect.Raise(need.EventType, need.Key), Effect.SetFlag(done));

      Line ask;
      if (need.EventType == "Puzzle") {
        // PLACEHOLDER puzzle: three pins, the middle one gives. Swap for a real minigame that raises the same event.
        ask = Say(Speaker.Narrator, need.Title + ". A strongbox, three pins.");
        var slip = Say(Speaker.Narrator, "The pin slips and the others drop back.");
        slip.GoTo(ask);
        ask.Option("Lift the first pin", slip).Option("Lift the second pin", act).Option("Lift the third pin", slip).Option("Leave it", null);
      } else {
        ask = Say(Speaker.Narrator, need.Title + ".");
        ask.Option(verb, act).Option("Not yet", null);
      }

      Talk("task_" + need.Key, new Branch()
        .If(Condition.HasFlag(done), Say(Speaker.Narrator, "That is already done."))
        .If(Condition.QuestActive(need.StepId), ask)
        .Else(Say(Speaker.Narrator, "Nothing to do here yet.")));

      var look = need.Key.Contains("food") ? PropLook.Sack : need.Key.Contains("stable") ? PropLook.Cart : need.EventType == "Puzzle" ? PropLook.Crates : PropLook.Fire;
      Props.Add(new PropSpec { Id = prefix + "_prop_" + need.Key, Name = need.Title, Prompt = "Look", Conversation = prefix + "_task_" + need.Key, Look = look, At = at });
    }

    // A step that counts several of something: that many separate spots around the city, each good once.
    void Spread (Need need) {
      var spots = new[] { new Spot(22, 9), new Spot(9, 22), new Spot(-9, 22), new Spot(-22, 9), new Spot(-22, -9), new Spot(-9, -22), new Spot(9, -22), new Spot(22, -9) };
      for (int i = 0; i < need.Count; i++) {
        var done = F("done_" + need.StepId + "_" + i);
        var at = spots[i % spots.Length].Add(i / spots.Length * 2f, 0);
        var act = Say(Speaker.Narrator, "That one will not be any use to them now.").Enter(Effect.Raise(need.EventType, need.Key), Effect.SetFlag(done));
        var ask = Say(Speaker.Narrator, "A stack of crates under an army seal.");
        ask.Option("Destroy it", act).Option("Leave it", null);
        Talk("cache_" + i, new Branch()
          .If(Condition.HasFlag(done), Say(Speaker.Narrator, "Nothing left but splinters."))
          .If(Condition.QuestActive(need.StepId), ask)
          .Else(Say(Speaker.Narrator, "Sealed crates. Best leave them for now.")));
        Props.Add(new PropSpec { Id = prefix + "_cache_" + i, Name = "Cache", Prompt = "Look", Conversation = prefix + "_cache_" + i, Look = PropLook.Crates, At = at, HideWhen = done });
      }
    }

    // ------------------------------------------------------------------ side quests

    SideQuest Side (string key, string title, int gold) {
      var q = new SideQuest { Title = title, Gold = gold, On = F(key + "_on"), Done = F(key + "_done"), Paid = F(key + "_paid") };
      SideQuests.Add(q);
      return q;
    }

    void Person (string key, string name, bool female, string model, Spot at, float yaw, Behaviour behaviour) {
      Npcs.Add(new NpcSpec { Id = prefix + "_" + key, Name = name, Female = female, Model = model, At = at, Yaw = yaw, Behaviour = behaviour, Conversation = prefix + "_" + key });
    }

    void Quests () {
      string city = Plan.Site.Name;

      // 1. Courier
      var courier = Side("courier", "A Parcel Across " + city, 25);
      string senderName = Take(women), receiverName = Take(men);
      var sender = new Speaker(senderName);
      var receiver = new Speaker(receiverName);
      var accept = Say(sender, "Bless you. " + receiverName + " drinks by the west wall.").Enter(Effect.Give(CityItems.parcel), Effect.SetFlag(courier.On));
      var offer = Say(sender, "You look like you walk fast. Would you take a parcel to " + receiverName + " for me?");
      offer.Option("Hand it here", accept).Option("Not today", null);
      Talk("sender", new Branch()
        .If(Condition.HasFlag(courier.Done), Say(sender, "He sent word it arrived. Thank you."))
        .If(Condition.HasFlag(courier.On), Say(sender, "Still got it? " + receiverName + " is by the west wall."))
        .Else(offer));
      var deliver = Say(receiver, "From " + senderName + "? About time. Here, for your trouble.").Enter(Effect.Take(CityItems.parcel), Effect.SetFlag(courier.Done));
      Talk("receiver", new Branch()
        .If(Condition.HasFlag(courier.On) & !Condition.HasFlag(courier.Done) & Condition.HasItem(CityItems.parcel), deliver)
        .Else(Say(receiver, "If you are not bringing me anything, you are in my light.")));
      courier.Objective = f => "Take the parcel to " + receiverName;
      Person("sender", senderName, true, "Peasent_Female", new Spot(5, 5), 225, Behaviour.Stand);
      Person("receiver", receiverName, false, "Peasent_Male", new Spot(-24, 6), 90, Behaviour.Drink);

      // 2. Gather
      var gather = Side("gather", "Spilled Stores", 30);
      string millerName = Take(men);
      var miller = new Speaker(millerName);
      var yes = Say(miller, "Three sacks. Check the lanes by the walls.").Enter(Effect.SetFlag(gather.On));
      var ask = Say(miller, "My cart threw three sacks of grain coming through town. Find them?");
      ask.Option("I will look", yes).Option("No", null);
      var hand = Say(miller, "All three, and dry. You have earned this.").Enter(Effect.Take(CityItems.grain, 3), Effect.SetFlag(gather.Done));
      Talk("miller", new Branch()
        .If(Condition.HasFlag(gather.Done), Say(miller, "We eat this week because of you."))
        .If(Condition.HasFlag(gather.On) & Condition.HasItem(CityItems.grain, 3), hand)
        .If(Condition.HasFlag(gather.On), Say(miller, "Three sacks. I cannot sell two."))
        .Else(ask));
      gather.Objective = f => f.Count(CityItems.grain) >= 3 ? "Bring the sacks to " + millerName : "Find the sacks (" + f.Count(CityItems.grain) + "/3)";
      Person("miller", millerName, false, "Peasent_Male", new Spot(-6, 6), 135, Behaviour.Grumpy);
      var sacks = new[] { new Spot(20, 14), new Spot(-14, 21), new Spot(-21, -13) };
      for (int i = 0; i < 3; i++)
        Props.Add(new PropSpec { Id = prefix + "_grain_" + i, Name = "Grain", Prompt = "Pick up", PickItem = CityItems.grain.Id, Look = PropLook.Parcel, At = sacks[i] });

      // 3. Rounds
      var rounds = Side("rounds", "Light the Lanterns", 20);
      string keeperName = Take(women);
      var keeper = new Speaker(keeperName);
      var lit = Enumerable.Range(0, 3).Select(i => F("lantern_" + i)).ToArray();
      var all = Condition.HasFlag(lit[0]) & Condition.HasFlag(lit[1]) & Condition.HasFlag(lit[2]);
      var go = Say(keeper, "Three lanterns round the square. Light them all.").Enter(Effect.SetFlag(rounds.On));
      var plea = Say(keeper, "My knees are done. Would you light the square's lanterns?");
      plea.Option("Gladly", go).Option("Another time", null);
      var paid = Say(keeper, "Now a body can walk home. Take this.").Enter(Effect.SetFlag(rounds.Done));
      Talk("keeper", new Branch()
        .If(Condition.HasFlag(rounds.Done), Say(keeper, "Still burning. Good."))
        .If(Condition.HasFlag(rounds.On) & all, paid)
        .If(Condition.HasFlag(rounds.On), Say(keeper, "I can see a dark one from here."))
        .Else(plea));
      rounds.Objective = f => {
        int n = lit.Count(f.HasFlag);
        return n >= 3 ? "Return to " + keeperName : "Light the lanterns (" + n + "/3)";
      };
      Person("keeper", keeperName, true, "Witch", new Spot(6, -6), 315, Behaviour.Stand);
      var posts = new[] { new Spot(12, 3), new Spot(-12, -3), new Spot(3, -12) };
      for (int i = 0; i < 3; i++) {
        var light = Say(Speaker.Narrator, "The wick catches.").Enter(Effect.SetFlag(lit[i]));
        var dark = Say(Speaker.Narrator, "A cold lantern.");
        dark.Option("Light it", light).Option("Leave it", null);
        Talk("lantern_" + i, new Branch()
          .If(Condition.HasFlag(lit[i]), Say(Speaker.Narrator, "It burns steadily."))
          .If(Condition.HasFlag(rounds.On), dark)
          .Else(Say(Speaker.Narrator, "A cold lantern.")));
        Props.Add(new PropSpec { Id = prefix + "_lantern_" + i, Name = "Lantern", Prompt = "Look", Conversation = prefix + "_lantern_" + i, Look = PropLook.Lantern, At = posts[i] });
      }
    }

    // ------------------------------------------------------------------ everyone else

    void Townsfolk () {
      string city = Plan.Site.Name;
      var tasks = Plan.Needs.Where(n => n.Kind == NeedKind.Task).ToList();
      var chatter = new[] {
        "Keep your head down in " + city + " and you will be fine.",
        "Bread costs more every week.",
        "I have walked this same stretch since I was small.",
        "They doubled the night watch. Nobody says why.",
        "Cold one coming. My elbow knows.",
      };
      int spoken = 0;

      void Local (string key, bool female, string model, Behaviour behaviour, Spot at, float yaw, float speed, params Spot[] path) {
        var name = Take(female ? women : men);
        var who = new Speaker(name);
        ConversationNode start = Say(who, chatter[spoken % chatter.Length]);
        if (tasks.Count > 0) {   // gossip that follows the story
          var t = tasks[spoken % tasks.Count];
          start = new Branch()
            .If(Condition.QuestActive(t.StepId), Say(who, "Not so loud. If someone meant to " + t.Title.ToLowerInvariant() + ", I saw nothing."))
            .Else(start);
        }
        spoken++;
        Talk(key, start);
        var npc = new NpcSpec { Id = prefix + "_" + key, Name = name, Female = female, Model = model, Behaviour = behaviour, At = at, Yaw = yaw, Speed = speed, Conversation = prefix + "_" + key };
        npc.Path.AddRange(path);
        Npcs.Add(npc);
      }

      // two watchmen on a rounded square loop, half a lap apart
      var ring = new[] { new Spot(17, 0), new Spot(15, 15), new Spot(0, 17), new Spot(-15, 15), new Spot(-17, 0), new Spot(-15, -15), new Spot(0, -17), new Spot(15, -15) };
      Local("watch_a", false, "Hunter_Male", Behaviour.Spline, ring[0], 0, 1.4f, ring);
      Local("watch_b", true, "Hunter_Female", Behaviour.Spline, ring[4], 180, 1.4f, ring.Skip(4).Concat(ring.Take(4)).ToArray());

      // a pedlar walking a figure of eight
      var eight = Enumerable.Range(0, 12).Select(i => { double t = i * Math.PI / 6; return new Spot(9 + 5 * (float)Math.Sin(t), 9 + 3 * (float)Math.Sin(2 * t)); }).ToArray();
      Local("pedlar", true, "Peasent_Female", Behaviour.Spline, eight[0], 90, 1.0f, eight);

      // a gravedigger circling
      var circle = Enumerable.Range(0, 8).Select(i => { double t = i * Math.PI / 4; return new Spot(-9 + 4 * (float)Math.Cos(t), -9 + 4 * (float)Math.Sin(t)); }).ToArray();
      Local("digger", false, "Gravedigger_Male", Behaviour.Spline, circle[0], 0, 0.8f, circle);

      // gate guards pacing back and forth
      Local("gate_a", false, "Hunter_Male", Behaviour.Patrol, new Spot(-6, 36), 90, 1.1f, new Spot(-6, 36), new Spot(-2, 36));
      Local("gate_b", false, "Hunter_Male", Behaviour.Patrol, new Spot(6, 36), 270, 1.1f, new Spot(6, 36), new Spot(2, 36));

      // wanderers
      Local("child_minder", true, "Peasent_Female", Behaviour.Wander, new Spot(-10, 10), 0, 0.9f);
      Local("labourer", false, "Peasent_Male", Behaviour.Wander, new Spot(10, -10), 0, 0.9f);

      // a pair talking, a leaner and someone at lunch
      Local("gossip_a", true, "Peasent_Female", Behaviour.Stand, new Spot(-4, 12), 90, 0);
      Local("gossip_b", false, "Peasent_Male", Behaviour.Grumpy, new Spot(-2.4f, 12), 270, 0);
      Local("leaner", false, "PlagueDoctor", Behaviour.Lean, new Spot(12, -5), 270, 0);
      Local("eater", true, "Priest_Female", Behaviour.Eat, new Spot(5, -13), 0, 0);
    }

    public void Register (GameEngine e) {
      // Known to the bag before any load, or saved parcels and sacks would be dropped.
      GameItems.RegisterDeclared(e.ItemDb, typeof(CityItems));
      foreach (var c in Conversations)
        if (!e.HasConversation(c.Id)) e.Register(c);
    }
  }
}
