using GameModel;
using GameUnity;
using Interactions;
using UnityEngine;

/// <summary>Pressing the button raises the quest event Use (a gate, a door, a basin).</summary>
public class UseAuthoring : InteractableAuthoring {
  [Header("Use")]
  public string eventKey;                 // leave empty to use this object's id, which is what quest steps usually name

  protected override InteractionAction BuildAction () {
    return string.IsNullOrEmpty(eventKey) ? InteractionAction.Use() : InteractionAction.Use(eventKey);
  }
}
