using GameCore;
using GameUnity;
using Interactions;
using UnityEngine;

/// <summary>Pressing the button plays a cutscene, then gives the player control back (a door that opens onto a scene, a note that tells a story).</summary>
public class CutsceneAuthoring : InteractableAuthoring {
  [Header("Cutscene")]
  [Tooltip("Must match an id your cutscene bridge knows, e.g. \"intro\".")]
  public string cutsceneId;

  protected override InteractionAction BuildAction () {
    return InteractionAction.Cutscene(cutsceneId);
  }

  protected override void Validate ( GameEngine e ) {
    base.Validate(e);
    if(string.IsNullOrEmpty(cutsceneId)) return;
    ICutsceneLibrary bridge = null;
    foreach(var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
      if(behaviour is ICutsceneLibrary library && behaviour.enabled) { bridge = library; break; }
    if(bridge == null)
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but there is no cutscene bridge in the scene.", this);
    else if(!bridge.Has(cutsceneId))
      Debug.LogError($"'{name}' plays cutscene '{cutsceneId}', but the cutscene bridge has nothing with that id.", this);
  }
}
