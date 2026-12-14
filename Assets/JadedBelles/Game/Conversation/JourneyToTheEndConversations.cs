using GameModel;
using Flags = GameModel.JourneyToTheEndModel.Flags;
using Who = GameModel.JourneyToTheEndModel.Who;

namespace Conversations {
  public static class JourneyToTheEndConversations {
    /// <summary>Conversation ids. The Inspector's TalkAuthoring.conversation on an NPC must match the .Value of one of these.</summary>
    public static class Convos {
      public static readonly ConversationId Abraham = new ConversationId("abraham_1");
      /// <summary>Not an NPC you walk up to: the game forces it the moment the sword is picked up (see JourneyToTheEnd.AddInterruptions).</summary>
      public static readonly ConversationId AbrahamSwordTip = new ConversationId("abraham_sword_tip");
      public static readonly ConversationId DeskSign = new ConversationId("PRO_desk_sign");
    }

    public static class Cast {
      public static readonly Speaker Abraham = new Speaker("Abraham");
      public static readonly Speaker DeskSIgn = new Speaker("Desk Sign");
    }

    /// <summary>
    /// Abraham's interruption when the sword is picked up: the player is stopped and turned toward him (if he is close), he says
    /// his piece, and the "Show Dad the sword" step completes when it ends, so there is no walking back to him.
    /// </summary>
    public static ConversationDef AbrahamSwordTipConversation () {
      var abraham = Cast.Abraham;

      var tip = Line.Of(abraham, "That's my old blade. Good steel.");
      tip.Say(abraham, "There are rabbits in the field. Go on, give it a good swing and see how it feels in your hand.");

      return new ConversationDef(Convos.AbrahamSwordTip, tip)
        .Then(Effect.Raise(ConditionTypes.Talk, Who.Abraham));   // completes "talk_abraham_sword" and opens "practice_sword"
    }

    /// <summary>Builds Abraham's conversation. This assembly can't see the engine, so GameEngine registers what this returns.</summary>
    public static ConversationDef AbrahamConversation () {
      var abraham = Cast.Abraham;

      var abrahamIntro = Line.Of(abraham,
        "Good morning my child. How are you this morning? ");

      abrahamIntro.Say(abraham, "I have an errand for you.There is a very important showcase going on in the capital.I am in need of a specific set of knives as well other things.There is a map on the table, the list of items I require as well as the wagon at back.Collect those Items and make your way out the gate onto Capital Road!");

      var allCollected = Line.Of(abraham,
        "You have everything. Wonderful. Now get on the road, the capital won't wait.")
        .Enter(Effect.SetFlag(Flags.AbrahamThanked));   // fires when this line is shown

      var swordReaction = Line.Of(abraham, "That's my old blade. Good steel. There are rabbits in the field, so see how it feels in your hand.");

      var idle = Line.Of(abraham, "The road won't walk itself.");
      var hasSword = Line.Of(abraham, "How about you try giving that thing a swing.");

      var completed = Line.Of(abraham, 
        "Alright Son, You can't go out to town without some rations.");
      completed.Say(abraham,
          "Collect some water from the Well, go grab some potatoes, mix it with the rabbit meat you got at the Stove, and make you something to Eat."
        );

      var afterCollected = new Branch()
        .If(Condition.HasFlag(Flags.AbrahamStepOne), completed);

      var afterSword = new Branch()
          .If(Condition.HasFlag(Flags.SwordPracticed), idle)
          .Else(hasSword);
      allCollected.GoTo(completed);

      var afterItems = new Branch()
        .If(Condition.HasFlag(Flags.AbrahamThanked), idle)
        .Else(allCollected);

          var start = new Branch()
        .If(Condition.QuestActive("talk_abraham"), abrahamIntro)
        .If(Condition.QuestActive("talk_abraham_sword"), swordReaction)
        .If(Condition.QuestActive("talk_abraham_rations"), allCollected)
        .If(Condition.QuestDone("collect-travel-items"), idle)
        .If(Condition.HasFlag(Flags.SwordCollected), afterSword)
        .Else(idle);

      return new ConversationDef(Convos.Abraham, start)
        .Then(Effect.Raise(ConditionTypes.Talk, Who.Abraham));
    }
  }
}
