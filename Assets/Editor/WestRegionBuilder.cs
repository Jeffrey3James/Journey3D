using System.Collections.Generic;
using GameModel;
using GameUnity;
using MapsUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kit = Journey3DSceneBuilder;
using Layout = GameModel.WestRegionLayout;
using West = GameModel.WestRegionModel;

/// <summary>
/// Tools > Journey3D > Build West Region
/// Fills the western part of OpenWorld (Ravnholm, Wolfmoor, Ironfjord) from GameModel.WestRegionLayout: mountains, trees,
/// rocks, roads, water, town arrival points, dens, blank enemy spawners, quest givers and secrets.
/// Everything goes under one "WestRegion" object. Running it again replaces that object, so edits made inside it are lost.
/// </summary>
public static class WestRegionBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "WestRegion";
  const string Folder = "Assets/Journey3D/World";
  const string Fantasy = "Assets/PolygonDarkFantasy/Prefabs/Environment/";
  const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/";
  const string Proto = "Assets/Synty/PolygonPrototype/Prefabs/Generic/";

  static Vector3 centre;
  static Vector2 size;
  static List<string> missing;

  // [MenuItem("Tools/Journey3D/Build West Region")]
  public static void Build () {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Build West Region: OpenWorld has no MapAreaAuthoring, so map pixels cannot be placed."); return; }
    var so = new SerializedObject(area);
    size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
    missing = new List<string>();

    foreach (var old in scene.GetRootGameObjects())
      if (old.name == RootName) Object.DestroyImmediate(old);
    var root = new GameObject(RootName).transform;

    System.IO.Directory.CreateDirectory(Folder);
    System.IO.Directory.CreateDirectory("Assets/Journey3D/Materials");
    AssetDatabase.Refresh();

    var plan = Layout.Build();
    Terrain(root, plan);
    bool hasWorldSites = GameObject.Find("WorldSites") != null;   // Build Roads And Triggers already made these
    if (!hasWorldSites) Roads(root);
    Water(root);
    Towns(root, hasWorldSites);
    Dens(root, hasWorldSites);
    People(root);
    Secrets(root);

    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Selection.activeTransform = root;
    if (missing.Count > 0) Debug.LogWarning("Build West Region: prefabs not found: " + string.Join(", ", missing));
    Debug.Log($"West region built: {plan.Mountains.Count} mountains, {plan.Trees.Count} trees, {plan.Rocks.Count} rocks, " +
              $"{Layout.Dens().Count} dens, {West.Quests.Length} quest givers, {West.Secrets.Length} secrets.", root);
  }

  // Image top is north (+z), image left is west (-x). The same maths as WorldRoadsBuilder.
  static Vector3 World (float px, float py) {
    return centre + new Vector3((px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);
  }

  static Transform Group (string name, Transform parent) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  // ------------------------------------------------------------------ scenery

  static void Terrain (Transform root, Layout.Plan plan) {
    var mountains = Group("Mountains", root);
    foreach (var m in plan.Mountains)
      Solid(Place(Generic + "Environment/SM_Gen_Env_Background_Mountain_0" + (m.Variant + 1), mountains, World(m.X, m.Y), m.Yaw, m.Width, m.Height));

    var trees = Group("Trees", root);
    string[] kinds = { "SM_Generic_Tree_01", "SM_Generic_Tree_03", "SM_Generic_Tree_04", "SM_Generic_TreeDead_01" };
    foreach (var p in plan.Trees) {
      var tree = Place(Proto + kinds[p.Variant], trees, World(p.X, p.Y), p.Yaw, 0f, p.Height);
      if (tree == null) continue;
      foreach (var c in tree.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
      var trunk = tree.AddComponent<CapsuleCollider>();
      float scale = Mathf.Max(0.001f, tree.transform.lossyScale.y);
      trunk.radius = 0.3f / scale;
      trunk.height = 3f / scale;
      trunk.center = new Vector3(0f, 1.5f / scale, 0f);
    }

    var rocks = Group("Rocks", root);
    foreach (var p in plan.Rocks)
      Solid(Place(Fantasy + "SM_Env_Rock_0" + (p.Variant + 1), rocks, World(p.X, p.Y), p.Yaw, p.Width, p.Height));
  }

  static void Roads (Transform root) {
    var group = Group("Roads", root);
    var material = Flat("Road", new Color(0.36f, 0.25f, 0.17f));
    for (int r = 0; r < WorldSites.Roads.Length; r++) {
      var line = WorldSites.Roads[r];
      // Keep only the stretches inside this region.
      var run = new List<Vector3>();
      int piece = 0;
      for (int i = 0; i + 1 < line.Length; i += 2) {
        if (Layout.InRegion(line[i], line[i + 1])) run.Add(World(line[i], line[i + 1]));
        else { Ribbon(group, "Road_" + r + "_" + piece++, run, 0.04f + r * 0.002f, material); run.Clear(); }
      }
      Ribbon(group, "Road_" + r + "_" + piece, run, 0.04f + r * 0.002f, material);
    }
  }

  static void Water (Transform root) {
    var group = Group("Water", root);
    var material = Flat("Water", new Color(0.18f, 0.32f, 0.45f));
    for (int r = 0; r < Layout.Water.Length; r++) {
      var line = Layout.Water[r];
      var points = new List<Vector3>();
      for (int i = 0; i + 1 < line.Length; i += 2) points.Add(World(line[i], line[i + 1]));
      // Two road-width ribbons side by side make the river a little wider than a road. Visual only: it can be walked over.
      Ribbon(group, "Water_" + r + "_a", points.ConvertAll(p => p + new Vector3(1.8f, 0f, 1.8f)), 0.02f, material);
      Ribbon(group, "Water_" + r + "_b", points.ConvertAll(p => p - new Vector3(1.8f, 0f, 1.8f)), 0.025f, material);
    }
  }

  static void Ribbon (Transform parent, string name, List<Vector3> points, float height, Material material) {
    if (points.Count < 2) return;
    var mesh = WorldRoadsBuilder.Ribbon(WorldRoadsBuilder.Smooth(points), height);
    string path = Folder + "/West_" + name + ".asset";
    AssetDatabase.DeleteAsset(path);
    AssetDatabase.CreateAsset(mesh, path);
    var go = new GameObject(name);
    go.transform.SetParent(parent, false);
    go.AddComponent<MeshFilter>().sharedMesh = mesh;
    go.AddComponent<MeshRenderer>().sharedMaterial = material;
  }

  static Material Flat (string name, Color colour) {
    string path = Folder + "/" + name + ".mat";
    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (material != null) return material;
    material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
    material.SetFloat("_Smoothness", 0f);
    AssetDatabase.CreateAsset(material, path);
    return material;
  }

  // ------------------------------------------------------------------ towns and dens

  static void Towns (Transform root, bool hasWorldSites) {
    var group = Group("Towns", root);
    var wood = Kit.Mat("Wood", new Color(0.55f, 0.38f, 0.22f));
    foreach (var town in Layout.Towns) {
      var t = Group(town.Name, group);
      t.position = World(town.X, town.Y);

      var spawn = Group("Spawn " + town.Name, t);
      spawn.localPosition = new Vector3(0f, 0.1f, -4f);
      spawn.gameObject.AddComponent<SpawnPoint>().id = (SpawnId)town.Spawn;

      // A signpost marks the spot until the town itself is placed here.
      var post = Kit.Prim(PrimitiveType.Cube, "Signpost", t, new Vector3(3f, 1f, 0f), new Vector3(0.2f, 2f, 0.2f), wood, true);
      Kit.Prim(PrimitiveType.Cube, "Board", post.transform, new Vector3(0f, 0.35f, 0f), new Vector3(7f, 0.25f, 0.6f), wood, false);
      Kit.SetEnum(t.gameObject.AddComponent<MapTracker>(), "kind", BuiltInMarker.Landmark);

      bool isSite = System.Array.Exists(WorldSites.All, s => s.Id == town.Id);
      if (!hasWorldSites || !isSite) ReachTrigger(t.gameObject, town.Id, 10f);

      Spawner("Enemy Spawner (blank)", t, World(town.X, town.Y) + new Vector3(14f, 0f, -12f), 6f);
    }
  }

  static void Dens (Transform root, bool hasWorldSites) {
    var group = Group("Dens", root);
    var dark = Flat("DenDark", new Color(0.08f, 0.07f, 0.06f));
    foreach (var site in Layout.Dens()) {
      Layout.Point at, mouth;
      Layout.DenPlacement(site, out at, out mouth);
      var den = Group(site.Name, group);
      den.position = World(at.X, at.Y);
      var facing = new Vector3(mouth.X, 0f, -mouth.Y).normalized;   // pixels go down, z goes up
      float yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;

      var floor = Kit.Prim(PrimitiveType.Cylinder, "Floor", den, new Vector3(0f, 0.03f, 0f), new Vector3(9f, 0.02f, 9f), dark, false);
      floor.isStatic = true;

      // A horseshoe of rock, open towards the road.
      for (int angle = 60; angle <= 300; angle += 30) {
        var dir = Quaternion.Euler(0f, yaw + angle, 0f) * Vector3.forward;
        Solid(Place(Fantasy + "SM_Env_Rock_Cliff_0" + (1 + angle / 30 % 4), den, den.position + dir * 5.8f, yaw + angle, 3.6f, angle == 180 ? 5.5f : 3.8f));
      }
      var arch = Place(Fantasy + "SM_Env_Rock_Cliff_Arch_01", den, den.position + facing * 5.5f, yaw, 8f, 5f);
      Solid(arch);

      Spawner("Den Spawner (blank)", den, den.position, 3f);
      Kit.SetEnum(den.gameObject.AddComponent<MapTracker>(), "kind", BuiltInMarker.Landmark);
      if (!hasWorldSites) ReachTrigger(den.gameObject, site.Id, 5f);
    }
  }

  /// <summary>A spawner with nothing in it, switched off. Add prefabs to Entries, then tick the component on.</summary>
  static void Spawner (string name, Transform parent, Vector3 position, float radius) {
    var go = new GameObject(name);
    go.transform.SetParent(parent, false);
    go.transform.position = position;
    var spawner = go.AddComponent<SpawnerAuthoring>();
    spawner.entries = new SpawnerEntryData[1] { new SpawnerEntryData() };
    spawner.maxAlive = 3;
    spawner.radius = radius;
    spawner.activationRange = 30f;
    spawner.despawnRange = 45f;
    spawner.minPlayerDistance = 3f;
    spawner.enabled = false;
  }

  static void ReachTrigger (GameObject go, string key, float half) {
    var box = go.AddComponent<BoxCollider>();
    box.isTrigger = true;
    box.center = new Vector3(0f, 2f, 0f);
    box.size = new Vector3(half * 2f, 6f, half * 2f);
    var emit = go.AddComponent<QuestEventEmitter>();
    emit.eventType = ConditionTypes.Reach;
    emit.eventKey = key;
    emit.emitOnTrigger = true;
    emit.onlyForTag = "Player";
    emit.once = false;
  }

  // ------------------------------------------------------------------ people and secrets

  static void People (Transform root) {
    var group = Group("Quest Givers", root);
    var spots = Group("Quest Spots", root);
    var steel = Kit.Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
    string[] looks = { "SM_Gen_Chr_Business_Male_01", "SM_Gen_Chr_Peasent_Male_01", "SM_Gen_Chr_Street_Male_03",
                       "SM_Gen_Chr_Street_Male_01", "SM_Gen_Chr_Prisoner_Male_01", "SM_Gen_Chr_Peasent_Female_01" };

    for (int i = 0; i < West.Quests.Length; i++) {
      var quest = West.Quests[i];
      var npc = Group(quest.GiverName, group);
      npc.position = World(Layout.Npcs[i].X, Layout.Npcs[i].Y);
      Place(Generic + "Characters/" + looks[i], npc, npc.position, 180f, 0f, 1.8f);
      var body = npc.gameObject.AddComponent<CapsuleCollider>();
      body.radius = 0.35f; body.height = 1.8f; body.center = new Vector3(0f, 0.9f, 0f);

      var talk = npc.gameObject.AddComponent<TalkAuthoring>();
      talk.id = quest.Giver.Value;
      talk.displayName = quest.GiverName;
      talk.kind = InteractableKind.Npc;
      talk.prompt = "Talk";
      talk.range = 2.5f;
      talk.conversation = quest.Giver.Value;
      npc.gameObject.AddComponent<MapTracker>();   // the default marker is an NPC

      var pad = Kit.Prim(PrimitiveType.Cylinder, quest.Spot, spots, World(Layout.QuestSpots[i].X, Layout.QuestSpots[i].Y) + Vector3.up * 0.05f,
                         new Vector3(2.5f, 0.03f, 2.5f), steel, false);
      var trigger = pad.AddComponent<SphereCollider>();
      trigger.isTrigger = true;
      trigger.radius = 0.7f;
      var emit = pad.AddComponent<QuestEventEmitter>();
      emit.eventType = ConditionTypes.Reach;
      emit.eventKey = quest.Spot;
      emit.emitOnTrigger = true;
      emit.onlyForTag = "Player";
      emit.once = false;
    }
  }

  static void Secrets (Transform root) {
    var group = Group("Secrets", root);
    for (int i = 0; i < West.Secrets.Length; i++) {
      var id = West.Secrets[i];
      var secret = Group("Secret " + (i + 1), group);
      secret.position = World(Layout.Secrets[i].X, Layout.Secrets[i].Y);
      Solid(Place(Fantasy + "SM_Env_Rocks_Small_0" + (1 + i % 2), secret, secret.position, i * 57f, 1.4f, 0.6f));

      var talk = secret.gameObject.AddComponent<TalkAuthoring>();
      talk.id = id.Value;
      talk.displayName = "Something Hidden";
      talk.kind = InteractableKind.ItemInteractable;
      talk.prompt = "Search";
      talk.range = 2f;
      talk.once = true;
      talk.autoBrain = false;
      talk.conversation = id.Value;
    }
  }

  // ------------------------------------------------------------------ helpers

  /// <summary>Places a prefab standing on the ground, scaled to the width and/or height given (0 = follow the other).</summary>
  static GameObject Place (string path, Transform parent, Vector3 position, float yaw, float width, float height) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
    if (prefab == null) { if (!missing.Contains(path)) missing.Add(path); return null; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
    go.transform.SetParent(parent, true);
    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

    Bounds b;
    if (!BoundsOf(go, out b)) { go.transform.position = position; return go; }
    float wide = Mathf.Max(b.size.x, b.size.z);
    float sy = height > 0f ? height / Mathf.Max(0.001f, b.size.y) : width / Mathf.Max(0.001f, wide);
    float sx = width > 0f ? width / Mathf.Max(0.001f, wide) : sy;
    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(sx, sy, sx));
    go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    BoundsOf(go, out b);
    // Centre it on the spot, with its lowest point just below the ground.
    go.transform.position += new Vector3(position.x - b.center.x, position.y - 0.05f - b.min.y, position.z - b.center.z);
    return go;
  }

  static bool BoundsOf (GameObject go, out Bounds bounds) {
    var renderers = go.GetComponentsInChildren<Renderer>();
    bounds = new Bounds();
    if (renderers.Length == 0) return false;
    bounds = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
    return true;
  }

  /// <summary>Makes sure the player cannot walk through it.</summary>
  static void Solid (GameObject go) {
    if (go == null || go.GetComponentInChildren<Collider>() != null) return;
    foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
      filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
  }
}
