using System.Collections.Generic;
using System.Linq;
using GameModel;
using GameUnity;
using MapsUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey3D > Build Den Scenes
/// Copies DireWolfCave once per den (Assets/Scenes/Dens/Den_A01..A24), strips the Dire Wolf gameplay,
/// and links each one to its den in OpenWorld with an Enter trigger and an Exit trigger.
/// Safe to run again: an existing den scene or entrance is never overwritten, so reshaped caves survive.
/// To remake one, delete its scene file and run this again.
/// </summary>
public static class DenSceneBuilder {
  const string Template = "Assets/Scenes/DireWolfCave.unity";
  const string Folder = "Assets/Scenes/Dens";
  const string WorldPath = "Assets/Scenes/OpenWorld.unity";
  const string BootPath = "Assets/Scenes/Bootstrap.unity";
  const string RootName = "DenEntrances";
  const float ReturnDistance = 8f;   // where you come out, in front of the den, clear of its trigger

  static string SceneName (int n) { return "Den_A" + n.ToString("00"); }
  static string ScenePath (int n) { return Folder + "/" + SceneName(n) + ".unity"; }
  static SceneId Id (int n) { return (SceneId)System.Enum.Parse(typeof(SceneId), "DenA" + n.ToString("00")); }
  static SpawnId Return (int n) { return (SpawnId)System.Enum.Parse(typeof(SpawnId), "FromDenA" + n.ToString("00")); }

