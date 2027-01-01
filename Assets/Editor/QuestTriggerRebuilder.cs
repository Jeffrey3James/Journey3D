using System.Collections.Generic;
using System.Linq;
using GameModel;
using GameUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey3D > Rebuild Quest Triggers. Removes the story's Reach triggers from OpenWorld, including the
/// duplicates, then adds one per place, positioned from where that town stands NOW. Run it again after moving a town
/// or after any builder menu that recreates triggers.
/// </summary>
public static class QuestTriggerRebuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "QuestTriggers";

  sealed class Spot {
    public string Key, Anchor;
    public Vector3 Offset;
    public float Size;
    public Spot(string key, string anchor, float x, float z, float size) { Key = key; Anchor = anchor; Offset = new Vector3(x, 0f, z); Size = size; }
  }

  // Anchor is a hierarchy path, or the name of a single object. Offset is in world metres (+z is north).
  static readonly Spot[] Spots = {
    // Towns
    new Spot("ravnholm_castle", "Towns/City_Ravnholm Castle", 0, 0, 24),
    new Spot("ironroth", "Towns/City_Ironroth", 0, 0, 24),
    new Spot("ironfjord", "Towns/City_Ironfjord", 0, 0, 24),
    new Spot("wolfmoor", "Towns/Wolfmoor", 0, 0, 24),   // the prison is built here too
    new Spot("thornwatch", "Towns/City_Thornwatch", 0, 0, 24),
    new Spot("ice_outpost", "Towns/City_Ice Outpost", 0, 0, 24),
    new Spot("fjordgate", "Towns/Fjordgate", 0, 0, 24),
    new Spot("skojoldborg_hall", "Skojolfbord Hall/City_Skojoldborg Hall", 0, 0, 24),
    new Spot("stormfang_city", "Towns/City_Stormfang", 0, 0, 24),
    new Spot("hrafsnby_village", "Towns/City_Hrafnsby", 0, 0, 24),

    // Liberate Hrafsnby Village: home, Jedburg, the passage in his hovel, the camp outside the village
    new Spot("abraham_home", "RoomCenter/ToHome", 0, 0, 8),
    new Spot("jedburg_hovel", "While sk_jedburg_spar", 0, 0, 10),
    new Spot("skojoldborg_passage", "While sk_jedburg_spar", 6, 6, 4),
    new Spot("hrafsnby_camp", "Towns/City_Hrafnsby", 0, 55, 10),

    // Reign of Glory: sit on the pads you actually step on
    new Spot("stormfang_armory", "Pad_ReachArmory", 0, 0, 6),
    new Spot("stormfang_mechanism_room", "Pad_FindMechanism", 0, 0, 6),

    // A Town in Flames
    new Spot("burning_town", "Towns/City_Winthorpe Valley", -27, -27, 10),
    new Spot("burn_site_mill", "Towns/City_Winthorpe Valley", -27, 27, 10),
    new Spot("burn_site_granary", "Towns/City_Winthorpe Valley", 27, 27, 10),
    new Spot("burn_site_tannery", "Towns/City_Winthorpe Valley", 27, -27, 10),
    new Spot("maddrick_manor", "Towns/City_Winthorpe Valley", -27, -27, 10),
    new Spot("maddrick_summoning_room", "Towns/City_Winthorpe Valley", 27, -27, 6),
  };

  // The Winthorpe model has its own correctly placed triggers (objects named "Reach <key>").
  // Only the stray copies of these are removed.
  static readonly string[] BuiltIntoTown = {
    "winthorpe_valley_gate", "winthorpe_market_row", "winthorpe_schoolhouse",
    "winthorpe_shelter", "winthorpe_watch_post", "winthorpe_quarters",
  };

  [MenuItem("Tools/Journey3D/Rebuild Quest Triggers")]
  public static void Rebuild() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();

    // Find every anchor first. A missing one keeps its old triggers, so no step is left without a trigger.
    var found = new Dictionary<Spot, Vector3>();
    var missing = new List<string>();
    foreach (var spot in Spots) {
      var matches = all.Where(t => spot.Anchor.Contains("/") ? PathOf(t) == spot.Anchor : t.name == spot.Anchor).ToList();
      if (matches.Count == 1) found[spot] = matches[0].position + spot.Offset;
      else missing.Add(spot.Key + " (needs one '" + spot.Anchor + "', found " + matches.Count + ")");
    }

    var managed = new HashSet<string>(found.Keys.Select(s => s.Key));
    var native = new HashSet<string>(all.Select(t => t.name));
    foreach (var key in BuiltIntoTown)
      if (native.Contains("Reach " + key)) managed.Add(key);

    int removed = 0;
    var emptied = new List<GameObject>();
    foreach (var emit in all.SelectMany(t => t.GetComponents<QuestEventEmitter>()).ToList()) {
      if (emit.eventType != ConditionTypes.Reach || !managed.Contains(emit.eventKey)) continue;
      var go = emit.gameObject;
      if (go.name == "Reach " + emit.eventKey) continue;   // the town model's own trigger
      Object.DestroyImmediate(emit);
      foreach (var box in go.GetComponents<BoxCollider>())
        if (box.isTrigger && go.GetComponent<HoldZone>() == null) Object.DestroyImmediate(box);
      emptied.Add(go);
      removed++;
    }

    // Delete only objects that were nothing but a trigger. Town objects and prefab parts stay.
    foreach (var go in emptied)
      if (go != null && go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1
          && !PrefabUtility.IsPartOfPrefabInstance(go))
        Object.DestroyImmediate(go);

    var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject(RootName).transform;
    SceneManager.MoveGameObjectToScene(root.gameObject, scene);

    foreach (var pair in found) {
      var spot = pair.Key;
      var go = new GameObject("Trigger " + spot.Key);
      go.transform.SetParent(root, false);
      go.transform.position = pair.Value;
      var box = go.AddComponent<BoxCollider>();
      box.isTrigger = true;
      box.center = new Vector3(0f, 2f, 0f);
      box.size = new Vector3(spot.Size, 6f, spot.Size);
      var emit = go.AddComponent<QuestEventEmitter>();
      emit.eventType = ConditionTypes.Reach;
      emit.eventKey = spot.Key;
      emit.emitOnTrigger = true;
      emit.onlyForTag = "Player";
      emit.once = false;
    }

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log("[Quest Triggers] Removed " + removed + ", added " + found.Count + ".", root);
    if (missing.Count > 0) Debug.LogWarning("[Quest Triggers] Left as they were: " + string.Join("; ", missing));
  }

  static string PathOf(Transform t) { return t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name; }
}
