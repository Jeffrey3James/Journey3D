using System.Collections.Generic;
using System.Linq;
using GameUnity;
using GameModel;
using Game.Spawning;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey To The End > Build North (Thornwatch)
/// Fills the north of OpenWorld: the Thornwatch outpost, the road up to it, and wolf dens A-05 and A-08.
/// Positions come from GameModel.WorldSites (map pixels), so they match the map art.
/// Safe to run again: it replaces its own North_Thornwatch object. Hand edits inside that object are lost on a rebuild.
/// </summary>
public static class ThornwatchBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "North_Thornwatch";
  const string CampPrefab = "Assets/Journey3D/Towns/Prefabs/Town_10_Pinewatch.prefab";
  const string Art = "Assets/PolygonDarkFantasy/Prefabs/";
  const string Wolves = "Assets/Journey3D/Prefabs/";
  const string RoadMat = "Assets/Journey3D/Materials/ThornwatchRoad.mat";
  const float DenRadius = 9f;

  static Transform root;
  static System.Random rng;
  static List<string> missing;

  // [MenuItem("Tools/Journey To The End/Build North (Thornwatch)")]
  public static void Build () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Thornwatch: OpenWorld has no MapAreaAuthoring, so map sites cannot be placed."); return; }
    var so = new SerializedObject(area);
    Vector2 size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
    centre.y = 0f;

    Vector3 Site (string id) {
      var s = WorldSites.All.First(w => w.Id == id);
      return centre + new Vector3((s.X / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - s.Y / WorldSites.MapPixels) * size.y);
    }

    var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
    if (old != null) Object.DestroyImmediate(old);
    root = new GameObject(RootName).transform;
    rng = new System.Random(11);          // same result every build
    missing = new List<string>();

    Vector3 camp = Site("thornwatch") + new Vector3(0f, 0f, 8f);   // nudged north, clear of the existing forest
    Vector3 a05 = Site("den_a05");
    Vector3 a08 = Site("den_a08");

    BuildCamp(camp, a05, a08);
    BuildRoad(camp);
    BuildReachTrigger(Site("thornwatch"));
    BuildDen("Den A-05", a05, camp, ("DireWolf", 3, 0));
    BuildDen("Den A-08", a08, camp, ("DireWolf", 2, 0), ("DireWolf_Elite", 1, 1));

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning("Thornwatch: not found: " + string.Join(", ", missing.Distinct()));
    Debug.Log("Thornwatch and dens A-05 and A-08 built and saved.", root);
  }

  // ------------------------------------------------------------------ the outpost

  static void BuildCamp (Vector3 at, Vector3 a05, Vector3 a08) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CampPrefab);
    if (prefab == null) { missing.Add(CampPrefab); return; }
    var town = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
    town.name = "Thornwatch Outpost";
    town.transform.position = at;

    // OpenWorld has its own ground.
    var ground = town.transform.Find("Ground");
    if (ground != null) ground.gameObject.SetActive(false);

    // Keep the prefab's pines out of the two dens.
    foreach (var r in town.GetComponentsInChildren<Renderer>())
      if (r.bounds.size.x < 8f && r.bounds.size.z < 8f && (Flat(r.bounds.center, a05) < DenRadius + 3f || Flat(r.bounds.center, a08) < DenRadius + 3f))
        r.gameObject.SetActive(false);

    // Placeholder models only: no InteractableMarker, because "christian" is already used by the Stormfang towers.
    Person("Christian", "Characters/SM_Chr_Hunter_Male_01", at + new Vector3(3.5f, 0f, 2.5f));
    Person("Berber", "Characters/SM_Chr_Hunter_Female_01", at + new Vector3(-3.5f, 0f, 2.5f));
  }

  static void Person (string name, string path, Vector3 at) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + path + ".prefab");
    if (prefab == null) { missing.Add(path); return; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
    go.name = name;
    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 180f, 0f));   // facing the south gate
  }

  // From the existing gravel road up to where the outpost's own road starts.
  static void BuildRoad (Vector3 camp) {
    var line = new[] {
      new Vector3(camp.x - 5f, 0f, -1.6f), new Vector3(camp.x - 5f, 0f, 14f),
      new Vector3(camp.x - 2f, 0f, 24f), new Vector3(camp.x, 0f, camp.z - 33f),
    };

    var material = AssetDatabase.LoadAssetAtPath<Material>(RoadMat);
    if (material == null) {
      material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.36f, 0.25f, 0.17f) };
      material.SetFloat("_Smoothness", 0f);
      System.IO.Directory.CreateDirectory("Assets/Journey3D/Materials");
      AssetDatabase.CreateAsset(material, RoadMat);
    }

    var group = Group("Road", root);
    for (int i = 0; i + 1 < line.Length; i++) {
      Vector3 along = line[i + 1] - line[i];
      var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
      piece.name = "Road " + i;
      Object.DestroyImmediate(piece.GetComponent<Collider>());
      piece.transform.SetParent(group, false);
      piece.transform.position = (line[i] + line[i + 1]) * 0.5f + Vector3.up * (0.02f + i * 0.002f);
      piece.transform.rotation = Quaternion.LookRotation(along);
      piece.transform.localScale = new Vector3(4f, 0.04f, along.magnitude + 1.5f);
      piece.GetComponent<Renderer>().sharedMaterial = material;
    }
  }

  // Completes "Travel to Thornwatch". Skipped if Build Roads And Triggers already made one.
  static void BuildReachTrigger (Vector3 at) {
    if (Object.FindObjectsByType<QuestEventEmitter>(FindObjectsSortMode.None).Any(e => e.eventKey == "thornwatch")) return;
    var go = new GameObject("Reach thornwatch");
    go.transform.SetParent(root, false);
    go.transform.position = at;
    var box = go.AddComponent<BoxCollider>();
    box.isTrigger = true;
    box.center = new Vector3(0f, 2f, 0f);
    box.size = new Vector3(24f, 6f, 24f);
    var emit = go.AddComponent<QuestEventEmitter>();
    emit.eventType = ConditionTypes.Reach;
    emit.eventKey = "thornwatch";
    emit.emitOnTrigger = true;
    emit.onlyForTag = "Player";
    emit.once = false;
  }

  // ------------------------------------------------------------------ dens

  static void BuildDen (string name, Vector3 at, Vector3 faceToward, params (string prefab, int alive, int limit)[] wolves) {
    var den = Group(name, root);
    den.position = at;

    // A horseshoe of rock, open toward the outpost.
    Vector3 to = faceToward - at;
    float open = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
    for (int i = 0; i < 12; i++) {
      float deg = i * 30f;
      if (Mathf.Abs(Mathf.DeltaAngle(deg, open)) < 50f) continue;
      var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
      Place("Environment/SM_Env_Rock_Cliff_0" + (1 + rng.Next(4)), den, dir * DenRadius, deg, 5f, 3f + (float)rng.NextDouble() * 2f);
    }

    var back = Quaternion.Euler(0f, open + 180f, 0f) * Vector3.forward;
    var side = Quaternion.Euler(0f, open + 90f, 0f) * Vector3.forward;
    Place("Props/SM_Prop_Bone_Pile_01", den, back * 5f, rng.Next(360), 2.2f, 0.7f);
    Place("Props/SM_Prop_Bone_Pile_02", den, back * 3f + side * 3.5f, rng.Next(360), 1.6f, 0.5f);
    Place("Environment/SM_Env_Tree_Dead_01", den, back * 6f - side * 3f, rng.Next(360), 3f, 6f);
    Place("Environment/SM_Env_Tree_Dead_02", den, back * 4f + side * 5.5f, rng.Next(360), 3f, 5f);

    foreach (var w in wolves) {
      var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Wolves + w.prefab + ".prefab");
      if (prefab == null) { missing.Add(w.prefab); continue; }
      var go = new GameObject("Spawner " + w.prefab);
      go.transform.SetParent(den, false);
      go.transform.localPosition = Vector3.up * 0.1f;
      var s = go.AddComponent<SpawnerAuthoring>();
      s.entries = new[] { new SpawnerEntryData { prefab = prefab } };
      s.mode = SpawnMode.Refill;
      s.maxAlive = w.alive;
      s.totalLimit = w.limit;          // 0 = keeps coming back
      s.respawnDelay = 60f;
      s.radius = 4f;
      s.activationRange = 20f;         // nothing wakes while the player is in the outpost
      s.despawnRange = 45f;
      s.minPlayerDistance = 6f;
    }
  }

  // ------------------------------------------------------------------ helpers

  static float Flat (Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

  static Transform Group (string name, Transform parent) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  /// <summary>Puts a pack prefab down, stretched to the given size, standing on the ground and centred on 'at'.</summary>
  static void Place (string path, Transform parent, Vector3 at, float yaw, float width, float height) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + path + ".prefab");
    if (prefab == null) { missing.Add(path); return; }
    var holder = Group(System.IO.Path.GetFileName(path), parent);
    holder.localPosition = at;
    var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
    model.transform.localPosition = Vector3.zero;
    model.transform.localRotation = Quaternion.identity;

    var renderers = model.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return;
    var b = BoundsOf(renderers);
    if (b.size.z > b.size.x) {           // long side along x before turning, so 'yaw' means the same for every mesh
      model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
      b = BoundsOf(renderers);
    }
    float wide = width / Mathf.Max(0.01f, b.size.x);
    holder.localScale = new Vector3(wide, height / Mathf.Max(0.01f, b.size.y), wide);
    b = BoundsOf(renderers);
    model.transform.position += holder.position - new Vector3(b.center.x, b.min.y, b.center.z);
    holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
  }

  static Bounds BoundsOf (Renderer[] renderers) {
    var b = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
    return b;
  }
}
