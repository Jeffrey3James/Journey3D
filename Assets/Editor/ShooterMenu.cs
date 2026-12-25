using GameUnity;
using GameUnity.Shooter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > Journey3D: attach the shooter module to the open scene.</summary>
public static class ShooterMenu {
  [MenuItem("Tools/Journey3D/Add shooter module")]
  static void AddModule () { Add(false); }

  [MenuItem("Tools/Journey3D/Add shooter module + test targets")]
  static void AddWithSandbox () { Add(true); }

  static void Add (bool sandbox) {
#if UNITY_2023_1_OR_NEWER
    var player = Object.FindFirstObjectByType<PlayerController3D>(FindObjectsInactive.Include);
#else
    var player = Object.FindObjectOfType<PlayerController3D>(true);
#endif
    if (player == null) {
      Debug.LogError("No PlayerController3D in the open scene.");
      return;
    }
    if (player.GetComponent<ShooterController>() == null) Undo.AddComponent<ShooterController>(player.gameObject);
    if (sandbox && player.GetComponent<ShooterSandbox>() == null) Undo.AddComponent<ShooterSandbox>(player.gameObject);
    EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    Selection.activeGameObject = player.gameObject;
    Debug.Log("Shooter module added. Left mouse attack/draw/fire, right mouse aim, V view, R reload, G next weapon.");
  }

  [MenuItem("Tools/Journey3D/Add head hitbox to selection")]
  static void AddHeads () {
    foreach (var go in Selection.gameObjects) {
      if (go.GetComponent<DamageableBehaviour>() == null || go.GetComponentInChildren<Hitbox>() != null) continue;
      var box = Hitbox.AddHead(go);
      Undo.RegisterCreatedObjectUndo(box.gameObject, "Add head hitbox");
      EditorSceneManager.MarkSceneDirty(go.scene);
    }
  }
}
