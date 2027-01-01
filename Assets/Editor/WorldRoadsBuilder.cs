using System.Collections.Generic;
using GameModel;
using GameUnity;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Lays the roads and drops a trigger on every city and den in OpenWorld, from GameModel.WorldSites.
/// Safe to run again: it replaces the "WorldSites" object it made last time.
/// </summary>
public static class WorldRoadsBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string Folder = "Assets/Journey3D/World";
  const float RoadWidth = 5f;
  const float CityHalf = 12f, DenHalf = 5f;

  // [MenuItem("Tools/Journey3D/Build Roads And Triggers")]
  public static void Build() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Build Roads: OpenWorld has no MapAreaAuthoring, so map pixels cannot be placed."); return; }
    var so = new SerializedObject(area);
    Vector2 size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

    // Image top is north (+z), image left is west (-x).
    Vector3 World(float px, float py) => centre + new Vector3(
      (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

    var old = GameObject.Find("WorldSites");
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject("WorldSites").transform;

    if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Journey3D", "World");
    var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Road.mat");
    if (material == null) {
      material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.36f, 0.25f, 0.17f) };
      material.SetFloat("_Smoothness", 0f);
      AssetDatabase.CreateAsset(material, Folder + "/Road.mat");
    }

    for (int r = 0; r < WorldSites.Roads.Length; r++) {
      var line = WorldSites.Roads[r];
      var points = new List<Vector3>();
      for (int i = 0; i + 1 < line.Length; i += 2) points.Add(World(line[i], line[i + 1]));

      // Each road gets its own height step so crossings do not flicker.
      var mesh = Ribbon(Smooth(points), 0.04f + r * 0.002f);
      string path = Folder + "/Road_" + r + ".asset";
      AssetDatabase.DeleteAsset(path);
      AssetDatabase.CreateAsset(mesh, path);

      var go = new GameObject("Road_" + r);
      go.transform.SetParent(root, false);
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    foreach (var site in WorldSites.All) {
      var go = new GameObject((site.Kind == WorldSites.SiteKind.City ? "City_" : "Den_") + site.Name);
      go.transform.SetParent(root, false);
      go.transform.position = World(site.X, site.Y);
      float half = site.Kind == WorldSites.SiteKind.City ? CityHalf : DenHalf;
      var box = go.AddComponent<BoxCollider>();
      box.isTrigger = true;
      box.center = new Vector3(0f, 2f, 0f);
      box.size = new Vector3(half * 2f, 6f, half * 2f);
      var emit = go.AddComponent<QuestEventEmitter>();
      emit.eventType = ConditionTypes.Reach;
      emit.eventKey = site.Id;
      emit.emitOnTrigger = true;
      emit.onlyForTag = "Player";
      emit.once = false;
    }

    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log($"Built {WorldSites.Roads.Length} roads and {WorldSites.All.Length} triggers in OpenWorld.", root);
  }

  // Catmull-Rom through the points, sampled about every 3 metres.
  internal static List<Vector3> Smooth(List<Vector3> p) {
    var result = new List<Vector3>();
    for (int i = 0; i < p.Count - 1; i++) {
      Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)];
      int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(b, c) / 3f));
      for (int s = 0; s < steps; s++) {
        float t = s / (float)steps;
        result.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
      }
    }
    result.Add(p[p.Count - 1]);
    return result;
  }

  internal static Mesh Ribbon(List<Vector3> line, float height) {
    var vertices = new Vector3[line.Count * 2];
    var triangles = new int[(line.Count - 1) * 6];
    for (int i = 0; i < line.Count; i++) {
      Vector3 along = line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)];
      Vector3 right = Vector3.Cross(Vector3.up, along).normalized * (RoadWidth * 0.5f);
      vertices[i * 2] = line[i] - right + Vector3.up * height;
      vertices[i * 2 + 1] = line[i] + right + Vector3.up * height;
    }
    for (int i = 0; i < line.Count - 1; i++) {
      int v = i * 2, t = i * 6;
      triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
      triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
    }
    var mesh = new Mesh { name = "Road" };
    mesh.vertices = vertices;
    mesh.triangles = triangles;
    mesh.RecalculateNormals();
    mesh.RecalculateBounds();
    return mesh;
  }
}
