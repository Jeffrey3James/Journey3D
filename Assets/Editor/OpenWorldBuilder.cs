using System.Collections.Generic;
using System.IO;
using GameModel;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey3D > Build Open World. Terrain, coast, mountains, forests, towns and den camps from the map,
/// on top of the roads and triggers from WorldRoadsBuilder. Safe to run again: it replaces "OpenWorldGen".
/// Gameplay ground stays at y = 0, so hand-placed content is not buried.
/// </summary>
public static class OpenWorldBuilder {
  const string Folder = "Assets/Journey3D/World";
  const string Towns = "Assets/Journey3D/Towns/Prefabs/";
  const string Trees = "Assets/Synty/PolygonPrototype/Prefabs/Generic/";
  const string Rocks = "Assets/Synty/PolygonGeneric/Prefabs/Environment/";
  const int Res = 513, Splat = 512;
  const float Height = 40f, Base = 8f, SeaBed = 2f, TownScale = 0.8f;

  static readonly Dictionary<string, string> TownFor = new Dictionary<string, string> {
    { "Ravnholm Castle", "Town_12_BanyorpKeepTown" }, { "Skojoldborg Hall", "Town_02_Ironhold" },
    { "Stormfang", "Town_04_Ringmoor" }, { "Winthorpe Valley", "Town_08_Greenfurrow" },
    { "Hrafnsby", "Town_01_Hollowmere" }, { "Ironfjord", "Town_10_Pinewatch" },
    { "Wolfmoor", "Town_09_Ashenmoor" }, { "Thornwatch", "Town_03_Willowford" },
    { "Ironroth", "Town_11_Deepdelve" },
  };

  // Sites another builder fills by hand. While any of these objects is in the scene, no generic town goes there.
  static readonly Dictionary<string, string[]> HandBuilt = new Dictionary<string, string[]> {
    { "Ravnholm Castle", new[] { "FinishedWorld" } }, { "Skojoldborg Hall", new[] { "FinishedWorld" } },
    { "Wolfmoor", new[] { "FinishedWorld" } }, { "Ironfjord", new[] { "FinishedWorld" } },
    { "Stormfang", new[] { "Stormfang" } }, { "Ironroth", new[] { "Stormfang" } },
    { "Winthorpe Valley", new[] { "WinthorpeValley" } }, { "Hrafnsby", new[] { "Village_Hrafnsby" } },
    { "Thornwatch", new[] { "Region_Thornwatch", "North_Thornwatch" } },
  };

  static Vector3 centre;
  static Vector2 size;
  static float[,] open; // 0 = keep flat and clear, 1 = wild. Indexed [z, x].

  // [MenuItem("Tools/Journey3D/Build Open World")]
  public static void Build() {
    WorldRoadsBuilder.Build();
    var scene = EditorSceneManager.GetActiveScene();
    var sites = GameObject.Find("WorldSites");
    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (scene.name != "OpenWorld" || sites == null || area == null) return;

    var so = new SerializedObject(area);
    size = so.FindProperty("size").vector2Value;
    var offset = so.FindProperty("centreOffset").vector2Value;
    centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

    var old = GameObject.Find("OpenWorldGen");
    var switchedOff = new HashSet<string>(); // towns turned off by hand stay off after a rebuild
    if (old != null) {
      foreach (Transform child in old.transform) if (!child.gameObject.activeSelf) switchedOff.Add(child.name);
      Object.DestroyImmediate(old);
    }
    var mask = LoadPng(Folder + "/OpenWorld_mask.png");
    var art = LoadPng("Assets/JadedBelles/Maps/Art/OpenWorld_map.png");

    open = new float[Res, Res];
    for (int z = 0; z < Res; z++) for (int x = 0; x < Res; x++) open[z, x] = 1f;
    KeepExisting(sites);
    // KeepExisting caps each object at 40 m, which is too small for the Winthorpe land mesh.
    var valley = GameObject.Find("WinthorpeValley");
    if (valley != null)
      foreach (var r in valley.GetComponentsInChildren<Renderer>())
        Clear(r.bounds.center, Mathf.Max(r.bounds.extents.x, r.bounds.extents.z));
    foreach (var road in WorldSites.Roads)
      for (int i = 0; i + 3 < road.Length; i += 2) {
        Vector3 a = World(road[i], road[i + 1]), b = World(road[i + 2], road[i + 3]);
        int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / 2f);
        for (int s = 0; s <= steps; s++) Clear(Vector3.Lerp(a, b, s / (float)steps), 7f);
      }

