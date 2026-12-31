using GameModel;
using Flags = GameModel.JourneyToTheEndModel.Flags;
using Steps = GameModel.JourneyToTheEndModel.Steps;
using Who = GameModel.JourneyToTheEndModel.Who;
using StoryEvents = GameModel.JourneyToTheEndModel.StoryEvents;

namespace Conversations {
  public static class JourneyToTheEndConversations {
    /// <summary>Conversation ids. The Inspector's TalkAuthoring.conversation on an NPC must match the .Value of one of these.</summary>
    public static class Convos {
      public static readonly ConversationId Abraham = new ConversationId("abraham_1");
      /// <summary>Not an NPC you walk up to: the game forces it the moment the axe is picked up (see JourneyToTheEnd.AddInterruptions).
      /// The stored id keeps its old text because the conversation asset is named after it.</summary>
      public static readonly ConversationId AbrahamAxeTip = new ConversationId("abraham_sword_tip");
      //public static readonly ConversationId AbrahamStartingDialogue = new ConversationId("abraham_starting_dialogue");


      public static readonly ConversationId Simone = new ConversationId("simone_1");
      public static readonly ConversationId OrbDawnward = new ConversationId("orb_dawnward_1");
      public static readonly ConversationId OrbDawnshift = new ConversationId("orb_dawnshift_1");
      public static readonly ConversationId OrbDawnreach = new ConversationId("orb_dawnreach_1");
      public static readonly ConversationId OrbDawnforge = new ConversationId("orb_dawnforge_1");
      public static readonly ConversationId OrbDawnbind = new ConversationId("orb_dawnbind_1");
      public static readonly ConversationId Penelope = new ConversationId("penelope_1");
      public static readonly ConversationId BanyorpTaunt = new ConversationId("banyorp_1");
      public static readonly ConversationId BanyorpAftermath = new ConversationId("banyorp_aftermath");

      public static readonly ConversationId DeskSign = new ConversationId("PRO_desk_sign");
    }

    public static class Cast {
      public static readonly Speaker Abraham = new Speaker("Abraham");
      public static readonly Speaker Simone = new Speaker("Simone");
      public static readonly Speaker Carter = new Speaker("Carter");
      public static readonly Speaker Carson = new Speaker("Carson");
      public static readonly Speaker Penelope = new Speaker("Penelope");
      public static readonly Speaker Banyorp = new Speaker("Banyorp");
      public static readonly Speaker DeskSIgn = new Speaker("Desk Sign");
    }

    /// <summary>
    /// Abraham's interruption when the axe is picked up: the player is stopped and turned toward him (if he is close) and he says
    /// his piece. Picking the axe up wakes the dire wolves in the cavern. It raises no quest event: the rations talk
    /// (talk_abraham_rations) is completed later, back home, by talking to him through AbrahamConversation.
    /// </summary>
    public static ConversationDef AbrahamAxeTipConversation () {
      var abraham = Cast.Abraham;

      var tip = Line.Of(abraham, "That's my old axe. It has served this family well.");
      tip.Say(abraham, "Careful, son. Taking it has stirred up the dire wolves in that cavern. Grip it tight and fight your way out!");

      return new ConversationDef(Convos.AbrahamAxeTip, tip);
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

      // 2. Rations: back home after the wolves. Dad asks for food ("talk_abraham_rations")
      var rations = Line.Of(abraham,
        "Alright Son, those wolves won't trouble us now. You can't go out to town without some rations.");
      rations.Say(abraham,
        "Get some water from the Well, dig up a few potatoes, and add the rabbit meat. Then cook yourself something to eat at the Stove.");

      // 3. The stew is made: "Alright, you ready?" ("talk_abraham_ready"). Talking to him completes the step, and chapter 2 begins.
      var ready = Line.Of(abraham, "Mmm, that smells wonderful. Alright, you ready?")
        .Enter(Effect.SetFlag(Flags.AbrahamThanked));   // fires when this line is shown

      // Homecoming after Banyorp ("sk_talk_dad"). DRAFT lines: replace with the story doc's.
      var homeWithGold = Line.Of(abraham, "Son, you're home. That is a lot of gold for one boy to carry.");
      homeWithGold.Say(abraham, "Sit a while and tell me about it. Then go and find your Uncle Jedburg.");
      var homeWithQuestions = Line.Of(abraham, "Son, you're home. You have the look of someone with more questions than he left with.");
      homeWithQuestions.Say(abraham, "Go and find your Uncle Jedburg. He may have some of the answers.");

      // 4. Nudge while the player is between quests
      var idle = Line.Of(abraham, "The road won't walk itself.");

      // 5. Back from Banyorp ("sk_home", Return Home). Talking to him completes it. DRAFT lines.
      var homecoming = Line.Of(abraham, "Son! You made it home.")
        .Enter(Effect.Raise(ConditionTypes.Reach, "abraham_home"));
      homecoming.Say(abraham, "Your Uncle Jedburg will want to hear about this. Go and find him.");

      // ---- Entry point: picks the line that matches the player's progress, first match wins ----
      var start = new Branch()
        .If(Condition.QuestActive("sk_home"), homecoming)
        .If(Condition.QuestActive(Steps.TalkAbraham), abrahamIntro)
        .If(Condition.QuestActive(Steps.TalkAbrahamRations), rations)
        .If(Condition.QuestActive(Steps.TalkAbrahamReady), ready)
        .If(Condition.QuestActive(Steps.TalkAbrahamHome) & Condition.HasFlag(Flags.TookTheMoney), homeWithGold)
        .If(Condition.QuestActive(Steps.TalkAbrahamHome), homeWithQuestions)
        .Else(idle);

      return new ConversationDef(Convos.Abraham, start)
        .Then(Effect.Raise(ConditionTypes.Talk, Who.Abraham));
    }

