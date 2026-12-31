using GameModel;
using Flags = GameModel.SkojoldborgModel.Flags;
using Steps = GameModel.SkojoldborgModel.Steps;
using StoryEvents = GameModel.SkojoldborgModel.StoryEvents;
using CutsceneIds = GameModel.SkojoldborgModel.CutsceneIds;

namespace Conversations {
  public static class SkojoldborgConversations {

    public static class Convos {
      public static readonly ConversationId FeastWalk = new ConversationId("jedburg_feast_walk");
      public static readonly ConversationId ChristianTowers = new ConversationId("christian_towers");
      public static readonly ConversationId Letter = new ConversationId("jedburg_letter");
      public static readonly ConversationId AnslyGate = new ConversationId("ansly_gate");
      public static readonly ConversationId AnslyShedsPack = new ConversationId("ansly_sheds_pack");
      public static readonly ConversationId AnslyDefeated = new ConversationId("ansly_defeated");
    }

    public static class Cast {
      public static readonly Speaker Jedburg = new Speaker("Jedburg");
      public static readonly Speaker Ansly = new Speaker("Antzy Ansly");
    }

    /// <summary>Jedburg takes the player on a walk during the feast and asks about Abraham.</summary>
    public static ConversationDef FeastWalkConversation () {
      var jed = Cast.Jedburg;

      // Built backward so every node exists before it is pointed at.
      var sinessa = Line.Of(jed, "Go and find Sinessa. She used to live on the path to Dragonmoor. Ask her about Abraham.")
        .Enter(Effect.SetFlag(Flags.AbrahamPastStarted));    // PLACEHOLDER side quest begins

      var secrets = Line.Of(jed, "He has his secrets, same as everyone else. I'd like to know what his are.");
      secrets.GoTo(sinessa);

      var trusting = Line.Of(jed, "Good. Loyalty counts for a lot in a war. But it doesn't tell you everything about a man.");
      trusting.GoTo(secrets);
      var guarded = Line.Of(jed, "That's about what I know too. Which is the problem.");
      guarded.GoTo(secrets);
      var curious = Line.Of(jed, "Because he fights like someone with something to prove. I've seen it before.");
      curious.GoTo(secrets);

      var ask = Line.Of(jed, "Tell me about Abraham. What do you know of him?")
        .Option("He's a friend. I trust him.", trusting)
        .Option("Not much. He keeps to himself.", guarded)
        .Option("Why are you asking?", curious);

      var start = Line.Of(Speaker.Narrator, "The feast roars behind you. Jedburg steers you away from the tables and onto the quiet side of the walls.");
      start.Say(jed, "Skojoldborg Reach is ours again. I think you're the one who can turn this war around.").GoTo(ask);

      return new ConversationDef(Convos.FeastWalk, start)
        .Then(Effect.Raise(ConditionTypes.Talk, SkojoldborgModel.Who.Jedburg));
    }

    /// <summary>DRAFT line: Christian points to the four towers.</summary>
    public static ConversationDef ChristianTowersConversation () {
      var line = Line.Of(new Speaker("Christian"), "DRAFT: See those four towers? The rest of our army can't move until they're ours. Take Signal, Prison and Granary in any order. Weather comes last.");
      return new ConversationDef(Convos.ChristianTowers, line)
        .Then(Effect.Raise(ConditionTypes.Talk, SkojoldborgModel.Who.Christian));
    }

    /// <summary>The morning-after letter that sends the player to Stormfang.</summary>
    public static ConversationDef LetterConversation () {
      var jed = Cast.Jedburg;
      var start = Line.Of(Speaker.Narrator, "You wake to a letter at your bedside, written in Jedburg's heavy hand.");
      start
        .Say(jed, "The tide has turned, friend. I'm taking men to Wolfmoor, and Christian is taking men to Ironfjord. We're not stopping.")
        .Say(jed, "Head for the City of Stormfang and destroy their supplies. Meet Christian and Berber at Thornwatch. They camp there five days before they attack.");

      return new ConversationDef(Convos.Letter, start)
        .Then(Effect.SetFlag(Flags.StormfangStarted),
              Effect.Raise(StoryEvents.Letter, StoryEvents.LetterRead));
    }

    /// <summary>
    /// Opening at the transport gate. Branches on whether the player stole the mechanism.
    /// The fight itself is combat code (the host starts it when this conversation ends).
    /// </summary>
    public static ConversationDef AnslyGateConversation () {
      var ansly = Cast.Ansly;

      var fight = Line.Of(ansly, "Enough talking. Let's see if you can keep up.");

      var challenge = Line.Of(ansly, "You're not the first to try. You'll be the first one I let watch me work.")
        .Option("Stand aside.", fight)
        .Option("You're too slow to stop me.", fight)
        .Option("I'm not leaving without that gate open.", fight);

      var withMechanism = Line.Of(ansly, "That mechanism in your hand. Give it back. The gate is mine to guard, and I'm done waiting.");
      withMechanism.GoTo(challenge);
      var withoutMechanism = Line.Of(ansly, "I heard the alarm from the armory. You don't have the mechanism, do you? Good. Then I only have to stop you here.");
      withoutMechanism.GoTo(challenge);

      var route = new Branch()
        .If(Condition.HasFlag(Flags.GateMechanismStolen), withMechanism)
        .Else(withoutMechanism);

      var start = Line.Of(Speaker.Narrator, "A blur crosses the gate lane and stops in front of you. The dust catches up a heartbeat later.");
      start.GoTo(route);

      return new ConversationDef(Convos.AnslyGate, start);
    }

    /// <summary>Phase 3 (below 25%): she drops her armor and munitions pack.</summary>
    public static ConversationDef AnslyShedsPackConversation () {
      var line = Line.Of(Cast.Ansly, "Too heavy. It always slows me down.")
        .Enter(Effect.PlayCutscene(CutsceneIds.AnslyShedsPack));
      return new ConversationDef(Convos.AnslyShedsPack, line);
    }

    /// <summary>
    /// After she falls. The DefeatAnsly step completes by itself; the GateOpens cutscene step completes when the cutscene ends,
    /// which finishes the Stormfang raid, so no CompleteQuest is needed here.
    /// </summary>
    public static ConversationDef AnslyDefeatedConversation () {
      var last = Line.Of(Cast.Ansly, "So fast... and I still lost.");
      last.Say(Speaker.Narrator, "You fit the mechanism into the gate. Gears grind, and the transport gate swings open.");
      return new ConversationDef(Convos.AnslyDefeated, last)
        .Then(Effect.PlayCutscene(CutsceneIds.GateOpens));
    }
  }
}
