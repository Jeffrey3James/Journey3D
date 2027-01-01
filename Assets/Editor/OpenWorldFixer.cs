using System.Collections.Generic;
using System.Linq;
using GameUnity;
using MapsUnity;
using Journey3D.Towns;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One button for OpenWorld, working from where things are in the scene now:
/// North land added and Ice Outpost pushed onto it, the two Thornwatches merged, den entrances moved out of towns,
/// NPC zones moved to their towns, small towns filled, roads relaid, open towns walled, city triggers recentred.
/// Safe to run again.
/// </summary>
public static class OpenWorldFixer {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string Folder = "Assets/Journey3D/World";
  const string Synty = "Assets/Synty/PolygonGeneric/Prefabs/Base/";
  const float Cell = 4f, RoadWidth = 5f, TriggerHalf = 18f;
  const int MinBuildings = 8;

  sealed class Town {
    public string Key, Root, Centre, Npcs; // scene paths: trigger object, town layout, NPC and zone group
    public Town(string key, string root, string centre, string npcs = null) { Key = key; Root = root; Centre = centre; Npcs = npcs; }
  }

  static readonly Town[] Towns = {
    new Town("West Gate", "WestRegion/Towns/West Gate", null),
    new Town("Wolfmoor", "Towns/Wolfmoor", "Towns/Wolfmoor/Town_Wolfmoor"),
    new Town("Ravnholm", "Towns/Ravnholm Castle", "Towns/Ravnholm Castle/Town_Ravnholm Castle"),
    new Town("Ice Outpost", "Towns/City_Ice Outpost", null, "Towns/CityLife_ice_outpost"),
    new Town("Thornwatch", "Towns/Thornwatch", "Towns/CityLife_thornwatch/Town"),
    new Town("Ironfjord", "Towns/Ironfjord", "Towns/Ironfjord/Town_Ironfjord", "Towns/CityLife_ironfjord"),
    new Town("Ironroth", "Towns/City_Ironroth", "Towns/City_Ironroth/Town_Ironroth"),
    new Town("Hrafnsby", "Towns/Hrafnsby Village", "Towns/Hrafnsby Village/Village_Hrafnsby"),
    new Town("Winthorpe", "Towns/Winthorpe Valley", "Towns/Winthorpe Valley/WinthorpeValley"),
    new Town("Skojoldborg Hall", "Towns/Skojolfbord Hall/City_Skojoldborg Hall", null),
    new Town("Stormfang", "Towns/Stormfang", "Towns/Stormfang/Town_Stormfang", "Towns/CityLife_stormfang_city"),
    new Town("Banyorp Keep", "Towns/Skojolfbord Hall/Ground/Town_12_BanyorpKeepTown", null) };

  static readonly string[][] Links = {
    new[] { "West Gate", "Wolfmoor" }, new[] { "Wolfmoor", "Ravnholm" }, new[] { "Ravnholm", "Ice Outpost" },
    new[] { "Ravnholm", "Ironfjord" }, new[] { "Ironfjord", "Thornwatch" }, new[] { "Ice Outpost", "Thornwatch" },
    new[] { "Ironfjord", "Ironroth" }, new[] { "Wolfmoor", "Hrafnsby" }, new[] { "Ironroth", "Hrafnsby" },
    new[] { "Ironroth", "Banyorp Keep" }, new[] { "Thornwatch", "Banyorp Keep" },
    new[] { "Banyorp Keep", "Skojoldborg Hall" }, new[] { "Skojoldborg Hall", "Stormfang" },
    new[] { "Skojoldborg Hall", "Winthorpe" }, new[] { "Winthorpe", "Hrafnsby" } };

  // Buildings made before the town kit, which have no TownBuilding component.
  static readonly string[] OldBuildings = { "Longhouse", "Forge", "Store", "Armory", "Stable", "Smithy", "BarracksE" };
  static readonly string[] NeedWalls = { "Stormfang", "Ironroth" };

  const float IcePush = 128f;                  // metres north
  const float DenClear = 48f, DenOut = 54f;    // dens closer than this to a town move out to about DenOut

