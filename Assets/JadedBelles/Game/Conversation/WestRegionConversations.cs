using GameModel;
using static GameModel.WestRegionModel;

namespace Conversations {
  /// <summary>PLACEHOLDER dialogue for the western region. Write the real lines here.</summary>
  public static class WestRegionConversations {

    /// <summary>The NPC's conversation id is the NPC's own id (what the scene's TalkAuthoring holds).</summary>
    public static ConversationDef Giver (SideQuest def) {
      var npc = new Speaker(def.GiverName);

      var after = Line.Of(npc, "PLACEHOLDER: Thanks again for your help.");

      var turnIn = Line.Of(npc, "PLACEHOLDER: You did it. Thank you.")
        .Enter(Effect.Raise(ConditionTypes.Talk, def.Giver.Value));      // completes the return step

      var reminder = Line.Of(npc, "PLACEHOLDER: Have you been there yet? Check your map.");

      var accepted = Line.Of(npc, "PLACEHOLDER: Good. I marked the place for you.")
        .Enter(Effect.Raise(ConditionTypes.Accept, def.Id));             // starts the side quest
      var declined = Line.Of(npc, "PLACEHOLDER: Another time, then.");

      var offer = Line.Of(npc, "PLACEHOLDER: Could you do something for me?")
        .Option("I'll help.", accepted)
        .Option("Not now.", declined);

      var start = new Branch()
        .If(Condition.HasFlag(def.Done), after)
        .If(Condition.QuestActive(def.ReturnStep), turnIn)
        .If(Condition.QuestActive(def.TaskStep), reminder)
        .Else(offer);

      return new ConversationDef(new ConversationId(def.Giver.Value), start);
    }

    public static ConversationDef Secret (InteractableId secret) {
      var found = Line.Of(Speaker.Narrator, "PLACEHOLDER: You found something hidden here.")
        .Enter(Effect.SetFlag(SecretFound(secret)));
      return new ConversationDef(new ConversationId(secret.Value), found);
    }
  }
}
