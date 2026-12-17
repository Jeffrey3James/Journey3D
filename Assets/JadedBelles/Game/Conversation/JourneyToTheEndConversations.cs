using GameModel;
using Flags = GameModel.JourneyToTheEndModel.Flags;
using Steps = GameModel.JourneyToTheEndModel.Steps;
using Who = GameModel.JourneyToTheEndModel.Who;

namespace Conversations {
  public static class JourneyToTheEndConversations {
    /// <summary>Conversation ids. The Inspector's TalkAuthoring.conversation on an NPC must match the .Value of one of these.</summary>
    public static class Convos {
      public static readonly ConversationId Abraham = new ConversationId("abraham_1");
      /// <summary>Not an NPC you walk up to: the game forces it the moment the sword is picked up (see JourneyToTheEnd.AddInterruptions).</summary>
      public static readonly ConversationId AbrahamSwordTip = new ConversationId("abraham_sword_tip");
      //public static readonly ConversationId AbrahamStartingDialogue = new ConversationId("abraham_starting_dialogue");


      public static readonly ConversationId DeskSign = new ConversationId("PRO_desk_sign");
    }

    public static class Cast {
      public static readonly Speaker Abraham = new Speaker("Abraham");
      public static readonly Speaker DeskSIgn = new Speaker("Desk Sign");
    }

    /// <summary>
    /// Abraham's interruption when the sword is picked up: the player is stopped and turned toward him (if he is close) and he says
    /// his piece. It raises no quest event: the "Talk to Dad" rations step (talk_abraham_rations) is completed by talking to him
    /// through AbrahamConversation, not by this interruption.
    /// </summary>
    public static ConversationDef AbrahamSwordTipConversation () {
      var abraham = Cast.Abraham;

      var tip = Line.Of(abraham, "That's my old blade. Good steel.");
      tip.Say(abraham, "There are rabbits in the field. Go on, give it a good swing and see how it feels in your hand.");

      return new ConversationDef(Convos.AbrahamSwordTip, tip);
    }

    /*public static ConversationDef AbrahamStartingConversation () {
      var abraham = Cast.Abraham;

      var morningGreeting = Line.Of(abraham, 
        "Hey child. Come and talk to me.");

      return new ConversationDef(Convos.AbrahamStartingDialogue, morningGreeting);
    }*/

    /// <summary>Builds Abraham's conversation. This assembly can't see the engine, so GameEngine registers what this returns.</summary>
    public static ConversationDef AbrahamConversation () {
      var abraham = Cast.Abraham;

      // ---- Story order: what Abraham says as the player moves through the opening quests ----

      // 1. First meeting: the errand ("talk_abraham")
      var abrahamIntro = Line.Of(abraham,
        "Good morning my child. How are you this morning? ");
      abrahamIntro.Say(abraham, 
        "I have an errand for you. On the Table there is Map and a signed voucher for Cutlas Diamonds. I cant let you go out into the world without a way to protect yourself.In the back of the property. You remember that Rock I told you to never go near. Go to the very end of it. There is something there for you. ");

      // 2. Rations: thanks for the items, then the cooking instructions ("talk_abraham_rations")
      var completed = Line.Of(abraham,
        "Alright Son, You can't go out to town without some rations.");
      completed.Say(abraham,
        "Collect some water from the Well, go grab some potatoes, mix it with the rabbit meat you got at the Stove, and make you something to Eat.");

      var allCollected = Line.Of(abraham,
        "You have everything. Wonderful. Now get on the road, the capital won't wait.")
        .Enter(Effect.SetFlag(Flags.AbrahamThanked));   // fires when this line is shown
      allCollected.GoTo(completed);

      // 3. Nudge while the player is between quests
      var idle = Line.Of(abraham, "The road won't walk itself.");

      // ---- Entry point: picks the line that matches the player's progress, first match wins ----
      var start = new Branch()
        .If(Condition.QuestActive(Steps.TalkAbraham), abrahamIntro)        
        .If(Condition.QuestActive(Steps.TalkAbrahamRations), allCollected)
        .Else(idle);

      return new ConversationDef(Convos.Abraham, start)
        .Then(Effect.Raise(ConditionTypes.Talk, Who.Abraham));
    }
  }
}