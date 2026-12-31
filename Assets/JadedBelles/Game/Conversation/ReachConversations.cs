using GameModel;

namespace Conversations {
  /// <summary>DRAFT dialogue for Regain Skojoldborg Reach (the dungeon GDD). Rewrite the lines freely.</summary>
  public static class ReachConversations {

    public static class Convos {
      public static readonly ConversationId Passage = new ConversationId("sk_passage_quiet");
      public static readonly ConversationId Library = new ConversationId("sk_library_truth");
      public static readonly ConversationId Result = new ConversationId("sk_reach_result");
      /// <summary>Berber's report after each tower: Signal, Prison, Granary, Weather.</summary>
      public static readonly ConversationId[] Reports = {
        new ConversationId("sk_report_signal"), new ConversationId("sk_report_prison"),
        new ConversationId("sk_report_granary"), new ConversationId("sk_report_weather") };
    }

    static readonly string[] ReportLines = {
      "The bells have stopped. Nobody else is coming for them.",
      "Your prisoners are on their feet, and they're fighting on our side.",
      "The food's out of the fire. People here will eat this winter.",
      "The fog is coming apart. Get back to the atrium." };

    static readonly Speaker Berber = new Speaker("Berber");
    static Speaker Jedburg { get { return SkojoldborgConversations.Cast.Jedburg; } }

    public static ConversationDef Passage () {
      var start = Line.Of(Speaker.Narrator, "The passage to Skojoldborg Hall is shut fast. Jedburg goes quiet.");
      start.Say(Jedburg, "Not today. How it fell is a story for another time. Go and help Christian.");
      return new ConversationDef(Convos.Passage, start);
    }

    public static ConversationDef Library () {
      var start = Line.Of(Speaker.Narrator, "Inside the book with the crest is the gate key, and two names written side by side: Berber and Christian.");
      start.Say(Speaker.Narrator, "This is where they met.");
      return new ConversationDef(Convos.Library, start)
        .Then(Effect.Give(SkojoldborgModel.Items.libraryKey));
    }

    public static ConversationDef Report (int tower) {
      return new ConversationDef(Convos.Reports[tower], Line.Of(Berber, ReportLines[tower]));
    }

    public static ConversationDef Result () {
      var start = Line.Of(Speaker.Narrator, "Mary falls, and the fog lifts off Hrafsnby.");
      start.Say(Speaker.Narrator, "The freed captives and villagers come out. The saved food is handed round.")
        .Say(Jedburg, "You did that. All of this is what we fight for, not just the walls.")
        .Say(Jedburg, "The way to Skojoldborg Hall is open. The Reach is ours, and it's your home now.");
      return new ConversationDef(Convos.Result, start);
    }
  }
}
