using System.Collections.Generic;
using GameModel;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the north-central chunk of OpenWorld: Thornwatch Outpost, dens A-05, A-06 and A-08, and the forest around them.
/// Positions come from GameModel.WorldSites. Roads and triggers still come from Build Roads And Triggers.
/// Safe to run again: it replaces the "Region_Thornwatch" object it made last time.
/// </summary>
public static class ThornwatchRegionBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "Region_Thornwatch";
  const string Trees = "Assets/Synty/PolygonPrototype/Prefabs/Generic/";
  const float WallRadius = 24f;

  static Vector3 centre;
  static Vector2 size;

  // [MenuItem("Tools/Journey3D/Build Thornwatch Region")]
  public static void Build() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Thornwatch: OpenWorld has no MapAreaAuthoring."); return; }
    var so = new SerializedObject(area);
    size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

    var old = GameObject.Find(RootName);
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject(RootName).transform;
    Random.InitState(567398);   // same layout every run

    var town = Site("thornwatch");
    var dens = new[] { Site("den_a05"), Site("den_a06"), Site("den_a08") };

    Outpost(Child(root, "Outpost"), town);
    for (int i = 0; i < dens.Length; i++) Den(Child(root, new[] { "Den_A-05", "Den_A-06", "Den_A-08" }[i]), dens[i]);
    Forest(Child(root, "Forest"), town, dens);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log($"Built Thornwatch region: {root.GetComponentsInChildren<Renderer>().Length} renderers.", root);
  }

  static Vector3 World(float px, float py) => centre + new Vector3(
    (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

  static Vector3 Site(string id) {
    foreach (var s in WorldSites.All) if (s.Id == id) return World(s.X, s.Y);
    throw new System.InvalidOperationException("No world site " + id);
  }

  static Transform Child(Transform parent, string name) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  // Places a prefab so the middle of its footprint is at 'at' and its lowest point is on the ground,
  // whatever its pivot is.
  static void Place(Transform parent, string path, Vector3 at, float yaw, float scale = 1f) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null) { Debug.LogWarning("Thornwatch: missing " + path); return; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
    go.transform.localScale *= scale;
    var renderers = go.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return;
    var b = renderers[0].bounds;
    foreach (var r in renderers) b.Encapsulate(r.bounds);
    go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
  }

  static string Find(string name) {
    foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab")) {
      var path = AssetDatabase.GUIDToAssetPath(guid);
      if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return path;
    }
    return name;
  }

  static Vector3 Around(Vector3 middle, float degrees, float radius) =>
    middle + Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * radius;

  static void Outpost(Transform root, Vector3 town) {
    // The gate faces the point where the Thornwatch road arrives.
    Vector3 toRoad = World(495, 428) - town;
    float gate = Mathf.Atan2(toRoad.x, toRoad.z) * Mathf.Rad2Deg;

    var wood = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.33f, 0.22f, 0.13f) };
    const string woodPath = "Assets/Journey3D/World/ThornwatchWood.mat";
    if (!AssetDatabase.IsValidFolder("Assets/Journey3D/World")) AssetDatabase.CreateFolder("Assets/Journey3D", "World");
    var saved = AssetDatabase.LoadAssetAtPath<Material>(woodPath);
    if (saved == null) AssetDatabase.CreateAsset(wood, woodPath);
    else { Object.DestroyImmediate(wood); wood = saved; }

    // Palisade: one stake every 2 degrees (about 0.84 m), leaving a gate about 10 m wide.
    for (int a = 0; a < 360; a += 2) {
      if (Mathf.Abs(Mathf.DeltaAngle(a, gate)) < 12f) continue;
      var stake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      stake.name = "Stake";
      stake.transform.SetParent(root, false);
      float h = Random.Range(1.8f, 2.1f);   // cylinder is 2 units tall, so this is half height
      stake.transform.position = Around(town, a, WallRadius) + Vector3.up * h;
      stake.transform.localScale = new Vector3(0.9f, h, 0.9f);
      stake.GetComponent<Renderer>().sharedMaterial = wood;
      stake.isStatic = true;
    }

    Place(root, Find("TowerNW"), Around(town, gate - 20f, WallRadius - 3f), gate);
    Place(root, Find("TowerNE"), Around(town, gate + 20f, WallRadius - 3f), gate);
    Place(root, Find("BarracksE"), Around(town, gate + 180f, 14f), gate);
    Place(root, Find("Smithy"), Around(town, gate + 100f, 14f), gate - 80f);
    Place(root, Find("Stable"), Around(town, gate - 100f, 14f), gate + 80f);

    Place(root, Find("SM_Prop_Campfire_Setup_01"), Around(town, gate + 180f, 5f), 0f);
    Place(root, Find("SM_Prop_Torch_01"), Around(town, gate - 13f, WallRadius + 1f), gate);
    Place(root, Find("SM_Prop_Torch_01"), Around(town, gate + 13f, WallRadius + 1f), gate);
    for (int i = 0; i < 6; i++)
      Place(root, Find(i % 2 == 0 ? "SM_Prop_Crate_01" : "SM_Prop_Barrel_01"),
        Around(town, gate + 140f + i * 5f, 8f), Random.Range(0f, 360f));
  }

  // A horseshoe of rock open toward the south, with dead trees at its shoulders.
  static void Den(Transform root, Vector3 at) {
    for (int a = -108; a <= 108; a += 36)
      Place(root, Find(a % 72 == 0 ? "SM_Env_Rock_01" : "SM_Env_Rock_02"),
        Around(at, a, 7f), Random.Range(0f, 360f), Random.Range(1.2f, 1.8f));
    Place(root, Trees + "SM_Generic_TreeDead_01.prefab", Around(at, 130f, 8f), 0f, 1.2f);
    Place(root, Trees + "SM_Generic_TreeDead_01.prefab", Around(at, -130f, 8f), 90f, 1.2f);
  }

  static void Forest(Transform root, Vector3 town, Vector3[] dens) {
    Vector3 min = World(440, 440), max = World(680, 332);
    const float step = 6f;
    string[] kinds = { "SM_Generic_Tree_01", "SM_Generic_Tree_03", "SM_Generic_Tree_04" };

    for (float x = min.x; x <= max.x; x += step)
      for (float z = min.z; z <= max.z; z += step) {
        var p = new Vector3(x + Random.Range(-2f, 2f), centre.y, z + Random.Range(-2f, 2f));
        if (Vector3.Distance(p, town) < WallRadius + 6f || NearRoad(p, 8f)) continue;
        bool nearDen = false;
        foreach (var den in dens)
          if (Vector3.Distance(p, den) < 11f || (Mathf.Abs(p.x - den.x) < 4f && p.z < den.z && den.z - p.z < 18f)) nearDen = true;
        if (nearDen) continue;
        Place(root, Trees + kinds[Random.Range(0, kinds.Length)] + ".prefab", p, Random.Range(0f, 360f), Random.Range(0.85f, 1.25f));
      }
  }

  // The roads builder curves these lines a little, so the margin is wider than the road.
  static bool NearRoad(Vector3 p, float margin) {
    foreach (var line in WorldSites.Roads)
      for (int i = 0; i + 3 < line.Length; i += 2) {
        Vector3 a = World(line[i], line[i + 1]), b = World(line[i + 2], line[i + 3]);
        float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        if (Vector3.Distance(p, a + (b - a) * t) < margin) return true;
      }
    return false;
  }
}
