using GameModel;
using Flags = GameModel.BouncingBobbiModel.Flags;
using StoryEvents = GameModel.BouncingBobbiModel.StoryEvents;

namespace Conversations {
  public static class BouncingBobbiConversations {

    public static class Convos {
      public static readonly ConversationId JedburgBoard = new ConversationId("jedburg_board");
      public static readonly ConversationId MoleLetter = new ConversationId("bobbi_mole_letter");
      public static readonly ConversationId DropOff = new ConversationId("jedburg_drop_off");
      public static readonly ConversationId BobbyCell = new ConversationId("bobbi_cell");
    }

    public static class Cast {
      /// <summary>Two speakers on purpose: every line uses Bobby until she is identified as a girl, then Bobbi.</summary>
      public static readonly Speaker Bobby = new Speaker("Bobby");
      public static readonly Speaker Bobbi = new Speaker("Bobbi");
    }

    static Speaker Jedburg { get { return SkojoldborgConversations.Cast.Jedburg; } }

    /// <summary>Jedburg after Ironfjord. The board with 12 pictures: Bobby first, the other 11 are side quests.</summary>
    public static ConversationDef JedburgBoardConversation () {
      var jed = Jedburg;

      var last = Line.Of(jed, "Start with Bobby. If we bring one of them home, the rest of the board might start to look possible.");

      var board = Line.Of(Speaker.Narrator, "Jedburg walks to a board on the wall. Twelve faces are pinned to it. The first is Bobby.")
        .Option("Who are the other eleven?", Line.Of(jed, "The rest of the founders. Every one of them is in a cell somewhere. One at a time.").GoTo(last))
        .Option("Why Bobby first?", Line.Of(jed, "Because Bobby is the one I can reach. The others, I don't even have a map for yet.").GoTo(last));

      var blame = Line.Of(jed, "I should have gone myself. Christian is hurt because I sent him. I won't pretend that wasn't on me.");
      blame
        .Option("It wasn't your fault.", Line.Of(jed, "Kind of you to say. The board says otherwise.").GoTo(board))
        .Option("Then fix it.", Line.Of(jed, "That's the idea.").GoTo(board));

      var start = Line.Of(jed, "We lost Jebediah at Ironfjord, and Christian came back hurt.");
      start.Say(jed, "Every one of the founders is captured. Without them we are a fraction of what we were.").GoTo(blame);

      return new ConversationDef(Convos.JedburgBoard, start)
        .Then(Effect.Raise(ConditionTypes.Talk, SkojoldborgModel.Who.Jedburg));
    }

    /// <summary>The mole's letter: Bobby has been moved.</summary>
    public static ConversationDef MoleLetterConversation () {
      var start = Line.Of(Speaker.Narrator, "A folded letter, unsigned. The handwriting is cramped, and the ink smears where it was written in a hurry.");
      start
        .Say(Speaker.Narrator, "\"Bobby has been moved again. They shift Bobby every few days. Too volatile to keep in one place.\"")
        .Say(Speaker.Narrator, "\"This time it's Hrafsnby Village, in the jail. Jedburg doesn't have the men to take that place. You'll have to go in yourselves and break Bobby out.\"");
      return new ConversationDef(Convos.MoleLetter, start)
        .Then(Effect.Raise(StoryEvents.Letter, StoryEvents.MoleLetter));
    }

    /// <summary>Jedburg drops the player just outside Hrafsnby, dressed as a beggar.</summary>
    public static ConversationDef DropOffConversation () {
      var jed = Jedburg;
      var start = Line.Of(Speaker.Narrator, "A ragged coat, a patched hood, and a cup of coins that aren't yours. Hrafsnby's walls are just ahead.");
      start.Say(jed, "This is as close as we can get. If they see us with you, it's over.")
        .Say(jed, "Don't come back without Bobby.");
      return new ConversationDef(Convos.DropOff, start);
    }

    /// <summary>
    /// The cell talk (step LocateBobbi). She tests the player, but every question is about the player, so no answer fails.
    /// Every line before the reveal spells her Bobby. The reveal flips Flags.BobbiRevealed and the name from then on is Bobbi.
    /// </summary>
    public static ConversationDef BobbyCellConversation () {
      var bobby = Cast.Bobby;
      var bobbi = Cast.Bobbi;

      // ---- after the reveal ----
      var nibling = Line.Of(bobbi, "Of course you are. That explains the stubbornness. All right, nibling, let's get out of here.");

      var employ = Line.Of(bobbi, "You seem like a person Jedburg would employ.")
        .Option("I'm his nibling.", nibling)
        .Option("Something like that.", Line.Of(bobbi, "Something like that. Fine. Let's go."));

      // ---- the reveal: where the androgyny ends ----
      var reveal = Line.Of(Speaker.Narrator, "The hood slips back when she laughs. The voice you couldn't place makes sense now: a girl, not much older than you.")
        .Enter(Effect.SetFlag(Flags.BobbiRevealed));
      reveal.GoTo(employ);

      // ---- the test: every question is about the player ----
      var q3reply = Line.Of(bobby, "Plans. Good. I'd have worried if you didn't have any.");
      q3reply.GoTo(reveal);
      var q3 = Line.Of(bobby, "Last one. When this is over, what do you want?")
        .Option("A home to go back to.", q3reply)
        .Option("To win this war.", q3reply)
        .Option("I haven't thought that far.", Line.Of(bobby, "Honest, at least.").GoTo(reveal));

      var q2reply = Line.Of(bobby, "Interesting.");
      q2reply.GoTo(q3);
      var q2 = Line.Of(bobby, "Who do you answer to?")
        .Option("Myself.", q2reply)
        .Option("My family.", q2reply)
        .Option("Whoever needs me.", q2reply);

      var q1reply = Line.Of(bobby, "Mm. That tells me something.");
      q1reply.GoTo(q2);
      var q1 = Line.Of(bobby, "No wrong answers. What do you do when you're cornered?")
        .Option("Fight my way out.", q1reply)
        .Option("Talk my way out.", q1reply)
        .Option("Wait for a better chance.", q1reply);

      var start = Line.Of(bobby, "Another one they threw in here. You don't look like the usual kind.");
      start.GoTo(q1);

      return new ConversationDef(Convos.BobbyCell, start)
        .Then(Effect.Raise(ConditionTypes.Talk, BouncingBobbiModel.Who.Bobbi));
    }
  }
}
