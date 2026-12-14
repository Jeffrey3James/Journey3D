using GameCore;
using GameUnity;
using Interactions;
using UnityEngine;

/// <summary>Pressing the button plays a cutscene, then gives the player control back (a door that opens onto a scene, a note that tells a story).</summary>
public class CutsceneAuthoring : InteractableAuthoring {
  [Header("Cutscene")]
  [Tooltip("Must match an id in the EngineCutsceneBridge's library, e.g. \"intro\".")]
  public string cutsceneId;

  protected override InteractionAction BuildAction () {
    return InteractionAction.Cutscene(cutsceneId);
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(string.IsNullOrEmpty(cutsceneId)) return;
    var bridge = FindAnyObjectByType<EngineCutsceneBridge>();
    if(bridge == null)
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but there is no EngineCutsceneBridge in the scene.", this);
    else if(!bridge.Has(cutsceneId))
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but the EngineCutsceneBridge's library has no asset with that id.", this);
  }
}
