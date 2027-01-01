using System.Collections.Generic;
using GameModel;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Raises a mountain range along the border drawn on OpenWorld_map.png, with an invisible wall in front of it.
/// Safe to run again: it replaces the "BorderMountains" object it made last time.
/// </summary>
public static class BorderMountainsBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "BorderMountains";
  const string Rocks = "Assets/PolygonDarkFantasy/Prefabs/Environment/SM_Env_Rock_Cliff_0";

  // The line of small triangles, north-west to south-east, as x,y pixels on the map. Edit to bend the range.
  static readonly float[] Line = {
    48,112, 30,150, 8,190, 2,265, 8,340, 14,385, 35,430, 55,480, 78,520, 100,555, 130,610, 150,665, 165,700,
    158,760, 148,800, 143,845, 200,848, 260,850, 305,858, 350,880, 400,908, 440,935, 500,962, 560,977,
    640,974, 700,970, 760,978, 830,998, 890,1014, 940,1022 };

  // [MenuItem("Tools/Journey3D/Build Border Mountains")]
  public static void Build() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Border Mountains: OpenWorld has no MapAreaAuthoring."); return; }
    var so = new SerializedObject(area);
    Vector2 size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

    Vector3 World(float px, float py) => centre + new Vector3(
      (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

    var points = new List<Vector3>();
    for (int i = 0; i + 1 < Line.Length; i += 2) points.Add(World(Line[i], Line[i + 1]));
    var west = WorldSites.Roads[1];   // west gate - Skojoldborg
    Vector3 gate = World(west[0], west[1]);

    var old = GameObject.Find(RootName);
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject(RootName).transform;
    Random.InitState(1022);   // same range every run

    Wall(root, Outward(points, 6f, centre));
    Row(root, Outward(points, 14f, centre), 9f, 15f, 12f, 18f, gate);    // foothills
    Row(root, Outward(points, 30f, centre), 15f, 28f, 26f, 40f, gate);   // peaks

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log($"Built the border range: {root.childCount} pieces.", root);
  }

  // The line pushed 'distance' metres away from the middle of the map.
  static List<Vector3> Outward(List<Vector3> line, float distance, Vector3 centre) {
    var result = new List<Vector3>();
    for (int i = 0; i < line.Count; i++) {
      Vector3 along = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)];
      Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
      if (Vector3.Dot(side, line[i] - centre) < 0f) side = -side;
      result.Add(line[i] + side * distance);
    }
    return result;
  }

  static void Wall(Transform root, List<Vector3> line) {
    for (int i = 0; i + 1 < line.Count; i++) {
      Vector3 along = line[i + 1] - line[i];
      var go = new GameObject("Wall_" + i);
      go.transform.SetParent(root, false);
      go.transform.SetPositionAndRotation((line[i] + line[i + 1]) * 0.5f, Quaternion.LookRotation(along));
      var box = go.AddComponent<BoxCollider>();
      box.center = new Vector3(0f, 10f, 0f);
      box.size = new Vector3(1f, 20f, along.magnitude + 2f);
    }
  }

  static void Row(Transform root, List<Vector3> line, float spacing, float width, float low, float high, Vector3 gate) {
    float next = 0f;
    for (int i = 0; i + 1 < line.Count; i++) {
      float length = Vector3.Distance(line[i], line[i + 1]);
      for (; next < length; next += spacing) {
        Vector3 at = Vector3.Lerp(line[i], line[i + 1], next / length);
        if (!InPass(at, gate)) Rock(root, at, width * Random.Range(0.85f, 1.2f), Random.Range(low, high));
      }
      next -= length;
    }
  }

  // Leaves a pass where the west road leaves the map. The wall still closes it.
  static bool InPass(Vector3 at, Vector3 gate) => Mathf.Abs(at.z - gate.z) < 12f;

  // Stretches a cliff to the wanted footprint and height and sinks its base a little, whatever its pivot is.
  static void Rock(Transform root, Vector3 at, float width, float height) {
    string path = Rocks + Random.Range(1, 7) + ".prefab";
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null) { Debug.LogWarning("Border Mountains: missing " + path); return; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
    go.transform.rotation = Quaternion.identity;
    var s = Measure(go).size;
    var scale = go.transform.localScale;
    go.transform.localScale = new Vector3(scale.x * width / Mathf.Max(s.x, 0.1f),
      scale.y * height / Mathf.Max(s.y, 0.1f), scale.z * width / Mathf.Max(s.z, 0.1f));
    go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    var b = Measure(go);
    go.transform.position += new Vector3(at.x - b.center.x, at.y - 1f - b.min.y, at.z - b.center.z);
    go.isStatic = true;
  }

  static Bounds Measure(GameObject go) {
    var renderers = go.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
    var b = renderers[0].bounds;
    foreach (var r in renderers) b.Encapsulate(r.bounds);
    return b;
  }
}
