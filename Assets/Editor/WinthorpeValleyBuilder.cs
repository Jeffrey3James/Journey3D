using System.Collections.Generic;
using System.Linq;
using GameModel;
using GameUnity;
using Journey3D.Towns;
using Journey3D.Towns.EditorTools;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Location = GameModel.WinthorpeModel.Location;

/// <summary>
/// Tools > Journey To The End > Build Winthorpe Valley
/// A walled valley in OpenWorld: rock slopes and peaks on three sides, one way in from the north, the town on the floor,
/// and the Burgomaster's quarters on a raised shelf at the far end.
/// Everything is laid out in valley space: +Z runs from the mouth to the head, 0,0 is the map marker.
/// Safe to run again: it replaces its own WinthorpeValley object. Hand edits inside that object are lost on a rebuild.
/// </summary>
public static class WinthorpeValleyBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string RootName = "WinthorpeValley";
  const string Folder = "Assets/Journey3D/World";
  const string Gen = "Assets/Synty/PolygonGeneric/Prefabs/";
  const string Dark = "Assets/PolygonDarkFantasy/Prefabs/";

  // Shape of the valley, in metres.
  const float MouthZ = -55f, HeadZ = 50f;
  const float MouthHalf = 9f, FloorHalf = 27f, HeadHalf = 22f;
  const float ShelfHeight = 4f;

  static Transform root;
  static System.Random rng;
  static List<string> missing;
  static Vector3 den;          // A-11 in valley space; kept clear

  // [MenuItem("Tools/Journey To The End/Build Winthorpe Valley")]
  public static void Build () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Winthorpe: OpenWorld has no MapAreaAuthoring, so map sites cannot be placed."); return; }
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
    rng = new System.Random(23);          // same valley every build
    missing = new List<string>();

    Vector3 origin = Site(Location.WinthorpeGate.Value);
    // The valley runs south-south-west, along the road on the map.
    Quaternion turn = Quaternion.LookRotation(new Vector3(-0.46f, 0f, -0.89f));
    den = Quaternion.Inverse(turn) * (Site("den_a11") - origin);

    var kit = BuildTown();      // built at 0,0 and moved with the valley root below
    BuildLand();
    BuildRocksAndPeaks();
    BuildBarrier();
    BuildTrees();

    foreach (var missed in kit.Missing) missing.Add(missed);
    root.SetPositionAndRotation(origin, turn);
    BuildApproach();

    EditorSceneManager.MarkSceneDirty(scene);
    AssetDatabase.SaveAssets();
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning("Winthorpe: not found: " + string.Join(", ", missing.Distinct()));
    Debug.Log("Winthorpe Valley built and saved.", root);
  }

  // ------------------------------------------------------------------ shape

  /// <summary>Half the width of the flat floor at distance z along the valley.</summary>
  static float HalfWidth (float z) {
    if (z < -30f) return Mathf.Lerp(MouthHalf, FloorHalf, Mathf.InverseLerp(MouthZ, -30f, z));
    if (z > 30f) return Mathf.Lerp(FloorHalf, HeadHalf, Mathf.InverseLerp(30f, HeadZ, z));
    return FloorHalf;
  }

  /// <summary>How far outside the floor a point is. 0 on the floor.</summary>
  static float Outside (float x, float z) {
    float dx = Mathf.Max(0f, Mathf.Abs(x) - HalfWidth(z));
    float dz = Mathf.Max(0f, z - HeadZ);
    return Mathf.Sqrt(dx * dx + dz * dz);
  }

  static float Height (float x, float z) {
    float d = Outside(x, z);
    // Steep foot (too steep to walk), a crest at 18 m, then down to the plain at 30 m.
    float wall = d <= 8f ? d * 1.5f
               : d <= 18f ? 12f + (d - 8f)
               : Mathf.Max(0f, 22f * (30f - d) / 12f);
    wall *= 0.75f + 0.5f * Mathf.PerlinNoise(x * 0.09f + 40f, z * 0.09f + 40f);
    wall *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MouthZ - 8f, MouthZ + 7f, z));

    // The shelf at the head. A ramp up the middle is the only way onto it.
    float rise = Mathf.Abs(x) < 5f ? Mathf.InverseLerp(24f, 34f, z) : Mathf.InverseLerp(32f, 34f, z);
    return wall + rise * ShelfHeight * Mathf.Clamp01(1f - d / 18f);
  }

  static void BuildLand () {
    const float step = 2.5f;
    var verts = new List<Vector3>();
    var tris = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };   // grass, rock, snow, path

    for (float x = -60f; x < 60f; x += step)
      for (float z = -65f; z < 82.5f; z += step) {
        Vector3 P (float px, float pz) => new Vector3(px, Height(px, pz), pz);
        var a = P(x, z); var b = P(x, z + step); var c = P(x + step, z); var d = P(x + step, z + step);
        Triangle(a, b, c);
        Triangle(c, b, d);
      }

    void Triangle (Vector3 a, Vector3 b, Vector3 c) {
      float top = Mathf.Max(a.y, b.y, c.y);
      if (top < 0.02f) return;           // the scene's own ground shows here
      Vector3 mid = (a + b + c) / 3f;
      int kind = Mathf.Abs(mid.x) < 3f && mid.z < 36f ? 3 : mid.y > 17f ? 2 : mid.y > 5f ? 1 : 0;
      foreach (var v in new[] { a, b, c }) { tris[kind].Add(verts.Count); verts.Add(v); }   // own vertices: flat shading
    }

    var mesh = new Mesh { name = "WinthorpeValley", indexFormat = IndexFormat.UInt32 };
    mesh.SetVertices(verts);
    mesh.subMeshCount = 4;
    for (int i = 0; i < 4; i++) mesh.SetTriangles(tris[i], i);
    mesh.RecalculateNormals();
    mesh.RecalculateBounds();

    if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Journey3D", "World");
    string path = Folder + "/WinthorpeValley.asset";
    AssetDatabase.DeleteAsset(path);
    AssetDatabase.CreateAsset(mesh, path);

    var land = Group("Land", root);
    land.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
    land.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] {
      Mat("ValleyGrass", new Color(0.29f, 0.36f, 0.20f)), Mat("ValleyRock", new Color(0.33f, 0.31f, 0.29f)),
      Mat("ValleySnow", new Color(0.84f, 0.86f, 0.89f)), Mat("ValleyPath", new Color(0.36f, 0.25f, 0.17f)),
    };
    land.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
  }

  // ------------------------------------------------------------------ rock, peaks, trees

  static bool NearDen (float x, float z, float room) { return new Vector2(x - den.x, z - den.z).magnitude < room; }

  /// <summary>Points around the outline of the floor, pushed out by 'd' metres.</summary>
  static IEnumerable<Vector2> Around (float d, float spacing) {
    for (float z = MouthZ; z <= HeadZ; z += spacing) {
      yield return new Vector2(-HalfWidth(z) - d, z);
      yield return new Vector2(HalfWidth(z) + d, z);
    }
    for (float x = -HeadHalf; x <= HeadHalf; x += spacing) yield return new Vector2(x, HeadZ + d);
  }

  static void BuildRocksAndPeaks () {
    var rocks = Group("Cliffs", root);
    foreach (var p in Around(2f, 6f)) {
      if (NearDen(p.x, p.y, 10f)) continue;
      Place(Dark + "Environment/SM_Env_Rock_Cliff_0" + (1 + rng.Next(4)), rocks,
            new Vector3(p.x, Height(p.x, p.y) - 2.5f, p.y), rng.Next(360), 6f, 5f + (float)rng.NextDouble() * 4f);
    }
    // Cliff face under the shelf, either side of the ramp.
    for (float x = 8f; x <= HeadHalf; x += 4.5f)
      foreach (var sx in new[] { -x, x })
        Place(Dark + "Environment/SM_Env_Rock_Cliff_0" + (1 + rng.Next(4)), rocks, new Vector3(sx, -0.5f, 33f), rng.Next(360), 4.5f, 4.8f);

    var peaks = Group("Peaks", root);
    foreach (var p in Around(20f, 17f)) {
      if (p.y < MouthZ + 12f || NearDen(p.x, p.y, 22f)) continue;
      Place(Gen + "Environment/SM_Gen_Env_Mountain_0" + (1 + rng.Next(3)), peaks,
            new Vector3(p.x, Height(p.x, p.y) * 0.45f, p.y), rng.Next(360), 24f, 18f + (float)rng.NextDouble() * 10f);
    }
    // A shoulder of rock on each side of the mouth, so the way in reads as a gap.
    foreach (var sx in new[] { -1f, 1f })
      Place(Gen + "Environment/SM_Gen_Env_Mountain_03", peaks, new Vector3(sx * 30f, 0f, MouthZ + 4f), sx * 40f, 26f, 20f);
  }

  static void BuildTrees () {
    var trees = Group("Pines", root);
    var prefabs = new[] { "SM_Gen_Env_Tree_Pine_01", "SM_Gen_Env_Tree_Pine_02", "SM_Gen_Env_Tree_Pine_03" };
    foreach (var d in new[] { 5f, 10f, 14f })
      foreach (var p in Around(d, 5f)) {
        float x = p.x + (float)rng.NextDouble() * 3f - 1.5f, z = p.y + (float)rng.NextDouble() * 3f - 1.5f;
        if (rng.NextDouble() < 0.4 || NearDen(x, z, 10f) || z < MouthZ + 4f) continue;
        var prefab = Load(Gen + "Environment/" + prefabs[rng.Next(prefabs.Length)]);
        if (prefab == null) continue;
        var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, trees);
        tree.transform.localPosition = new Vector3(x, Height(x, z) - 0.3f, z);
        tree.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
        tree.transform.localScale = Vector3.one * (0.9f + (float)rng.NextDouble() * 0.5f);
      }
  }

  // Invisible wall along the foot of the slopes, whatever kind of character controller the player uses.
  static void BuildBarrier () {
    var group = Group("Barrier", root);
    var line = new List<Vector3>();
    for (float z = MouthZ; z <= HeadZ; z += 5f) line.Add(new Vector3(-HalfWidth(z) - 1f, 0f, z));
    line.Add(new Vector3(-HeadHalf - 1f, 0f, HeadZ + 1f));
    line.Add(new Vector3(HeadHalf + 1f, 0f, HeadZ + 1f));
    for (float z = HeadZ; z >= MouthZ; z -= 5f) line.Add(new Vector3(HalfWidth(z) + 1f, 0f, z));
    for (int i = 0; i + 1 < line.Count; i++) Wall(group, line[i], line[i + 1], 0f, 14f);

    // The shelf edge either side of the ramp, and the ramp's two sides.
    foreach (var sx in new[] { -1f, 1f }) {
      Wall(group, new Vector3(sx * 5.2f, 0f, 32.5f), new Vector3(sx * (HeadHalf + 4f), 0f, 32.5f), 0f, ShelfHeight + 1f);
      Wall(group, new Vector3(sx * 5.2f, 0f, 25f), new Vector3(sx * 5.2f, 0f, 32.5f), 0f, ShelfHeight + 1f);
    }
  }

  static void Wall (Transform parent, Vector3 a, Vector3 b, float floor, float height) {
    Vector3 along = b - a;
    if (along.sqrMagnitude < 0.01f) return;
    var t = Group("Wall", parent);
    t.localPosition = (a + b) * 0.5f + Vector3.up * (floor + height * 0.5f);
    t.localRotation = Quaternion.LookRotation(along);
    t.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.6f, height, along.magnitude + 0.6f);
  }

  // ------------------------------------------------------------------ the town

  static TownKit BuildTown () {
    var k = new TownKit(31);
    k.Root.name = "Winthorpe";
    k.Root.transform.SetParent(root, false);

    k.Road(new Vector3(0f, 0f, -50f), new Vector3(0f, 0f, -2f));
    k.Road(new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 22f));

    var gate = k.Gate("ValleyGate", TownGateKind.Both, new Vector3(0f, 0f, -48f), Vector3.back, 10f, true);
    Reach(Location.WinthorpeGate.Value, gate.transform.position, new Vector3(16f, 6f, 5f), k.Root.transform);

    // Faces the main street.
    Transform House (string id, TownBuildingKind kind, float x, float z, int w, int d, BOpt o) {
      return k.Bld(id, kind, x, z, w, d, TownKit.Face(x, z, 0f, z), o);
    }

    var watch = House("WatchPost", TownBuildingKind.Tower, -12f, -36f, 2, 2, new BOpt { stories = 4, roof = RoofKind.Flat, parapet = true, windows = 0.3f });
    var sylvester = House("SylvesterHouse", TownBuildingKind.House, 16f, -30f, 3, 3, new BOpt());
    var ines = House("InesHouse", TownBuildingKind.House, 17f, -20f, 3, 3, new BOpt { stories = 2 });
    House("House1", TownBuildingKind.House, -18f, -23f, 3, 3, new BOpt { stories = 2 });
    House("Alchemist", TownBuildingKind.Shop, -18f, -7f, 3, 3, new BOpt { windows = 0.6f });
    var shelter = House("Shelter", TownBuildingKind.Barracks, -19f, 12f, 5, 4, new BOpt { stories = 2, large = true });
    House("House2", TownBuildingKind.House, -18f, 23f, 2, 3, new BOpt());
    House("House3", TownBuildingKind.House, 18f, -7f, 3, 3, new BOpt { stories = 2 });
    var school = House("Schoolhouse", TownBuildingKind.House, 19f, 7f, 5, 3, new BOpt { large = true, windows = 0.7f });
    House("House4", TownBuildingKind.House, 18f, 20f, 3, 2, new BOpt());

    int stall = 0;
    foreach (var z in new[] { -17f, -12f, -7f })
      foreach (var x in new[] { -8f, 8f })
        k.Stall("Stall" + (++stall), x, z, TownKit.Face(x, z, 0f, z));

    k.Monument(0f, 4f, 1.6f);      // the Founder's Fountain (a statue: the pack has no fountain)
    k.Prop("Crate_01", 11f, -14f, 15f, 1f); k.Prop("Barrel_Wood_01", 11f, -9f, 0f, 1f); k.Prop("Barrel_Wood_01", -11f, -18f, 0f, 1f);

    // Up the ramp: the Burgomaster's quarters.
    var quarters = k.Bld("BurgomasterQuarters", TownBuildingKind.Keep, 0f, 43f, 6, 4, 0f,
                         new BOpt { stories = 2, roof = RoofKind.Flat, parapet = true, large = true, dbl = true, windows = 0.35f });
    quarters.localPosition += Vector3.up * ShelfHeight;

    k.AnchorAtDoor("WatchPost", TownAnchorRole.Guard, watch, "Watch post");
    k.AnchorAtDoor("Sylvester", TownAnchorRole.Home, sylvester, "Sylvester's door");
    k.AnchorAtDoor("Ines", TownAnchorRole.Home, ines, "The neighbor");
    k.AnchorAtDoor("Shelter", TownAnchorRole.QuestTarget, shelter, "The shelter");
    k.AnchorAtDoor("Schoolhouse", TownAnchorRole.QuestTarget, school, "Schoolhouse");
    k.AnchorAtDoor("Quarters", TownAnchorRole.Keep, quarters, "Burgomaster's quarters");

    Reach(Location.MarketRow.Value, new Vector3(0f, 0f, -12f), new Vector3(22f, 6f, 14f), k.Root.transform);
    Reach(Location.Schoolhouse.Value, Door(school), new Vector3(6f, 6f, 8f), k.Root.transform);
    Reach(Location.WatchPost.Value, Door(watch), new Vector3(7f, 6f, 7f), k.Root.transform);
    Reach(Location.Shelter.Value, Door(shelter), new Vector3(5f, 6f, 6f), k.Root.transform);
    Reach(Location.BurgomasterQuarters.Value, Door(quarters), new Vector3(8f, 6f, 5f), k.Root.transform);

    // Placeholder people, named by their interactable ids. No TalkAuthoring yet (see the README).
    Person("sylvester", Gen + "Characters/SM_Gen_Chr_Peasent_Male_01", Door(sylvester), sylvester);
    Person("ines", Dark + "Characters/SM_Chr_Witch_Female_01", Door(ines), ines);
    Person("marta", Dark + "Characters/SM_Chr_Priest_Female_01", Door(shelter) + new Vector3(1.5f, 0f, -3f), shelter);
    Person("tobias", Dark + "Characters/SM_Chr_Hunter_Male_01", Door(shelter) + new Vector3(1.5f, 0f, -1f), shelter);
    Person("wren", Dark + "Characters/SM_Chr_PlagueDoctor_01", Door(shelter) + new Vector3(1.5f, 0f, 1f), shelter);
    Person("grace", Dark + "Characters/SM_Chr_Hunter_Female_01", Door(shelter) + new Vector3(1.5f, 0f, 3f), shelter);
    Person("bobbi", Dark + "Characters/SM_Chr_Hunter_Female_01", new Vector3(3f, 0f, 4f), null);
    Person("lucille", Dark + "Characters/SM_Chr_Priest_Female_01", Door(quarters), quarters);
    return k;
  }

  static Vector3 Door (Transform building) { return building.GetComponent<TownBuilding>().doorPoint.position; }

  static void Person (string id, string path, Vector3 at, Transform home) {
    var prefab = Load(path);
    if (prefab == null) return;
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
    go.name = id;
    go.transform.localPosition = at;
    go.transform.localRotation = home != null ? home.GetComponent<TownBuilding>().doorPoint.rotation : Quaternion.Euler(0f, 180f, 0f);
  }

  static void Reach (string key, Vector3 at, Vector3 size, Transform parent) {
    var t = Group("Reach " + key, parent);
    t.localPosition = at;
    var box = t.gameObject.AddComponent<BoxCollider>();
    box.isTrigger = true;
    box.center = new Vector3(0f, 2f, 0f);
    box.size = size;
    var emit = t.gameObject.AddComponent<QuestEventEmitter>();
    emit.eventType = ConditionTypes.Reach;
    emit.eventKey = key;
    emit.emitOnTrigger = true;
    emit.onlyForTag = "Player";
    emit.once = false;
  }

  // Road from the existing gravel road down to the valley gate, in world space.
  static void BuildApproach () {
    Vector3 gate = root.TransformPoint(new Vector3(0f, 0f, -49f));
    var line = new[] { new Vector3(-248f, 0f, 3f), new Vector3(-248f, 0f, -40f), new Vector3(-250f, 0f, -62f), gate };
    var group = Group("Approach Road", root);
    var material = Mat("ValleyPath", new Color(0.36f, 0.25f, 0.17f));
    for (int i = 0; i + 1 < line.Length; i++) {
      Vector3 along = line[i + 1] - line[i];
      var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
      piece.name = "Road " + i;
      Object.DestroyImmediate(piece.GetComponent<Collider>());
      piece.transform.SetParent(group, true);
      piece.transform.position = (line[i] + line[i + 1]) * 0.5f + Vector3.up * (0.02f + i * 0.002f);
      piece.transform.rotation = Quaternion.LookRotation(along);
      piece.transform.localScale = new Vector3(4f, 0.04f, along.magnitude + 1.5f);
      piece.GetComponent<Renderer>().sharedMaterial = material;
    }
  }

  // ------------------------------------------------------------------ helpers

  static Transform Group (string name, Transform parent) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  static GameObject Load (string path) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
    if (prefab == null) missing.Add(path);
    return prefab;
  }

  static Material Mat (string name, Color colour) {
    string path = "Assets/Journey3D/Materials/" + name + ".mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat != null) return mat;
    System.IO.Directory.CreateDirectory("Assets/Journey3D/Materials");
    mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
    mat.SetFloat("_Smoothness", 0f);
    AssetDatabase.CreateAsset(mat, path);
    return mat;
  }

  /// <summary>Puts a pack prefab down, stretched to the given size, its base centred on 'at'.</summary>
  static void Place (string path, Transform parent, Vector3 at, float yaw, float width, float height) {
    var prefab = Load(path);
    if (prefab == null) return;
    var holder = Group(System.IO.Path.GetFileName(path), parent);
    holder.localPosition = at;
    var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
    model.transform.localPosition = Vector3.zero;
    model.transform.localRotation = Quaternion.identity;

    var renderers = model.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return;
    var b = BoundsOf(renderers);
    if (b.size.z > b.size.x) {
      model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
      b = BoundsOf(renderers);
    }
    float wide = width / Mathf.Max(0.01f, b.size.x);
    holder.localScale = new Vector3(wide, height / Mathf.Max(0.01f, b.size.y), wide);
    b = BoundsOf(renderers);
    model.transform.position += holder.position - new Vector3(b.center.x, b.min.y, b.center.z);
    holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
    foreach (var c in holder.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // the land and barrier do the blocking
  }

  static Bounds BoundsOf (Renderer[] renderers) {
    var b = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
    return b;
  }
}
