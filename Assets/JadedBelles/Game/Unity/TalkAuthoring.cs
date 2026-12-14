using Conversations;
using GameCore;
using Interactions;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Pressing the button starts a conversation (an NPC).</summary>
public class TalkAuthoring : InteractableAuthoring {
  [Header("Talk")]
  [FormerlySerializedAs("actionArg")]
  public string conversation;             // id of a registered conversation, e.g. JourneyToTheEnd.Convos.Abraham.Value

  protected override InteractionAction BuildAction () {
    return InteractionAction.Talk(new ConversationId(conversation));
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(!e.HasConversation(new ConversationId(conversation)))
      Debug.LogError($"'{name}' talks to conversation '{conversation}', but no conversation with that id is registered.", this);
  }
}