    var root = new GameObject("OpenWorldGen").transform;
    PlaceTowns(root, switchedOff);
    foreach (var site in WorldSites.All)
      Clear(World(site.X, site.Y), site.Id == "ice_outpost" ? 30f : site.Kind == WorldSites.SiteKind.City ? 16f : 9f);

    var terrain = MakeTerrain(root, mask, art);
    PlantTrees(terrain, mask);
    PlaceRocks(root, terrain, mask);
    DenCamps(root);
    Water(root);
    CoastWalls(root, mask);
    HideOldGround();

    Object.DestroyImmediate(mask);
    Object.DestroyImmediate(art);
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log("Open world built.", root);
  }

  static Vector3 World(float px, float py) => centre + new Vector3(
    (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

  static Vector2 UV(Vector3 p) => new Vector2((p.x - centre.x) / size.x + 0.5f, (p.z - centre.z) / size.y + 0.5f);

  static Texture2D LoadPng(string path) {
    var t = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Clamp };
    t.LoadImage(File.ReadAllBytes(path));
    return t;
  }

  static float OpenAt(Vector3 p) {
    var uv = UV(p);
    return open[Mathf.Clamp(Mathf.RoundToInt(uv.y * (Res - 1)), 0, Res - 1), Mathf.Clamp(Mathf.RoundToInt(uv.x * (Res - 1)), 0, Res - 1)];
  }

  static void Clear(Vector3 p, float radius) {
    const float fade = 14f;
    var uv = UV(p);
    float cell = size.x / (Res - 1), reach = radius + fade;
    int cx = Mathf.RoundToInt(uv.x * (Res - 1)), cz = Mathf.RoundToInt(uv.y * (Res - 1)), n = Mathf.CeilToInt(reach / cell);
    for (int z = Mathf.Max(0, cz - n); z <= Mathf.Min(Res - 1, cz + n); z++)
      for (int x = Mathf.Max(0, cx - n); x <= Mathf.Min(Res - 1, cx + n); x++) {
        float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) * cell;
        open[z, x] = Mathf.Min(open[z, x], Mathf.Clamp01((d - radius) / fade));
      }
  }

  // Anything already in the scene keeps flat, tree-free ground around it.
  static void KeepExisting(GameObject sites) {
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (t.IsChildOf(sites.transform) || t.name.StartsWith("Ground")) continue;
      var r = t.GetComponent<Renderer>();
      var c = t.GetComponent<Collider>();
      if (r != null) Clear(r.bounds.center, Mathf.Min(40f, Mathf.Max(r.bounds.extents.x, r.bounds.extents.z) + 2f));
      else if (c != null) Clear(c.bounds.center, Mathf.Min(40f, Mathf.Max(c.bounds.extents.x, c.bounds.extents.z) + 2f));
      else if (t.name.StartsWith("Spawn")) Clear(t.position, 8f);
    }
  }

  static void PlaceTowns(Transform root, HashSet<string> switchedOff) {
    foreach (var site in WorldSites.All) {
      if (!TownFor.TryGetValue(site.Name, out var file)) continue;
      if (HandBuilt.TryGetValue(site.Name, out var builtBy) && System.Array.Exists(builtBy, n => GameObject.Find(n) != null)) continue;
      var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Towns + file + ".prefab");
      if (prefab == null) { Debug.LogWarning("Open world: missing town " + file); continue; }
      var town = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
      town.name = "Town_" + site.Name;
      town.transform.SetParent(root, false);
      town.transform.position = World(site.X, site.Y);
      town.transform.localScale = Vector3.one * TownScale;
      var ground = town.transform.Find("Ground");
      if (ground != null) ground.gameObject.SetActive(false);

      var renderers = town.GetComponentsInChildren<Renderer>();
      if (renderers.Length == 0) continue;
      var bounds = renderers[0].bounds;
      foreach (var r in renderers) bounds.Encapsulate(r.bounds);
      Clear(bounds.center, Mathf.Max(bounds.extents.x, bounds.extents.z));
      if (switchedOff.Contains(town.name)) town.SetActive(false);
    }
  }

  static TerrainLayer Layer(string name, Color colour) {
    string path = Folder + "/" + name;
    var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path + ".terrainlayer");
    if (layer != null) return layer;
    var tex = new Texture2D(64, 64);
    for (int y = 0; y < 64; y++)
      for (int x = 0; x < 64; x++) tex.SetPixel(x, y, colour * (0.92f + 0.16f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f)));
    tex.Apply();
    AssetDatabase.CreateAsset(tex, path + "_tex.asset");
    layer = new TerrainLayer { diffuseTexture = tex, tileSize = new Vector2(12f, 12f), smoothness = 0f };
    AssetDatabase.CreateAsset(layer, path + ".terrainlayer");
    return layer;
  }

  static Terrain MakeTerrain(Transform root, Texture2D mask, Texture2D art) {
    string path = Folder + "/OpenWorldTerrain.asset";
    AssetDatabase.DeleteAsset(path);
    var data = new TerrainData { heightmapResolution = Res, alphamapResolution = Splat };
    data.size = new Vector3(size.x, Height, size.y);
    AssetDatabase.CreateAsset(data, path);

    var heights = new float[Res, Res];
    for (int z = 0; z < Res; z++)
      for (int x = 0; x < Res; x++) {
        float u = x / (float)(Res - 1), v = z / (float)(Res - 1);
        var m = mask.GetPixelBilinear(u, v);
        float wild = open[z, x];
        float land = Mathf.Max(m.r, 1f - wild); // roads and sites are always dry
        float peak = m.g * wild * (6f + 22f * Mathf.PerlinNoise(u * 22f, v * 22f));
        heights[z, x] = (Mathf.Lerp(SeaBed, Base, land) + peak * land) / Height;
      }
    data.SetHeights(0, 0, heights);

    data.terrainLayers = new[] {
      Layer("Snow", new Color(0.86f, 0.88f, 0.90f)), Layer("Tundra", new Color(0.46f, 0.39f, 0.27f)),
      Layer("Rock", new Color(0.36f, 0.34f, 0.33f)), Layer("Shore", new Color(0.30f, 0.30f, 0.29f)),
    };
    var alpha = new float[Splat, Splat, 4];
    for (int z = 0; z < Splat; z++)
      for (int x = 0; x < Splat; x++) {
        float u = x / (float)(Splat - 1), v = z / (float)(Splat - 1);
        var m = mask.GetPixelBilinear(u, v);
        var c = art.GetPixelBilinear(u, v);
        float shore = 1f - m.r, rock = Mathf.Clamp01(m.g * 1.3f) * m.r;
        float tundra = Mathf.InverseLerp(0.04f, 0.12f, c.r - c.b) * m.r * (1f - rock);
        alpha[z, x, 0] = Mathf.Max(0f, 1f - shore - rock - tundra);
        alpha[z, x, 1] = tundra;
        alpha[z, x, 2] = rock;
        alpha[z, x, 3] = shore;
      }
    data.SetAlphamaps(0, 0, alpha);

    var go = Terrain.CreateTerrainGameObject(data);
    go.name = "Terrain";
    go.transform.SetParent(root, false);
    // Flat land sits 5 cm under y = 0, below the roads.
    go.transform.position = new Vector3(centre.x - size.x / 2f, -Base - 0.05f, centre.z - size.y / 2f);
    return go.GetComponent<Terrain>();
  }

  static void PlantTrees(Terrain terrain, Texture2D mask) {
    var prototypes = new List<TreePrototype>();
    foreach (var name in new[] { "SM_Generic_Tree_01", "SM_Generic_Tree_03", "SM_Generic_TreeDead_01" }) {
      var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Trees + name + ".prefab");
      if (prefab != null) prototypes.Add(new TreePrototype { prefab = prefab });
    }
    if (prototypes.Count == 0) { Debug.LogWarning("Open world: no tree prefabs found."); return; }
    var data = terrain.terrainData;
    data.treePrototypes = prototypes.ToArray();

    var rng = new System.Random(12);
    float R() => (float)rng.NextDouble();
    var trees = new List<TreeInstance>();
    for (float z = 0f; z < size.y; z += 7f)
      for (float x = 0f; x < size.x; x += 7f) {
        float u = (x + R() * 6f) / size.x, v = (z + R() * 6f) / size.y;
        if (u >= 1f || v >= 1f) continue;
        var m = mask.GetPixelBilinear(u, v);
        var p = centre + new Vector3((u - 0.5f) * size.x, 0f, (v - 0.5f) * size.y);
        if (m.r < 0.95f || m.g > 0.3f || R() > m.b * 0.8f || OpenAt(p) < 0.5f) continue;
        float s = 0.8f + R() * 0.6f;
        trees.Add(new TreeInstance {
          position = new Vector3(u, 0f, v), prototypeIndex = rng.Next(prototypes.Count),
          widthScale = s, heightScale = s, rotation = R() * Mathf.PI * 2f, color = Color.white, lightmapColor = Color.white,
        });
      }
    data.SetTreeInstances(trees.ToArray(), true);
  }

  static GameObject Rock(Transform parent, Vector3 position, float scale, int n) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Rocks + "SM_Gen_Env_Rock_0" + n + ".prefab");
    if (prefab == null) return null;
    var rock = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    rock.transform.SetParent(parent, false);
    rock.transform.position = position;
    rock.transform.rotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
    rock.transform.localScale = Vector3.one * scale;
    rock.isStatic = true;
    return rock;
  }

  static void PlaceRocks(Transform root, Terrain terrain, Texture2D mask) {
    var parent = new GameObject("Rocks").transform;
    parent.SetParent(root, false);
    Random.InitState(7);
    for (float z = 0f; z < size.y; z += 13f)
      for (float x = 0f; x < size.x; x += 13f) {
        float u = (x + Random.value * 10f) / size.x, v = (z + Random.value * 10f) / size.y;
        if (u >= 1f || v >= 1f || mask.GetPixelBilinear(u, v).g < 0.5f) continue;
        var p = centre + new Vector3((u - 0.5f) * size.x, 0f, (v - 0.5f) * size.y);
        if (OpenAt(p) < 1f) continue;
        p.y = terrain.SampleHeight(p) + terrain.transform.position.y - 0.5f;
        Rock(parent, p, 2f + Random.value * 2.5f, 2 + Random.Range(0, 3) * 2);
      }
  }

  static void DenCamps(Transform root) {
    foreach (var site in WorldSites.All) {
      if (site.Kind != WorldSites.SiteKind.Den) continue;
      var camp = new GameObject("Camp_" + site.Name).transform;
      camp.SetParent(root, false);
      var at = World(site.X, site.Y);
      // A broken ring of rocks, open to the south.
      for (int i = 0; i < 6; i++) {
        float angle = (i * 45f - 22.5f) * Mathf.Deg2Rad;
        Rock(camp, at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 6f, 1.2f, 4);
      }
    }
  }

  static void Water(Transform root) {
    var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Water.mat");
    if (material == null) {
      material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.18f, 0.24f, 0.30f) };
      AssetDatabase.CreateAsset(material, Folder + "/Water.mat");
    }
    var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
    water.name = "Sea";
    Object.DestroyImmediate(water.GetComponent<Collider>());
    water.transform.SetParent(root, false);
    water.transform.position = centre + Vector3.down * 1.5f;
    water.transform.localScale = new Vector3(size.x / 7f, 1f, size.y / 7f);
    water.GetComponent<Renderer>().sharedMaterial = material;
  }

  // Invisible walls on water cells that touch land, so nobody walks into the sea or off the map.
  static void CoastWalls(Transform root, Texture2D mask) {
    var walls = new GameObject("CoastWalls");
    walls.transform.SetParent(root, false);
    const float cell = 4f;
    int nx = Mathf.CeilToInt(size.x / cell), nz = Mathf.CeilToInt(size.y / cell);
    var land = new bool[nx, nz];
    for (int x = 0; x < nx; x++)
      for (int z = 0; z < nz; z++) {
        float u = (x + 0.5f) * cell / size.x, v = (z + 0.5f) * cell / size.y;
        var p = centre + new Vector3((u - 0.5f) * size.x, 0f, (v - 0.5f) * size.y);
        land[x, z] = mask.GetPixelBilinear(u, v).r > 0.5f || OpenAt(p) < 0.01f;
      }
    bool Land(int x, int z) => x >= 0 && z >= 0 && x < nx && z < nz && land[x, z];
    for (int x = -1; x <= nx; x++)
      for (int z = -1; z <= nz; z++) {
        if (Land(x, z) || !(Land(x + 1, z) || Land(x - 1, z) || Land(x, z + 1) || Land(x, z - 1))) continue;
        var box = walls.AddComponent<BoxCollider>();
        box.center = centre + new Vector3((x + 0.5f) * cell - size.x / 2f, 2f, (z + 0.5f) * cell - size.y / 2f);
        box.size = new Vector3(cell, 12f, cell);
      }
  }

  // The old flat plane is switched off, not deleted; its children stay.
  static void HideOldGround() {
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
      if (t.name != "Ground" && t.name != "Ground (1)") continue;
      if (t.parent == null || t.parent.name != "RoomCenter") continue;
      var r = t.GetComponent<MeshRenderer>();
      var c = t.GetComponent<Collider>();
      if (r != null) r.enabled = false;
      if (c != null) c.enabled = false;
    }
  }
}