  static Dictionary<string, Town> city;
  static Vector3 mapCentre;
  static Vector2 mapSize;

  [MenuItem("Tools/Journey3D/Fix Open World")]
  public static void Run() {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    if (!ReadMapArea()) { Debug.LogError("Fix Open World: no MapAreaAuthoring in the scene."); return; }
    city = new Dictionary<string, Town>();
    foreach (var t in Towns) {
      if (Find(t.Root) != null) city[t.Key] = t;
      else Debug.LogWarning("Fix Open World: " + t.Root + " not found, skipped.");
    }

    var old = GameObject.Find("WorldFix");
    if (old != null) Object.DestroyImmediate(old);
    var root = new GameObject("WorldFix").transform;

    ExpandNorth();
    CombineThornwatch();
    MoveNpcs();
    MoveDens();
    FillTowns(root);
    var roads = BuildRoads(root);
    BuildWalls(root, roads);
    MoveTriggers();

    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    Debug.Log("Fix Open World: finished. Read the warnings above, then rebake the NavMesh.", root);
  }

  static bool ReadMapArea() {
    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) return false;
    var so = new SerializedObject(area);
    mapSize = so.FindProperty("size").vector2Value;
    var offset = so.FindProperty("centreOffset").vector2Value;
    mapCentre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
    return true;
  }

  static Transform Find(string path) {
    int slash = path.IndexOf('/');
    var root = GameObject.Find(path.Substring(0, slash));
    return root == null ? null : root.transform.Find(path.Substring(slash + 1));
  }

  static Vector3 Centre(string key) {
    var town = city[key];
    var t = town.Centre == null ? null : Find(town.Centre);
    var p = (t != null ? t : Find(town.Root)).position;
    p.y = 0f;
    return p;
  }

  // NPC and zone groups that were left behind when their town was moved.
  static void MoveNpcs() {
    foreach (var town in city.Values) {
      var group = town.Npcs == null ? null : Find(town.Npcs);
      if (group == null) continue;
      var delta = Centre(town.Key) - group.position;
      delta.y = 0f;
      if (delta.magnitude < 1f) continue;
      group.position += delta;
      Debug.Log("Fix Open World: moved " + group.name + " " + delta.magnitude.ToString("0") + " m to " + town.Key + ".", group);
    }
  }

  // ---------- north land and Ice Outpost ----------

  static void ExpandNorth() {
    var post = Find("Towns/City_Ice Outpost");
    var old = Terrain.activeTerrains.FirstOrDefault(t => t.name == "Terrain");
    if (post == null || old == null) { Debug.LogWarning("Fix Open World: Ice Outpost or Terrain missing, not expanded."); return; }

    // Where the outpost started, and where it ends up. Worked out the same way on every run.
    var start = new Vector3(-257f, 0f, 137f);
    var end = start + Vector3.forward * IcePush;

    System.Func<Vector3, bool> land = p =>
      Vector2.Distance(new Vector2(p.x, p.z), new Vector2(end.x, end.z)) < 60f ||
      (Mathf.Abs(p.x - start.x) < 18f && p.z > start.z && p.z < end.z);

    var data = old.terrainData;
    var pos = old.transform.position;
    float northEdge = pos.z + data.size.z;

    var tileObject = GameObject.Find("NorthTerrain");
    Terrain north;
    if (tileObject != null) north = tileObject.GetComponent<Terrain>();
    else {
      const string asset = Folder + "/NorthTerrain.asset";
      AssetDatabase.DeleteAsset(asset);
      var fresh = new TerrainData { heightmapResolution = 513, alphamapResolution = 512 };
      fresh.size = new Vector3(data.size.x, data.size.y, 100f);
      fresh.terrainLayers = data.terrainLayers;
      AssetDatabase.CreateAsset(fresh, asset);
      tileObject = Terrain.CreateTerrainGameObject(fresh);
      tileObject.name = "NorthTerrain";
      tileObject.transform.position = new Vector3(pos.x, pos.y, northEdge);
      if (old.transform.parent != null) tileObject.transform.SetParent(old.transform.parent, true);
      north = tileObject.GetComponent<Terrain>();
      north.materialTemplate = old.materialTemplate;
      int r = fresh.heightmapResolution;
      var bed = new float[r, r];
      float seaBed = Mathf.Clamp01((-6f - pos.y) / data.size.y);
      for (int z = 0; z < r; z++) for (int x = 0; x < r; x++) bed[z, x] = seaBed;
      fresh.SetHeights(0, 0, bed);
    }

    // The ground layer under the outpost, used to paint the new land.
    int ax = Mathf.Clamp((int)((start.x - pos.x) / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
    int az = Mathf.Clamp((int)((start.z - pos.z) / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
    var under = data.GetAlphamaps(ax, az, 1, 1);

    Raise(old, land, under);
    Raise(north, land, under);
    CoastColliders(land, start, end);

    if (post.position.z < start.z + IcePush * 0.5f) {
      post.position += Vector3.forward * IcePush;
      var npcs = Find("Towns/CityLife_ice_outpost");
      if (npcs != null) npcs.position += Vector3.forward * IcePush;
      Debug.Log("Fix Open World: Ice Outpost moved " + IcePush + " m north.", post);
    }

    // These Winthorpe zones sit in the Ice Outpost group and would complete Winthorpe steps from there.
    var group = Find("Towns/CityLife_ice_outpost");
    if (group != null)
      foreach (var t in group.GetComponentsInChildren<Transform>(true).Where(c => c.name.StartsWith("Zone winthorpe_"))) {
        t.gameObject.SetActive(false);
        Debug.Log("Fix Open World: turned off stray '" + t.name + "' at Ice Outpost.", t);
      }
  }

  // Lifts the terrain to ground level wherever land() is true. Never lowers anything.
  static void Raise(Terrain terrain, System.Func<Vector3, bool> land, float[,,] paint) {
    var data = terrain.terrainData;
    var pos = terrain.transform.position;
    float level = Mathf.Clamp01((-0.05f - pos.y) / data.size.y);

    int r = data.heightmapResolution;
    var heights = data.GetHeights(0, 0, r, r);
    for (int z = 0; z < r; z++)
      for (int x = 0; x < r; x++) {
        var p = pos + new Vector3(x / (r - 1f) * data.size.x, 0f, z / (r - 1f) * data.size.z);
        if (land(p)) heights[z, x] = Mathf.Max(heights[z, x], level);
      }
    data.SetHeights(0, 0, heights);

    int w = data.alphamapWidth, h = data.alphamapHeight, layers = data.alphamapLayers;
    var alpha = data.GetAlphamaps(0, 0, w, h);
    for (int z = 0; z < h; z++)
      for (int x = 0; x < w; x++) {
        var p = pos + new Vector3((x + 0.5f) / w * data.size.x, 0f, (z + 0.5f) / h * data.size.z);
        if (land(p)) for (int l = 0; l < layers; l++) alpha[z, x, l] = paint[0, 0, l];
      }
    data.SetAlphamaps(0, 0, alpha);
    EditorUtility.SetDirty(data);
  }

  // Removes the shore blockers that now stand on the new land and puts new ones around its edge.
  static void CoastColliders(System.Func<Vector3, bool> land, Vector3 start, Vector3 end) {
    var walls = GameObject.Find("CoastWalls");
    if (walls == null) { Debug.LogWarning("Fix Open World: CoastWalls not found."); return; }
    foreach (var box in walls.GetComponents<BoxCollider>())
      if (land(walls.transform.TransformPoint(box.center))) Object.DestroyImmediate(box);

    const float step = 4f;
    var existing = walls.GetComponents<BoxCollider>().Select(b => walls.transform.TransformPoint(b.center)).ToList();
    for (float x = end.x - 68f; x <= end.x + 68f; x += step)
      for (float z = start.z; z <= end.z + 68f; z += step) {
        var p = new Vector3(x, 0f, z);
        if (land(p) || Ground(p) > -1f) continue;
        bool shore = land(p + Vector3.right * step) || land(p - Vector3.right * step) ||
                     land(p + Vector3.forward * step) || land(p - Vector3.forward * step);
        if (!shore || existing.Any(e => Vector2.Distance(new Vector2(e.x, e.z), new Vector2(x, z)) < 2f)) continue;
        var box = walls.AddComponent<BoxCollider>();
        box.center = walls.transform.InverseTransformPoint(new Vector3(x, 2f, z));
        box.size = new Vector3(step, 12f, step);
      }
  }

  // ---------- Thornwatch ----------

  // One Thornwatch: the walled town with the NPCs moves to the hand-placed spot, and the
  // Willowford buildings that fit around it stay. The rest of the Willowford layout is turned off.
  static void CombineThornwatch() {
    var layout = Find("Towns/Thornwatch/Town_Thornwatch");
    var npcs = Find("Towns/CityLife_thornwatch");
    var town = Find("Towns/CityLife_thornwatch/Town");
    if (layout == null || npcs == null || town == null) { Debug.LogWarning("Fix Open World: Thornwatch pieces missing, not combined."); return; }

    var delta = layout.position - town.position;
    delta.y = 0f;
    if (delta.magnitude > 1f) npcs.position += delta;

    var taken = town.GetComponentsInChildren<Renderer>()
      .Where(r => r.bounds.size.y > 0.5f).Select(r => r.bounds).ToList();
    int kept = 0;
    foreach (var building in layout.GetComponentsInChildren<TownBuilding>()) {
      var parts = building.GetComponentsInChildren<Renderer>();
      if (parts.Length == 0) continue;
      var b = parts[0].bounds;
      foreach (var r in parts) b.Encapsulate(r.bounds);
      if (taken.Any(t => t.Intersects(b))) building.gameObject.SetActive(false); else kept++;
    }
    foreach (Transform part in layout)
      if (part.name != "Buildings") part.gameObject.SetActive(false);
    Debug.Log("Fix Open World: Thornwatch combined, " + kept + " extra buildings kept.", town);
  }

  // ---------- dens ----------

  static void MoveDens() {
    var dens = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
      .Where(t => t.name.StartsWith("Enter Den_") && t.parent != null)
      .Select(t => t.parent).Distinct().OrderBy(t => t.name).ToList();
    var centres = city.Keys.Where(k => k != "West Gate").Select(Centre).ToList();
    var solids = Solids();

    System.Func<Vector3, Vector3, float> flat = (a, b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    foreach (var den in dens) {
      var entrance = den.Cast<Transform>().First(c => c.name.StartsWith("Enter Den_"));
      var at = entrance.position;
      var near = centres.OrderBy(c => flat(c, at)).First();
      if (flat(near, at) >= DenClear) continue;

      var away = new Vector3(at.x - near.x, 0f, at.z - near.z);
      if (away.sqrMagnitude < 1f) away = Vector3.forward;
      away.Normalize();

      bool placed = false;
      for (float radius = DenOut; radius <= DenOut + 40f && !placed; radius += 8f)
        for (int turn = 0; turn < 24 && !placed; turn++) {
          float angle = (turn % 2 == 0 ? 1 : -1) * ((turn + 1) / 2) * 15f;
          var p = near + Quaternion.Euler(0f, angle, 0f) * away * radius;
          var space = new Bounds(p + Vector3.up * 2f, new Vector3(10f, 3f, 10f));
          if (Ground(p) < -1f || centres.Any(c => flat(c, p) < DenClear)) continue;
          if (dens.Any(o => o != den && flat(o.position, p) < 14f) || solids.Any(s => s.Intersects(space))) continue;
          var shift = p - at;
          shift.y = 0f;
          den.position += shift;
          Debug.Log("Fix Open World: " + den.name + " moved " + shift.magnitude.ToString("0") + " m out of town.", den);
          placed = true;
        }
      if (!placed) Debug.LogWarning("Fix Open World: no free spot for " + den.name + ", left where it is.", den);
    }
  }

  // ---------- buildings ----------

  static List<Bounds> BuildingBounds(Vector3 centre, float radius) {
    var found = new List<Transform>();
    found.AddRange(Object.FindObjectsByType<TownBuilding>(FindObjectsSortMode.None).Select(b => b.transform));
    foreach (var c in GameObject.Find("Towns").GetComponentsInChildren<Transform>(true))
      if (c.GetComponent<TownBuilding>() == null &&
          (OldBuildings.Contains(c.name) || (c.parent.name == "Buildings" && c.parent.GetComponent<TownBuilding>() == null)))
        found.Add(c);

    var result = new List<Bounds>();
    foreach (var t in found) {
      var parts = t.GetComponentsInChildren<Renderer>();
      if (parts.Length == 0) continue;
      var b = parts[0].bounds;
      foreach (var r in parts) b.Encapsulate(r.bounds);
      if (Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(centre.x, centre.z)) <= radius) result.Add(b);
    }
    return result;
  }

  static List<Bounds> Solids() {
    return Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
      .Where(r => r.bounds.size.y > 0.5f && r.bounds.min.y < 2f && r.bounds.size.x < 60f && r.bounds.size.z < 60f)
      .Select(r => r.bounds).ToList();
  }

  static void FillTowns(Transform root) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Journey3D/Towns/Prefabs/Town_Ironfjord.prefab");
    if (prefab == null) { Debug.LogError("Fix Open World: Town_Ironfjord.prefab missing, no buildings added."); return; }
    var source = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
    var houses = source.GetComponentsInChildren<TownBuilding>(true)
      .Where(b => b.name == "House1" || b.name == "House2" || b.name == "MinersBunk").ToArray();

    foreach (var pair in city) {
      if (pair.Key == "West Gate" || pair.Key == "Winthorpe" || pair.Key == "Banyorp Keep") continue;
      var centre = Centre(pair.Key);
      int have = BuildingBounds(centre, 45f).Count;
      if (have >= MinBuildings || houses.Length == 0) continue;

      var group = new GameObject(pair.Key + " Houses").transform;
      group.SetParent(root, false);
      var solids = Solids();
      int added = 0;
      for (float radius = 16f; radius <= 40f && have + added < MinBuildings; radius += 8f)
        for (int angle = 20; angle < 380 && have + added < MinBuildings; angle += 30) {
          var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
          var at = centre + dir * radius;
          var space = new Bounds(at + Vector3.up * 2f, new Vector3(11f, 3f, 11f));
          if (solids.Any(s => s.Intersects(space))) continue;
          var copy = Object.Instantiate(houses[added % houses.Length].gameObject, group);
          copy.name = "AddedHouse" + (added + 1);
          copy.transform.position = at;
          copy.transform.rotation = Quaternion.LookRotation(dir); // front (-Z) faces the centre
          copy.GetComponent<TownBuilding>().buildingId = pair.Key + "_" + copy.name;
          solids.Add(space);
          added++;
        }
      Debug.Log("Fix Open World: " + pair.Key + " had " + have + " buildings, added " + added + ".", group);
      if (have + added < MinBuildings) Debug.LogWarning("Fix Open World: " + pair.Key + " is still short of " + MinBuildings + "; no free space.");
    }
    Object.DestroyImmediate(source);
  }

  // ---------- roads ----------

  static float Ground(Vector3 p) {
    foreach (var t in Terrain.activeTerrains) {
      var local = p - t.transform.position;
      var size = t.terrainData.size;
      if (local.x >= 0f && local.x <= size.x && local.z >= 0f && local.z <= size.z)
        return t.SampleHeight(p) + t.transform.position.y;
    }
    return -8f; // off the land
  }

  // The point where a road meets a town: its nearest gate, or the centre if it has none.
  static List<Vector3> Entrance(string name, Vector3 toward) {
    var t = Find(city[name].Centre ?? city[name].Root);
    if (name == "Winthorpe") {
      var mouth = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(c => c.name == "Reach winthorpe_valley_gate");
      if (mouth != null) return new List<Vector3> { mouth.position };
    }
    var gate = t.GetComponentsInChildren<TownGate>(true)
      .OrderBy(g => Vector3.Distance(g.transform.position, toward)).FirstOrDefault();
    if (gate == null) {
      // Older town layouts have plain gate objects without a TownGate component.
      var plain = t.Find("Gates");
      var nearest = plain == null ? null : plain.Cast<Transform>().OrderBy(g => Vector3.Distance(g.position, toward)).FirstOrDefault();
      if (nearest == null) return new List<Vector3> { Centre(name) };
      var outward = nearest.position - Centre(name);
      outward.y = 0f;
      return new List<Vector3> { nearest.position, nearest.position + outward.normalized * 7f };
    }
    return new List<Vector3> { gate.transform.position, gate.transform.position + gate.transform.forward * 7f };
  }

  static List<List<Vector3>> BuildRoads(Transform root) {
    var sites = GameObject.Find("WorldSites");
    if (sites != null)
      foreach (var t in sites.GetComponentsInChildren<Transform>(true).Where(c => c.name.StartsWith("Road_")).ToArray())
        Object.DestroyImmediate(t.gameObject);

    int w = Mathf.CeilToInt(mapSize.x / Cell), h = Mathf.CeilToInt(mapSize.y / Cell);
    var origin = mapCentre - new Vector3(mapSize.x * 0.5f, 0f, mapSize.y * 0.5f);
    var solids = Solids();
    var cost = new float[w * h];
    for (int x = 0; x < w; x++)
      for (int z = 0; z < h; z++) {
        var p = origin + new Vector3((x + 0.5f) * Cell, 0f, (z + 0.5f) * Cell);
        float y = Ground(p);
        float c = 1f + Mathf.Abs(Ground(p + Vector3.right * Cell) - y) + Mathf.Abs(Ground(p + Vector3.forward * Cell) - y);
        if (y < -1f) c += 40f; // water
        var probe = new Bounds(new Vector3(p.x, 1f, p.z), new Vector3(RoadWidth, 2f, RoadWidth));
        if (solids.Any(s => s.Intersects(probe))) c += 60f;
        cost[x + z * w] = c;
      }

    System.Func<Vector3, int> index = p =>
      Mathf.Clamp((int)((p.x - origin.x) / Cell), 0, w - 1) + Mathf.Clamp((int)((p.z - origin.z) / Cell), 0, h - 1) * w;

    var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Road.mat");
    var lines = new List<List<Vector3>>();
    for (int r = 0; r < Links.Length; r++) {
      var link = Links[r];
      if (!city.ContainsKey(link[0]) || !city.ContainsKey(link[1])) continue;
      var a = Entrance(link[0], Centre(link[1]));
      var b = Entrance(link[1], Centre(link[0]));
      var path = Path(cost, w, h, index(a[a.Count - 1]), index(b[b.Count - 1]));

      var points = new List<Vector3>(a);
      for (int i = 3; i < path.Count - 3; i += 3)
        points.Add(origin + new Vector3((path[i] % w + 0.5f) * Cell, 0f, (path[i] / w + 0.5f) * Cell));
      b.Reverse();
      points.AddRange(b);
      foreach (int i in path) cost[i] = 0.4f; // later roads join this one instead of running beside it

      var line = WorldRoadsBuilder.Smooth(points);
      lines.Add(line);

      var drawn = line.Select(p => new Vector3(p.x, Mathf.Max(Ground(p), 0f), p.z)).ToList();
      var mesh = WorldRoadsBuilder.Ribbon(drawn, 0.12f + r * 0.002f);
      string asset = Folder + "/WorldFixRoad_" + r + ".asset";
      AssetDatabase.DeleteAsset(asset);
      AssetDatabase.CreateAsset(mesh, asset);
      var go = new GameObject("Road " + link[0] + " to " + link[1]);
      go.transform.SetParent(root, false);
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }
    return lines;
  }

  // Cheapest path over the grid, 8 directions.
  static List<int> Path(float[] cost, int w, int h, int from, int to) {
    var best = Enumerable.Repeat(float.MaxValue, w * h).ToArray();
    var back = new int[w * h];
    var open = new SortedSet<(float, int)>();
    best[from] = 0f;
    open.Add((0f, from));
    while (open.Count > 0) {
      var cur = open.Min;
      open.Remove(cur);
      int i = cur.Item2;
      if (i == to) break;
      for (int dx = -1; dx <= 1; dx++)
        for (int dz = -1; dz <= 1; dz++) {
          int x = i % w + dx, z = i / w + dz;
          if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= w || z >= h) continue;
          int n = x + z * w;
          float d = best[i] + cost[n] * (dx != 0 && dz != 0 ? 1.414f : 1f);
          if (d >= best[n]) continue;
          open.Remove((best[n], n));
          best[n] = d;
          back[n] = i;
          open.Add((d, n));
        }
    }
    var path = new List<int> { to };
    while (path[path.Count - 1] != from) path.Add(back[path[path.Count - 1]]);
    path.Reverse();
    return path;
  }

  // ---------- walls ----------

  static void BuildWalls(Transform root, List<List<Vector3>> roads) {
    var wall = AssetDatabase.LoadAssetAtPath<GameObject>(Synty + "SM_Bld_Base_Wall_01.prefab");
    if (wall == null) { Debug.LogError("Fix Open World: Synty wall prefab missing, no walls added."); return; }

    foreach (var name in NeedWalls) {
      if (!city.ContainsKey(name)) continue;
      var houses = BuildingBounds(Centre(name), 45f);
      if (houses.Count == 0) continue;
      var box = houses[0];
      foreach (var b in houses) box.Encapsulate(b);
      box.Expand(new Vector3(12f, 0f, 12f));

      var group = new GameObject(name + " Walls").transform;
      group.SetParent(root, false);
      var corners = new[] {
        new Vector3(box.min.x, 0f, box.min.z), new Vector3(box.max.x, 0f, box.min.z),
        new Vector3(box.max.x, 0f, box.max.z), new Vector3(box.min.x, 0f, box.max.z) };
      var solids = Solids();

      for (int side = 0; side < 4; side++) {
        Vector3 a = corners[side], d = corners[(side + 1) % 4] - a;
        int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 2.5f));
        float step = d.magnitude / n;
        d.Normalize();
        float yaw = Mathf.Atan2(d.z, -d.x) * Mathf.Rad2Deg; // the piece runs along its local -X
        for (int i = 0; i < n; i++) {
          var mid = a + d * ((i + 0.5f) * step);
          if (roads.Any(line => line.Any(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(mid.x, mid.z)) < 4.5f))) continue;
          if (solids.Any(s => s.Contains(new Vector3(mid.x, 1f, mid.z)))) continue;
          var piece = (GameObject)PrefabUtility.InstantiatePrefab(wall, group);
          piece.transform.position = a + d * (i * step) + Vector3.up * Mathf.Max(Ground(mid), 0f);
          piece.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
          piece.transform.localScale = new Vector3(step / 2.5f, 1f, 1f);
        }
      }
    }
  }

  // ---------- triggers ----------

  static void MoveTriggers() {
    foreach (var pair in city) {
      if (pair.Key == "West Gate" || pair.Key == "Winthorpe" || pair.Key == "Banyorp Keep") continue;
      var t = Find(pair.Value.Root);
      if (t.GetComponent<QuestEventEmitter>() == null) {
        Debug.LogWarning("Fix Open World: " + pair.Key + " has no QuestEventEmitter, left alone.", t);
        continue;
      }
      var box = t.GetComponent<BoxCollider>();
      if (box == null) box = t.gameObject.AddComponent<BoxCollider>();
      box.isTrigger = true;
      var scale = t.lossyScale;
      box.center = t.InverseTransformPoint(Centre(pair.Key) + Vector3.up * 2f);
      box.size = new Vector3(TriggerHalf * 2f / scale.x, 6f / scale.y, TriggerHalf * 2f / scale.z);
    }
  }
}
