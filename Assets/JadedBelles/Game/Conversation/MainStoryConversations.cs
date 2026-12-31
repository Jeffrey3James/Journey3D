using GameModel;

namespace Conversations {
  /// <summary>DRAFT dialogue for the steps the campaign was missing. Rewrite freely; keep the Raise effects.</summary>
  public static class MainStoryConversations {

    public static class Convos {
      public static readonly ConversationId Plan = new ConversationId("sk_berber_plan");
      public static readonly ConversationId Gate = new ConversationId("sk_gate_eight");
      public static readonly ConversationId Books = new ConversationId("hc_rigged_books");
      public static readonly ConversationId Valeria = new ConversationId("tf_valeria_taken");
      public static readonly ConversationId NoCodeWord = new ConversationId("em_no_code_word");
      public static readonly ConversationId Ferry = new ConversationId("em_bjorndale");
      public static readonly ConversationId OneMoreFile = new ConversationId("em_one_more_file");
      public static readonly ConversationId Helga = new ConversationId("ln_helga_taken");
    }

    static readonly Speaker Berber = new Speaker("Berber");
    static readonly Speaker Christian = new Speaker("Christian");
    static readonly Speaker Montaclay = new Speaker("Montaclay");
    static readonly Speaker Bjorndale = new Speaker("Bjorndale");
    static Speaker Jedburg { get { return SkojoldborgConversations.Cast.Jedburg; } }

    static ConversationDef Make (ConversationId id, Line start) { return new ConversationDef(id, start); }

    public static ConversationDef PlanConversation () {
      var start = Line.Of(Christian, "We hit the gate head-on.");
      start.Say(Berber, "And die at it. Somebody goes in quiet, finds the key, and opens it for the rest of us.");
      return Make(Convos.Plan, start).Then(Effect.Raise(ConditionTypes.Talk, MainStoryModel.Who.Berber));
    }

    public static ConversationDef GateConversation () {
      var start = Line.Of(Speaker.Narrator, "The gate swings open and Berber leads the team through.");
      start.Say(Speaker.Narrator, "Christian: a smaller man.")
        .Say(Speaker.Narrator, "Berber: a large woman, built like an Amazon.")
        .Say(Speaker.Narrator, "Jebediah: gung-ho.")
        .Say(new Speaker("Jebediah"), "DRAFT: Finally! Point me at something.")
        .Say(Speaker.Narrator, "Two more fighters slip in behind them.")
        .Say(Berber, "DRAFT: I'll hold the atrium. Go.");
      return Make(Convos.Gate, start);
    }

    public static ConversationDef BooksConversation () {
      var start = Line.Of(Speaker.Narrator, "A second set of books. Behind it, a stack of ballots with Grace's name on them, never counted.");
      start.Say(Speaker.Narrator, "The landslide never happened. The election was rigged.");
      return Make(Convos.Books, start);
    }

    public static ConversationDef ValeriaConversation () {
      var start = Line.Of(Speaker.Narrator, "Valeria is beaten, but alive. The Queen's soldiers drag her out before you can reach her.");
      return Make(Convos.Valeria, start);
    }

    public static ConversationDef NoCodeWordConversation () {
      var start = Line.Of(Jedburg, "Hold on. Montaclay always signs with the code word. It isn't here.");
      start.Say(Jedburg, "Somebody is watching her. I'm not losing another one. Go get her, and take Bobbi.");
      return Make(Convos.NoCodeWord, start).Then(Effect.Raise("Story", "em_letter"));
    }

    public static ConversationDef FerryConversation () {
      var start = Line.Of(Bjorndale, "Back way into the capital? Get in the boat and keep your head down.");
      return Make(Convos.Ferry, start).Then(Effect.Raise(ConditionTypes.Talk, LaterStoryModel.Who.Bjorndale));
    }

    public static ConversationDef OneMoreFileConversation () {
      var start = Line.Of(Montaclay, "I'm not leaving without one more file.");
      start.Option("Then we get the file.", null, Effect.Raise("Story", "records_route"))
        .Option("We're leaving now.", null, Effect.Raise("Story", "leave_route"));
      return Make(Convos.OneMoreFile, start);
    }

    public static ConversationDef HelgaConversation () {
      var start = Line.Of(Speaker.Narrator, "The Queen's soldiers pull Helga out. The people of Ironfjord are alive. Their mine is gone.");
      return Make(Convos.Helga, start);
    }
  }
}
