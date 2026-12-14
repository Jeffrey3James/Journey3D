using GameCore;
using GameModel;
using Interactions;
using UnityEngine;

/// <summary>
/// A door, gate or window. Pick the look with Kind (Door, Gate or Window); every one of them follows the same rules:
/// it can start open or locked, can need a key from the bag, can need a passcode, and raises the quest event Use when it opens.
/// A locked one that needs a code asks the game for a keypad (engine.PasscodeRequested), and your keypad answers with engine.SubmitPasscode.
/// </summary>
public class OpeningAuthoring : InteractableAuthoring {
  [Header("Opening")]
  public bool startsOpen;
  [Tooltip("Locked with no key and no passcode: it stays shut until a quest or your code calls engine.UnlockOpening(id).")]
  public bool startsLocked;
  [Tooltip("Id of an Item declared in your model, e.g. \"barn_key\". Empty = no key needed.")]
  public string keyItemId;
  [Tooltip("Tick to use the key up when it unlocks.")]
  public bool consumeKey;
  [Tooltip("What the player has to enter. Empty = no passcode.")]
  public string passcode;
  [Tooltip("Quest event raised when it opens. Empty = this object's id, which is what quest steps usually name.")]
  public string eventKey;

  protected override InteractionAction BuildAction () {
    var opening = new Opening();
    if(startsOpen) opening.StartsOpen();
    if(startsLocked) opening.StartsLocked();
    if(!string.IsNullOrEmpty(keyItemId)) {
      var key = InteractableIds.FindItem(keyItemId);
      if(key == null)
        throw new System.ArgumentException($"no Item with id '{keyItemId}' is declared. Add it to JourneyToTheEndModel.Items (or another class marked [InteractableIds]).");
      opening.RequiresKey(key, consumeKey);
    }
    if(!string.IsNullOrEmpty(passcode)) opening.RequiresPasscode(passcode);
    return InteractionAction.Operate(opening, string.IsNullOrEmpty(eventKey) ? null : eventKey);
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(kind != InteractableKind.Door && kind != InteractableKind.Gate && kind != InteractableKind.Window)
      Debug.LogWarning($"'{name}' is an OpeningAuthoring but its Kind is {kind}. Use Door, Gate or Window.", this);
  }
}
