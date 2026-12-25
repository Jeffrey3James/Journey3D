using GameModel;
using static GameModel.LaterStoryModel;

namespace Conversations {
  /// <summary>DRAFT dialogue built from the story beats. Rewrite freely; keep the Raise effects, they move the quests.</summary>
  public static class LaterStoryConversations {

    public static class Convos {
      public static readonly ConversationId MoleLetter = new ConversationId("montaclay_artifact_letter");
      public static readonly ConversationId Ferry = new ConversationId("bjorndale_1");
      public static readonly ConversationId Artifact = new ConversationId("artifact_choice");
      public static readonly ConversationId DockReturn = new ConversationId("bjorndale_2");
      public static readonly ConversationId Junberg = new ConversationId("junberg_request");
      public static readonly ConversationId Sinessa = new ConversationId("sinessa_flashback");
      public static readonly ConversationId Desmon = new ConversationId("desmon_secret");
      public static readonly ConversationId BanyorpAsks = new ConversationId("banyorp_medicine");
      public static readonly ConversationId Wesleyan = new ConversationId("wesleyan_1");
      public static readonly ConversationId Diagnosis = new ConversationId("wesleyan_2");
    }

    static readonly Speaker Bjorndale = new Speaker("Bjorndale");
    static readonly Speaker Montaclay = new Speaker("Montaclay");
    static readonly Speaker Junberg = new Speaker("Junberg");
    static readonly Speaker Sinessa = new Speaker("Sinessa");
    static readonly Speaker Desmon = new Speaker("Desmon Diallo");
    static readonly Speaker Banyorp = new Speaker("Banyorp");
    static readonly Speaker Wesleyan = new Speaker("Wesleyan");
    static readonly Speaker Jedburg = new Speaker("Jedburg");

    static Effect Story (string key) { return Effect.Raise(Events.Story, key); }
    static Effect Talked (InteractableId who) { return Effect.Raise(ConditionTypes.Talk, who); }
    static ConversationDef Make (ConversationId id, Line start) { return new ConversationDef(id, start); }

    public static ConversationDef MoleLetterConversation () {
      var start = Line.Of(Montaclay, "The Queen has a new artifact. She's holding a private meeting, and it turns on that thing.");
      start.Say(Jedburg, "Listen. There's one way in there without you getting clapped on sight. Over the Vee Eye River. I know a ferryman.")
        .Enter(Story("artifact_letter"));
      return Make(Convos.MoleLetter, start);
    }

    public static ConversationDef FerryConversation () {
      var bribe = Line.Of(Bjorndale, "That is a crazy amount of money. He'll leave me be. For that, I'd leave me be.");
      var barter = Line.Of(Bjorndale, "Sit down with him? ...Wait. He's got our mother's chin. That's my brother! Well. We're in business.");
      var beat = Line.Of(Speaker.Narrator, "You crack your knuckles and go looking for DBT.");

      var ask = Line.Of(Bjorndale, "So what are you gonna do about him?")
        .Option("Pay DBT to leave him alone.", bribe, Effect.SetFlag(Flags.BribedDbt), Story("dbt_decided"), Story("dbt_settled"))
        .Option("Get them to sit down and talk.", barter, Effect.SetFlag(Flags.BarteredDbt), Story("dbt_decided"), Story("dbt_settled"))
        .Option("Beat him up.", beat, Story("dbt_decided"));

      var start = Line.Of(Bjorndale, "You gotta help me before I let you over. This idiot gang keeps scaring my cattle, and my milk's down.")
        .Enter(Talked(Who.Bjorndale));
      start.Say(Bjorndale, "I ferry milk to the back guard on contract. He is ruining my bread.").GoTo(ask);
      return Make(Convos.Ferry, start);
    }

    public static ConversationDef ArtifactConversation () {
      var start = Line.Of(Speaker.Narrator, "The orb sits within reach: three affinity orbs mashed into one. Guards are closing on every door.");
      start.Say(Speaker.Narrator, "Take it and you're captured. Leave it and you might get out.")
        .Option("Leave it and run.", null, Story("artifact_left"));
      return Make(Convos.Artifact, start);
    }

    public static ConversationDef DockReturnConversation () {
      var trouble = Line.Of(Bjorndale, "He took the money and he's STILL messing with my cattle!");
      var quiet = Line.Of(Bjorndale, "Not a peep out here. Cows are happy. I'm happy.").Enter(Story("dock_quiet"));
      var route = new Branch().If(Condition.HasFlag(Flags.BribedDbt), trouble).Else(quiet);
      var start = Line.Of(Speaker.Narrator, "The ferry bumps against the dock.").Enter(Talked(Who.Bjorndale));
      start.GoTo(route);
      return Make(Convos.DockReturn, start);
    }

    public static ConversationDef JunbergConversation () {
      var start = Line.Of(Speaker.Narrator, "The door bangs open in the middle of the night.").Enter(Talked(Who.Junberg));
      start.Say(Junberg, "Urgent word from Ironfjord. They're asking for emergency help.")
        .Say(Jedburg, "Get up. You, me, Christian and Berber. We ride now.");
      return Make(Convos.Junberg, start);
    }

    public static ConversationDef SinessaFlashbackConversation () {
      var start = Line.Of(Sinessa, "So he sent you to ask about Abraham.").Enter(Talked(SkojoldborgModel.Who.Sinessa));
      start.Say(Sinessa, "He was young, far from home, and he wouldn't stop asking what else was down in that rock.");
      return Make(Convos.Sinessa, start);
    }

    public static ConversationDef DesmonConversation () {
      var start = Line.Of(Speaker.Narrator, "A figure walks out of the dark.").Enter(Talked(Who.Desmon));
      start.Say(Desmon, "I am what your people call a dark elf. Do you want to know a secret?")
        .Say(Speaker.Narrator, "He's across the cavern before the question is finished.");
      return Make(Convos.Desmon, start);
    }

    public static ConversationDef BanyorpAsksConversation () {
      var start = Line.Of(Banyorp, "Penelope's medicine. Only the Queen's scientist can make it.").Enter(Talked(JourneyToTheEndModel.Who.Banyorp));
      start.Say(Banyorp, "Find out what's going on with it. Please.");
      return Make(Convos.BanyorpAsks, start);
    }

    public static ConversationDef WesleyanConversation () {
      var start = Line.Of(Wesleyan, "A condition only one man can treat? I've never heard of it.").Enter(Talked(Who.Wesleyan));
      start.Say(Wesleyan, "Bring the girl to me.");
      return Make(Convos.Wesleyan, start);
    }

    public static ConversationDef DiagnosisConversation () {
      var raid = Line.Of(Banyorp, "Then we burn his lab and let the whole town hear why.");
      var join = Line.Of(Banyorp, "...Fine. Not today. But I'll be there when the Queen falls.");
      var choose = Line.Of(Banyorp, "He made her sick to sell her the cure. I want him to pay.")
        .Option("I'll help you.", raid, Effect.SetFlag(Flags.HelpedBanyorp), Story("banyorp_decided"))
        .Option("Join the resistance instead.", join, Effect.SetFlag(Flags.BanyorpJoined), Story("banyorp_decided"), Story("banyorp_joins"));
      var start = Line.Of(Wesleyan, "There was nothing wrong with her. The medicine has been causing it.").Enter(Talked(Who.Wesleyan));
      start.GoTo(choose);
      return Make(Convos.Diagnosis, start);
    }
  }
}
