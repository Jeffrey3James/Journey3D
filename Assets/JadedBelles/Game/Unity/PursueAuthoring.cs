using GameCore;
using Interactions;
using UnityEngine;

/// <summary>Pressing the button chooses a quest node the player can pursue (a choice between jobs).</summary>
public class PursueAuthoring : InteractableAuthoring {
  [Header("Pursue")]
  public string questNode;                // id of a quest node waiting for a choice

  protected override InteractionAction BuildAction () {
    return InteractionAction.Pursue(questNode);
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    CheckQuestNode(e, "questNode", questNode);
  }
}
