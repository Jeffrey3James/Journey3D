using GameModel;
using Interactions;
using UnityEngine;

/// <summary>
/// Pressing the button puts an item in the bag and raises the quest event Collect (a herb, a map).
/// Type the item's id exactly as declared in your model (e.g. "world_map" from JourneyToTheEndModel.Items); the name comes from there.
/// The interactable id above only has to be unique in the scene, since two pickups may give the same item.
/// </summary>
public class PickAuthoring : InteractableAuthoring {
  [Header("Pick up")]
  public string itemId;                   // an Item declared in a class marked [InteractableIds], e.g. "world_map"

  protected override bool RequiresDeclaredId { get { return false; } }

  protected override InteractionAction BuildAction () {
    if(string.IsNullOrEmpty(itemId)) throw new System.ArgumentException("itemId is empty.");
    var item = InteractableIds.FindItem(itemId);
    if(item == null)
      throw new System.ArgumentException($"no Item with id '{itemId}' is declared. Add it to JourneyToTheEndModel.Items (or another class marked [InteractableIds]).");
    return InteractionAction.Pick(item);
  }
}
