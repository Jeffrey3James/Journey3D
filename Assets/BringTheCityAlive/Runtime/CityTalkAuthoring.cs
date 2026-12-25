using Conversations;
using Interactions;

/// <summary>
/// Talk, for generated people and things. Unlike TalkAuthoring the object's id does not have to be declared in an
/// [InteractableIds] class, because city ids are made from the city name.
/// </summary>
public sealed class CityTalkAuthoring : InteractableAuthoring {
  public string conversation;
  protected override bool RequiresDeclaredId { get { return false; } }
  protected override InteractionAction BuildAction () {
    return InteractionAction.Talk(new ConversationId(conversation));
  }
}
