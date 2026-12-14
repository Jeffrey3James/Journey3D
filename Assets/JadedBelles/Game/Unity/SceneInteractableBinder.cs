using System.Collections.Generic;
using GameCore;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneInteractableBinder {
  /// <summary>Registers every authoring component in every loaded scene. Ids already registered are skipped. Returns the ids it added.</summary>
  public static List<string> RegisterAll ( GameEngine e ) {
    return Register(e, null);
  }

  /// <summary>Registers only the authoring components that live in one scene (what the SceneSystem bridge calls after a zone loads).</summary>
  public static List<string> RegisterScene ( GameEngine e, Scene scene ) {
    return Register(e, scene);
  }

  static List<string> Register ( GameEngine e, Scene? only ) {
    var added = new List<string>();
    foreach(var a in Object.FindObjectsByType<InteractableAuthoring>(FindObjectsSortMode.None)) {
      if(only.HasValue && a.gameObject.scene != only.Value) continue;
      if(string.IsNullOrEmpty(a.id)) {
        Debug.LogWarning($"Interactable on '{a.name}' has no id", a);
        continue;
      }
      if(e.Interactions.Get(a.id) != null) {
        Debug.LogWarning($"Interactable id '{a.id}' on '{a.name}' is already registered (two objects share this id, or its scene was registered twice). Skipping it.", a);
        continue;
      }
      var it = a.Register(e);   // validates its own settings against the engine and logs what's wrong
      if(it != null) added.Add(it.Id);
    }
    return added;
  }
}
