using GameModel;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the Ice Outpost on the snowy island north of Thornwatch. Run Build Open World first (terrain and causeway).
/// Safe to run again: it replaces the "Region_IceOutpost" object it made last time.
/// </summary>
public static class IceOutpostBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "Region_IceOutpost";
  const float Radius = 24f;

  // [MenuItem("Tools/Journey3D/Build Ice Outpost")]
  public static void Build() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Ice Outpost: OpenWorld has no MapAreaAuthoring."); return; }
    var so = new SerializedObject(area);
    Vector2 size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
    Vector3 World(float px, float py) => centre + new Vector3(
      (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

    var old = GameObject.Find(RootName);
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject(RootName).transform;

    Vector3 at = World(582, 231), road = World(515, 280) - at;
    float gate = Mathf.Atan2(road.x, road.z) * Mathf.Rad2Deg;   // the gate faces the causeway
    Vector3 Around(float degrees, float radius) => at + Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * radius;

    var ice = Mat("IceWall", new Color(0.62f, 0.82f, 0.93f), 0.85f);
    var deep = Mat("IceDeep", new Color(0.32f, 0.55f, 0.75f), 0.9f);

    GameObject Block(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material material) {
      var go = GameObject.CreatePrimitive(type);
      go.name = name;
      go.transform.SetParent(root, false);
      go.transform.SetPositionAndRotation(pos, rot);
      go.transform.localScale = scale;
      go.GetComponent<Renderer>().sharedMaterial = material;
      go.isStatic = true;
      return go;
    }

    // Wall segments every 10 degrees. The gap at the gate is about 10 m.
    for (int a = 0; a < 360; a += 10) {
      float turn = gate + a;
      if (a < 20 || a > 340) continue;
      float h = a % 20 == 0 ? 5f : 4.2f;   // uneven top edge
      Block(PrimitiveType.Cube, "IceWall", Around(turn, Radius) + Vector3.up * (h * 0.5f),
        new Vector3(4.4f, h, 1.6f), Quaternion.Euler(0f, turn, 0f), ice);
    }

    // Two gate pillars and four watch spires, each with a tilted cap.
    foreach (float a in new[] { -18f, 18f, 60f, 130f, 230f, 300f }) {
      Vector3 p = Around(gate + a, Radius);
      Block(PrimitiveType.Cylinder, "Spire", p + Vector3.up * 4f, new Vector3(3f, 4f, 3f), Quaternion.identity, deep);
      Block(PrimitiveType.Cube, "SpireCap", p + Vector3.up * 8.6f, new Vector3(1.8f, 2.6f, 1.8f), Quaternion.Euler(12f, a, 45f), ice);
    }

    // Ice shards outside the wall, clear of the gate approach.
    var rng = new System.Random(24);
    for (int a = 30; a <= 330; a += 15) {
      float h = 1f + (float)rng.NextDouble() * 2.5f;
      Block(PrimitiveType.Cube, "IceShard", Around(gate + a, Radius + 2.5f) + Vector3.up * (h * 0.4f),
        new Vector3(0.7f, h, 0.7f), Quaternion.Euler(rng.Next(-20, 21), rng.Next(360), rng.Next(-20, 21)), deep);
    }

    // Buildings and camp, reusing the prefabs the Thornwatch outpost uses.
    Place(root, "BarracksE", Around(gate + 180f, 13f), gate);
    Place(root, "Smithy", Around(gate + 100f, 14f), gate - 80f);
    Place(root, "Stable", Around(gate - 100f, 14f), gate + 80f);
    Place(root, "SM_Prop_Campfire_Setup_01", at, 0f);
    Place(root, "SM_Prop_Torch_01", Around(gate - 12f, Radius + 2f), gate);
    Place(root, "SM_Prop_Torch_01", Around(gate + 12f, Radius + 2f), gate);
    for (int i = 0; i < 6; i++)
      Place(root, i % 2 == 0 ? "SM_Prop_Crate_01" : "SM_Prop_Barrel_01", Around(gate + 140f + i * 6f, 18f), i * 53f);

    var snow = Load("FX_Snow_01");
    if (snow != null) ((GameObject)PrefabUtility.InstantiatePrefab(snow, root)).transform.position = at + Vector3.up * 10f;

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log("Built Ice Outpost.", root);
  }

  static Material Mat(string name, Color colour, float smoothness) {
    const string folder = "Assets/Journey3D/World";
    string path = folder + "/" + name + ".mat";
    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (material != null) return material;
    material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
    material.SetFloat("_Smoothness", smoothness);
    AssetDatabase.CreateAsset(material, path);
    return material;
  }

  static GameObject Load(string name) {
    foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab")) {
      var path = AssetDatabase.GUIDToAssetPath(guid);
      if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
    Debug.LogWarning("Ice Outpost: missing prefab " + name);
    return null;
  }

  // Centres the prefab's footprint on 'at' and sits it on the ground, whatever its pivot is.
  static void Place(Transform parent, string name, Vector3 at, float yaw) {
    var prefab = Load(name);
    if (prefab == null) return;
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
    var renderers = go.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return;
    var b = renderers[0].bounds;
    foreach (var r in renderers) b.Encapsulate(r.bounds);
    go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
  }
}