    /// <summary>
    /// Simone at her property. The wake-up scene and the Hemdawn Aura warning are cutscenes (simone_wake, kids_beat_you);
    /// this is what she says when the player walks up to her afterwards. She changes with the quest.
    /// The last branch (talk_simone_hideout) sets "hideout_known", which makes the map marker for Banyorp's castle appear.
    /// </summary>
    public static ConversationDef SimoneConversation () {
      var simone = Cast.Simone;

      // After the second fight: she tells him where Banyorp is.
      var hideout = Line.Of(simone, "Not bad. Not bad at all. You'll live a little longer now.")
        .Enter(Effect.SetFlag(Flags.HideoutKnown));
      hideout.Say(simone, "That crew that jumped you answers to a man named Banyorp. I know where he keeps himself.")
      .Say(simone, "There. I've put it on your map. Go and see what he has to say.");

      var back = Line.Of(simone, "Round the back there are five orbs. Put your hand on each and let your Aura answer.");
      var outside = Line.Of(simone, "My kids are outside. Go and meet them. Then tell me you can walk to the capital.");
      var idle = Line.Of(simone, "Rest while you can. The road will still be there.");

      var start = new Branch()
        .If(Condition.QuestActive(Steps.TalkSimoneHideout), hideout)
        .If(Condition.QuestActive(Steps.TryTheOrbs) | Condition.QuestActive(Steps.BeatKids), back)
        .If(Condition.QuestActive(Steps.SparLoss), outside)
        .Else(idle);

      return new ConversationDef(Convos.Simone, start)
        .Then(Effect.Raise(ConditionTypes.Talk, Who.Simone));
    }

    /// <summary>
    /// One of the five orbs behind Simone's property. Touching it shows how that orb reacts (each reacts differently), then raises Talk for the
    /// orb, which completes that orb's step. When all five are done the "orb_reveal" cutscene plays.
    /// The reaction lines are DRAFT text: replace them with the real ones. Only Dawnforge throws him back, and that choice is a placeholder too.
    /// </summary>
    static ConversationDef OrbConversation ( ConversationId id, InteractableId orb, string reaction ) {
      return new ConversationDef(id, Line.Of(Speaker.Narrator, reaction))
        .Then(Effect.Raise(ConditionTypes.Talk, orb));
    }

    public static ConversationDef OrbDawnwardConversation () {
      return OrbConversation(Convos.OrbDawnward, Who.OrbDawnward, "The Dawnward orb stays dark. It does not even flicker.");
    }
    public static ConversationDef OrbDawnshiftConversation () {
      return OrbConversation(Convos.OrbDawnshift, Who.OrbDawnshift, "The Dawnshift orb ripples once under your hand, then goes still.");
    }
    public static ConversationDef OrbDawnreachConversation () {
      return OrbConversation(Convos.OrbDawnreach, Who.OrbDawnreach, "The Dawnreach orb flares for a heartbeat, then dies as if you were not there.");
    }
    public static ConversationDef OrbDawnforgeConversation () {
      return OrbConversation(Convos.OrbDawnforge, Who.OrbDawnforge, "The Dawnforge orb throws you back. You land hard on the dirt.");
    }
    public static ConversationDef OrbDawnbindConversation () {
      return OrbConversation(Convos.OrbDawnbind, Who.OrbDawnbind, "The Dawnbind orb shivers and slides away from your hand.");
    }

    /// <summary>Penelope, Banyorp's daughter, before her fight. She has a lung condition and speaks in a whisper (a voice direction, not in the text).</summary>
    public static ConversationDef PenelopeConversation () {
      var penelope = Cast.Penelope;
      var first = Line.Of(penelope, "...you came all this way.");
      first.Say(penelope, "...father said to expect you.")
      .Say(penelope, "...I'm sorry. I don't have the breath to make this long.");
      return new ConversationDef(Convos.Penelope, first);
    }

    /// <summary>Banyorp, when his daughter is down and the fight with him begins.</summary>
    public static ConversationDef BanyorpConversation () {
      var banyorp = Cast.Banyorp;
      var first = Line.Of(banyorp, "You put hands on my daughter.");
      first.Say(banyorp, "I took your pack and left you breathing. That was the kind part.");
      return new ConversationDef(Convos.BanyorpTaunt, first);
    }

    /// <summary>
    /// After Banyorp falls: take the money and go home, or find out why the crew jumped him.
    /// The option raises one of the two Ending events; the matching step in "banyorp_fate" completes and the other locks out.
    /// </summary>
    public static ConversationDef BanyorpAftermathConversation () {
      var chest = Line.Of(Speaker.Narrator, "Banyorp's strongbox is open behind his chair. More gold than your family has ever seen.");
      // DRAFT endings: one line after each choice, so the Prologue does not just stop.
      var home = Line.Of(Speaker.Narrator, "You shoulder the gold and think of Dad. Whoever wanted you stopped can keep wondering.");
      var truth = Line.Of(Speaker.Narrator, "You leave the gold where it lies. Someone sent them, and you mean to find out who.");
      chest
        .Option("Take the money and go home to Dad.", home,
          Effect.Raise(StoryEvents.Ending, StoryEvents.TakeMoney))
        .Option("Someone sent his crew after me. I want to know why.", truth,
          Effect.Raise(StoryEvents.Ending, StoryEvents.SeekTruth));
      return new ConversationDef(Convos.BanyorpAftermath, chest);
    }
  }
}