  // [MenuItem("Tools/Journey3D/Build Den Scenes")]
  public static void Build () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Template) == null) { Debug.LogError("Den Scenes: missing " + Template); return; }
    if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Scenes", "Dens");

    var dens = WorldSites.All.Where(s => s.Kind == WorldSites.SiteKind.Den).ToList();
    int made = 0;
    foreach (var site in dens) {
      int n = Number(site);
      if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(n)) != null) continue;
      if (!AssetDatabase.CopyAsset(Template, ScenePath(n))) { Debug.LogError("Den Scenes: could not copy to " + ScenePath(n)); return; }
      Prepare(n);
      made++;
    }

    AddToBuildSettings(dens);
    AddToLoader(dens);
    AddEntrances(dens);
    AssetDatabase.SaveAssets();
    Debug.Log("Den Scenes: " + made + " new scenes, " + dens.Count + " dens wired.");
  }

  static int Number (WorldSites.Site site) { return int.Parse(site.Id.Substring("den_a".Length)); }

  // ------------------------------------------------------------------ one den scene

  static void Prepare (int n) {
    var scene = EditorSceneManager.OpenScene(ScenePath(n), OpenSceneMode.Single);

    // Dire Wolf gameplay and the old switched-off scenery. Rock, floor, arches, dressing and lights stay.
    Strip<DenStepSwitch>(scene);          // gates and fights, wolves included
    Strip<DenPuzzleController>(scene);    // braziers and stones
    Strip<SpawnerAuthoring>(scene);
    Strip<PickAuthoring>(scene);          // Dad's axe
    var names = new[] { "AxeRest", "Chests", "Enviroement", "CenterRoom1" };
    foreach (var t in All<Transform>(scene).Where(t => names.Contains(t.name)).ToList())
      if (t != null) Object.DestroyImmediate(t.gameObject);

    var cave = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "DireWolfDen");
    if (cave != null) cave.name = SceneName(n);

    var exit = All<SceneTransitionTrigger>(scene).FirstOrDefault();
    if (exit != null) {
      exit.name = "Exit";
      Set(exit, "kind", (int)TransitionKind.Exit);
    } else Debug.LogError("Den Scenes: " + SceneName(n) + " has no way out.");

    var arrive = All<SpawnPoint>(scene).FirstOrDefault();
    if (arrive != null) {
      arrive.name = "Entrance";
      Set(arrive, "id", (int)SpawnId.CavernEntrance);
    } else Debug.LogError("Den Scenes: " + SceneName(n) + " has no arrival point.");

    var area = All<MapAreaAuthoring>(scene).FirstOrDefault();
    if (area != null) Set(area, "scene", (int)Id(n));

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
  }

  static List<T> All<T> (Scene scene) where T : Component {
    return scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToList();
  }

  static void Strip<T> (Scene scene) where T : Component {
    foreach (var c in All<T>(scene))
      if (c != null) Object.DestroyImmediate(c.gameObject);
  }

  static void Set (Object target, string field, int value) {
    var so = new SerializedObject(target);
    so.FindProperty(field).intValue = value;
    so.ApplyModifiedPropertiesWithoutUndo();
  }

  // ------------------------------------------------------------------ build settings and loader

  static void AddToBuildSettings (List<WorldSites.Site> dens) {
    var list = EditorBuildSettings.scenes.ToList();
    foreach (var site in dens) {
      string path = ScenePath(Number(site));
      if (!list.Any(s => s.path == path)) list.Add(new EditorBuildSettingsScene(path, true));
    }
    EditorBuildSettings.scenes = list.ToArray();
  }

  static void AddToLoader (List<WorldSites.Site> dens) {
    var scene = EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Single);
    var loader = All<UnitySceneLoader>(scene).FirstOrDefault();
    if (loader == null) { Debug.LogError("Den Scenes: Bootstrap has no UnitySceneLoader."); return; }

    var so = new SerializedObject(loader);
    var rows = so.FindProperty("scenes");
    foreach (var site in dens) {
      int n = Number(site), at = 0;
      while (at < rows.arraySize && rows.GetArrayElementAtIndex(at).FindPropertyRelative("id").intValue != (int)Id(n)) at++;
      if (at == rows.arraySize) rows.arraySize++;
      var row = rows.GetArrayElementAtIndex(at);
      row.FindPropertyRelative("id").intValue = (int)Id(n);
      row.FindPropertyRelative("sceneName").stringValue = SceneName(n);
      row.FindPropertyRelative("kind").intValue = (int)SceneKind.Dungeon;
    }
    so.ApplyModifiedPropertiesWithoutUndo();
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
  }

  // ------------------------------------------------------------------ OpenWorld

  static void AddEntrances (List<WorldSites.Site> dens) {
    var scene = EditorSceneManager.OpenScene(WorldPath, OpenSceneMode.Single);
    var all = All<Transform>(scene);
    var rootObject = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
    var root = rootObject != null ? rootObject.transform : new GameObject(RootName).transform;

    foreach (var site in dens) {
      int n = Number(site);
      if (root.Find(site.Name) != null) continue;

      // The built den if there is one, otherwise the quest trigger on the map.
      var spot = all.FirstOrDefault(t => t.name == site.Name) ?? all.FirstOrDefault(t => t.name == "Den_" + site.Name);
      if (spot == null) { Debug.LogError("Den Scenes: " + site.Name + " is not in OpenWorld. Run Build Roads And Triggers first."); continue; }

      var den = new GameObject(site.Name).transform;
      den.SetParent(root, false);
      den.position = spot.position;

      var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
      pad.name = "Enter " + SceneName(n);
      pad.transform.SetParent(den, false);
      pad.transform.localPosition = new Vector3(0f, 0.08f, 0f);
      pad.transform.localScale = new Vector3(3f, 0.1f, 3f);
      var box = pad.GetComponent<BoxCollider>();
      box.isTrigger = true;
      box.size = new Vector3(1f, 30f, 1f);
      var enter = pad.AddComponent<SceneTransitionTrigger>();
      Set(enter, "kind", (int)TransitionKind.Enter);
      Set(enter, "target", (int)Id(n));
      Set(enter, "targetSpawn", (int)SpawnId.CavernEntrance);
      Set(enter, "returnSpawn", (int)Return(n));

      var back = new GameObject("Spawn " + Return(n)).AddComponent<SpawnPoint>();
      back.id = Return(n);
      back.transform.SetParent(den, false);
      var way = TowardsRoad(site);
      back.transform.localPosition = way * ReturnDistance + Vector3.up * 0.1f;
      back.transform.rotation = Quaternion.LookRotation(way);
    }

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
  }

  static Vector3 TowardsRoad (WorldSites.Site site) {
    var at = new Vector2(site.X, site.Y);
    var best = at + new Vector2(0f, 1f);
    float nearest = float.MaxValue;
    foreach (var road in WorldSites.Roads)
      for (int i = 0; i + 3 < road.Length; i += 2) {
        var a = new Vector2(road[i], road[i + 1]);
        var b = new Vector2(road[i + 2], road[i + 3]);
        var p = a + (b - a) * Mathf.Clamp01(Vector2.Dot(at - a, b - a) / (b - a).sqrMagnitude);
        float d = Vector2.Distance(at, p);
        if (d < nearest) { nearest = d; best = p; }
      }
    var way = best - at;
    if (way.sqrMagnitude < 0.25f) way = new Vector2(1f, -1f);
    way.Normalize();
    return new Vector3(way.x, 0f, -way.y);   // map pixels go down, world z goes up
  }
}
