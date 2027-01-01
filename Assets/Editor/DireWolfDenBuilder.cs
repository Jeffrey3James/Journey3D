using System.Collections.Generic;
using System.Linq;
using GameModel;
using GameUnity;
using MapsUnity;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Den = GameModel.DireWolfDenModel.Den;
using Steps = GameModel.DireWolfDenModel.Steps;
using Layout = DireWolfDenLayout;

/// <summary>
/// Tools > Journey To The End > Build Dire Wolf Den
/// Remodels DireWolfCave.unity into a cave dungeon from the PolygonDarkFantasy prefabs. The old scenery is switched off,
/// not deleted. Dad's axe, the wolf spawner, the way home and the arrival point are moved into the new front room.
/// Safe to run again: it replaces its own DireWolfDen object. Hand edits inside that object are lost on a rebuild.
/// </summary>
public static class DireWolfDenBuilder {
  const string ScenePath = "Assets/Scenes/DireWolfCave.unity";
  const string Art = "Assets/PolygonDarkFantasy/Prefabs/";
  const string Wolves = "Assets/Journey3D/Prefabs/";
  const string MatDir = "Assets/Journey3D/Materials";
  const string RootName = "DireWolfDen";

  static Transform root;
  static Vector3 origin;
  static System.Random rng;
  static List<string> missing;

  // [MenuItem("Tools/Journey To The End/Build Dire Wolf Den")]
  public static void Build () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    rng = new System.Random(7);          // same cave every build
    missing = new List<string>();

    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var old = all.FirstOrDefault(t => t.name == RootName);
    if (old != null) Object.DestroyImmediate(old.gameObject);
    all.RemoveAll(t => t == null);

    var centre = all.FirstOrDefault(t => t.name == "SceneCenter");
    origin = centre != null ? new Vector3(centre.position.x, 0f, centre.position.z) : Vector3.zero;
    foreach (var t in all)
      if (t.name == "Enviroement" || t.name == "CenterRoom1") t.gameObject.SetActive(false);

    root = new GameObject(RootName).transform;
    root.position = origin;

    BuildShell();
    MoveChapterOne(all);
    BuildGates();
    BuildBraziers();
    BuildStones();
    BuildEncounters();
    Dress();
    Lighting(all);
    MapArea(all);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning("Dire Wolf Den: not found: " + string.Join(", ", missing.Distinct()));
    Debug.Log("Dire Wolf Den built and saved.");
  }

  // ------------------------------------------------------------------ rock and floor

  static void BuildShell () {
    var floorMat = Mat("DenFloor", new Color(0.16f, 0.13f, 0.11f), Color.black);
    var shell = Group("Shell");

    for (int i = 0; i < Layout.Areas.Length; i++) {
      var a = Layout.Areas[i];
      var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
      floor.name = "Floor " + a.name;
      floor.transform.SetParent(shell, false);
      floor.transform.localPosition = new Vector3((a.x0 + a.x1) * 0.5f, -0.5f, (a.z0 + a.z1) * 0.5f);
      floor.transform.localScale = new Vector3(a.x1 - a.x0, 1f, a.z1 - a.z0);
      floor.GetComponent<Renderer>().sharedMaterial = floorMat;
    }

    var rocks = new[] { "Environment/SM_Env_Rock_Cliff_01", "Environment/SM_Env_Rock_Cliff_02", "Environment/SM_Env_Rock_Cliff_03", "Environment/SM_Env_Rock_Cliff_04" };
    foreach (var w in Layout.Walls()) {
      var outward = new Vector3(w.outX, 0f, w.outZ);
      var along = new Vector3(Mathf.Abs(w.outZ), 0f, Mathf.Abs(w.outX));
      var mid = new Vector3(w.x, 0f, w.z);

      // The collider is what stops the player: flat, so nothing snags. The rocks only dress it.
      var wall = new GameObject("Wall").transform;
      wall.SetParent(shell, false);
      wall.localPosition = mid + outward * 0.5f + Vector3.up * 3f;
      var box = wall.gameObject.AddComponent<BoxCollider>();
      box.size = along * (w.length + 1f) + new Vector3(Mathf.Abs(w.outX), 0f, Mathf.Abs(w.outZ)) + Vector3.up * 6f;

      int count = Mathf.Max(1, Mathf.CeilToInt(w.length / 3.5f));
      for (int i = 0; i < count; i++) {
        float t = -w.length * 0.5f + (i + 0.5f) * w.length / count;
        var rock = Place(rocks[rng.Next(rocks.Length)], shell, mid + along * t + outward * 1.6f, rng.Next(360),
                         width: 4.6f, height: 4.5f + (float)rng.NextDouble() * 2f);
        StripColliders(rock);
      }
    }
  }

  // ------------------------------------------------------------------ Chapter 1: the front room

  static void MoveChapterOne (List<Transform> all) {
    var axe = all.Select(t => t.GetComponent<PickAuthoring>()).FirstOrDefault(p => p != null && p.id == "pickup_axe");
    if (axe != null) {
      axe.transform.position = World(-17f, 0.6f, 0f);
      StripColliders(Place("Environment/SM_Env_Rock_01", Group("AxeRest"), new Vector3(-17f, 0f, 0f), 0f, width: 1.2f, height: 0.5f));
    } else Debug.LogError("Dire Wolf Den: Dad's axe (pickup_axe) is not in the scene.");

    var spawner = all.Select(t => t.GetComponent<SpawnerAuthoring>()).FirstOrDefault(s => s != null && s.startWhenFlag == "axe_collected");
    if (spawner != null && spawner.points != null) {
      var spots = new[] { new Vector2(-8, 9), new Vector2(-8, -9), new Vector2(6, 11), new Vector2(6, -11), new Vector2(-18, 10) };
      for (int i = 0; i < spawner.points.Length; i++)
        if (spawner.points[i] != null) {
          var s = spots[i % spots.Length];
          spawner.points[i].position = World(s.x, 0.1f, s.y);
        }
    } else Debug.LogError("Dire Wolf Den: the Chapter 1 wolf spawner is not in the scene.");

    var arrive = all.Select(t => t.GetComponent<SpawnPoint>()).FirstOrDefault(c => c != null);
    if (arrive != null) arrive.transform.SetPositionAndRotation(World(15f, 0.1f, 0f), Quaternion.Euler(0f, -90f, 0f));
    var leave = all.Select(t => t.GetComponent<SceneTransitionTrigger>()).FirstOrDefault(c => c != null);
    if (leave != null) leave.transform.position = World(20.5f, 1f, 0f);
    if (arrive == null || leave == null) Debug.LogError("Dire Wolf Den: the arrival point or the way home is missing.");
  }

  // ------------------------------------------------------------------ gates

  static void BuildGates () {
    var ids = new[] { Den.SealGate, Den.HowlGate, Den.EliteGate, Den.VaultGate, Den.ThroneGate };
    var opensWith = new[] { Steps.BreakSeal, Steps.Elites, Steps.BoneStones, Steps.MiniBoss, Steps.Boss };
    // The howl gate opens when the braziers are solved (the Elites step starts), and so on down the line.

    for (int i = 0; i < ids.Length; i++) {
      var spot = Layout.Gates[i];
      float yaw = spot.alongX ? 90f : 0f;
      var gate = Group("Gate " + ids[i].Value);
      gate.localPosition = new Vector3(spot.x, 0f, spot.z);

      var leaf = new GameObject("Leaf").transform;
      leaf.SetParent(gate, false);
      var mesh = Place("Building/SM_Bld_Gates_Cemetary_01", leaf, Vector3.zero, yaw, width: Layout.PassageWidth, height: 3.5f);
      StripColliders(mesh);

      var blocker = new GameObject("Blocker").AddComponent<BoxCollider>();
      blocker.transform.SetParent(gate, false);
      blocker.center = Vector3.up * 2.5f;
      blocker.size = spot.alongX ? new Vector3(0.6f, 5f, Layout.PassageWidth) : new Vector3(Layout.PassageWidth, 5f, 0.6f);

      var opening = gate.gameObject.AddComponent<OpeningAuthoring>();
      opening.id = ids[i].Value;
      opening.kind = InteractableKind.Gate;
      opening.displayName = i == 0 ? "Sealed Gate" : "Gate";
      opening.prompt = "Open";
      opening.range = 3.5f;
      opening.startsLocked = true;
      opening.autoBrain = false;

      var view = gate.gameObject.AddComponent<OpeningView>();
      view.motion = OpeningView.Motion.Slide;
      view.leaf = leaf;
      view.slideOffset = new Vector3(0f, 4.5f, 0f);
      view.duration = 1.4f;
      view.blockers3D = new Collider[] { blocker };

      var arch = Place("Environment/SM_Env_Rock_Cliff_Arch_01", Group("Arches"), new Vector3(spot.x, 0f, spot.z), yaw,
                       width: Layout.PassageWidth + 4f, height: 6.5f);
      StripColliders(arch);

      var sw = gate.gameObject.AddComponent<DenStepSwitch>();
      sw.stepId = opensWith[i].Value;
      sw.unlocksOpening = ids[i].Value;
    }
  }

  // ------------------------------------------------------------------ puzzles

  static void BuildBraziers () {
    var group = Group("Puzzle Braziers");
    var puzzle = group.gameObject.AddComponent<DenPuzzleController>();
    puzzle.kind = DenPuzzleController.Kind.BrazierOrder;
    puzzle.stepId = Steps.HowlBraziers.Value;

    var spots = new[] { new Vector3(-9, 0, 29), new Vector3(9, 0, 29), new Vector3(9, 0, 41), new Vector3(-9, 0, 41) };
    var skulls = new[] { 3, 1, 4, 2 };   // the clue: light them from fewest skulls to most
    puzzle.order = Enumerable.Range(0, spots.Length).OrderBy(i => skulls[i]).ToArray();
    puzzle.glows = new GameObject[spots.Length];

    for (int i = 0; i < spots.Length; i++) {
      var piece = Group("Brazier " + i, group);
      piece.localPosition = spots[i];
      Place("Props/SM_Prop_Brazier_01", piece, Vector3.zero, 0f, width: 1.3f, height: 1.3f);
      puzzle.glows[i] = Glow(piece, new Vector3(0f, 1.6f, 0f), new Color(1f, 0.5f, 0.1f));
      for (int s = 0; s < skulls[i]; s++)
        StripColliders(Place("Props/SM_Prop_Skull_01", piece, new Vector3((s - (skulls[i] - 1) * 0.5f) * 0.55f, 0f, -1.4f), 180f, width: 0.4f, height: 0.4f));
      Piece(piece, puzzle, i, "den_brazier_" + i, "Light");
    }
  }

  static void BuildStones () {
    var group = Group("Puzzle Stones");
    var puzzle = group.gameObject.AddComponent<DenPuzzleController>();
    puzzle.kind = DenPuzzleController.Kind.StoneRing;
    puzzle.stepId = Steps.BoneStones.Value;
    puzzle.startMask = 23;               // one stone dark; three touches solve it
    puzzle.glows = new GameObject[5];

    var middle = new Vector3(-34, 0, 66);
    StripColliders(Place("Props/SM_Prop_Skull_Pile_01", group, middle, 0f, width: 2f, height: 1.2f));
    for (int i = 0; i < 5; i++) {
      float a = i * Mathf.PI * 2f / 5f;
      var piece = Group("Stone " + i, group);
      piece.localPosition = middle + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 6f;
      Place("Environment/SM_Env_Rock_02", piece, Vector3.zero, rng.Next(360), width: 1.3f, height: 1.4f);
      puzzle.glows[i] = Glow(piece, new Vector3(0f, 1.9f, 0f), new Color(0.3f, 1f, 0.5f));
      Piece(piece, puzzle, i, "den_stone_" + i, "Touch");
    }
  }

  static void Piece (Transform at, DenPuzzleController puzzle, int index, string id, string prompt) {
    var p = at.gameObject.AddComponent<DenPieceAuthoring>();
    p.puzzle = puzzle;
    p.index = index;
    p.id = id;
    p.kind = InteractableKind.ItemInteractable;
    p.prompt = prompt;
    p.range = 2.2f;
    p.autoBrain = false;
  }

  // ------------------------------------------------------------------ fights

  static void BuildEncounters () {
    Encounter("Pack Den Fight", Steps.Elites.Value,
      ("DireWolf_Elite", new Vector3(-6, 0.1f, 70)), ("DireWolf_Elite", new Vector3(6, 0.1f, 70)),
      ("DireWolf", new Vector3(-9, 0.1f, 62)), ("DireWolf", new Vector3(9, 0.1f, 62)), ("DireWolf", new Vector3(0, 0.1f, 74)));
    Encounter("Guard's Watch Fight", Steps.MiniBoss.Value, ("DireWolf_MiniBoss", new Vector3(-70, 0.1f, 68)));
    Encounter("Alpha Fight", Steps.Boss.Value, ("DireWolf_Boss", new Vector3(-67, 0.1f, 112)));
  }

  static void Encounter (string name, string step, params (string prefab, Vector3 at)[] enemies) {
    var group = Group(name);
    var list = new List<GameObject>();
    foreach (var e in enemies) {
      var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Wolves + e.prefab + ".prefab");
      if (prefab == null) { missing.Add(e.prefab); continue; }
      var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
      go.transform.localPosition = e.at;
      go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
      go.SetActive(false);               // DenStepSwitch wakes it
      list.Add(go);
    }
    var sw = group.gameObject.AddComponent<DenStepSwitch>();
    sw.stepId = step;
    sw.wake = list.ToArray();
  }

  // ------------------------------------------------------------------ dressing and light

  static void Dress () {
    var group = Group("Dressing");
    var clutter = new[] { "Props/SM_Prop_Bone_Pile_01", "Props/SM_Prop_Bone_Pile_02", "Props/SM_Prop_Bones_Rotten_01", "Environment/SM_Env_Rocks_Small_01" };

    // Bones and rubble hug the walls so the fighting space stays clear.
    foreach (var a in Layout.Areas) {
      if (a.x1 - a.x0 < 10 || a.z1 - a.z0 < 10) continue;      // passages
      for (int i = 0; i < 14; i++) {
        bool xSide = i % 2 == 0;
        float x = xSide ? (i % 4 == 0 ? a.x0 + 1.5f : a.x1 - 1.5f) : Mathf.Lerp(a.x0 + 2, a.x1 - 2, (float)rng.NextDouble());
        float z = xSide ? Mathf.Lerp(a.z0 + 2, a.z1 - 2, (float)rng.NextDouble()) : (i % 4 == 1 ? a.z0 + 1.5f : a.z1 - 1.5f);
        if (Mathf.Abs(x) < 4f && a.name.StartsWith("1") == false) continue;    // keep passage mouths open
        if (a.name.StartsWith("1") && x > a.x1 - 6) continue;                  // keep the entrance open
        StripColliders(Place(clutter[rng.Next(clutter.Length)], group, new Vector3(x, 0f, z), rng.Next(360), width: 1.6f, height: 1f));
      }
      // A warm light in two opposite corners.
      Torch(group, new Vector3(a.x0 + 2.5f, 0f, a.z0 + 2.5f));
      Torch(group, new Vector3(a.x1 - 2.5f, 0f, a.z1 - 2.5f));
    }

    // The Alpha's throne.
    Place("Props/SM_Prop_Altar_Table_01", group, new Vector3(-67, 0, 119), 0f, width: 4f, height: 1.5f);
    Place("Props/SM_Prop_Gargoyle_Statue_01", group, new Vector3(-73, 0, 119), 180f, width: 2.5f, height: 4f);
    Place("Props/SM_Prop_Gargoyle_Statue_01", group, new Vector3(-61, 0, 119), 180f, width: 2.5f, height: 4f);
    foreach (var x in new[] { -78f, -56f })
      StripColliders(Place("Props/SM_Prop_Skull_Pile_03", group, new Vector3(x, 0f, 116f), rng.Next(360), width: 3f, height: 2f));
  }

  static void Torch (Transform parent, Vector3 at) {
    var torch = Group("Torch", parent);
    torch.localPosition = at;
    StripColliders(Place("Props/SM_Prop_Brazier_01", torch, Vector3.zero, 0f, width: 0.8f, height: 1f));
    var light = Glow(torch, new Vector3(0f, 2f, 0f), new Color(1f, 0.6f, 0.3f)).GetComponent<Light>();
    light.range = 16f;
    light.gameObject.SetActive(true);
  }

  static GameObject Glow (Transform parent, Vector3 at, Color colour) {
    var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
    glow.name = "Glow";
    Object.DestroyImmediate(glow.GetComponent<Collider>());
    glow.transform.SetParent(parent, false);
    glow.transform.localPosition = at;
    glow.transform.localScale = Vector3.one * 0.3f;
    glow.GetComponent<Renderer>().sharedMaterial = Mat("DenGlow_" + ColorUtility.ToHtmlStringRGB(colour), colour, colour * 2f);
    var light = glow.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = colour;
    light.range = 8f;
    light.intensity = 3f;
    return glow;
  }

  // RenderSettings belong to this scene; they show when it is the active scene.
  static void Lighting (List<Transform> all) {
    foreach (var t in all) {
      var l = t.GetComponent<Light>();
      if (l != null && l.type == LightType.Directional) { l.intensity = 0.25f; l.color = new Color(0.6f, 0.65f, 0.8f); }
    }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.24f, 0.22f, 0.24f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = new Color(0.03f, 0.025f, 0.035f);
    RenderSettings.fogStartDistance = 18f;
    RenderSettings.fogEndDistance = 60f;
  }

  // The old map picture no longer matches, so it is cleared and the area resized.
  static void MapArea (List<Transform> all) {
    var area = all.Select(t => t.GetComponent<MapAreaAuthoring>()).FirstOrDefault(a => a != null);
    if (area == null) return;
    area.transform.position = origin + new Vector3(-32f, 0f, 54f);
    var so = new SerializedObject(area);
    so.FindProperty("size").vector2Value = new Vector2(116f, 148f);
    so.FindProperty("centreOffset").vector2Value = Vector2.zero;
    so.FindProperty("art").objectReferenceValue = null;
    so.ApplyModifiedPropertiesWithoutUndo();
  }

  // ------------------------------------------------------------------ helpers

  static Vector3 World (float x, float y, float z) { return origin + new Vector3(x, y, z); }

  static Transform Group (string name, Transform parent = null) {
    var p = parent != null ? parent : root;
    var existing = parent == null ? p.Find(name) : null;
    if (existing != null) return existing;
    var t = new GameObject(name).transform;
    t.SetParent(p, false);
    return t;
  }

  /// <summary>Puts a pack prefab down, stretched to the given size, standing on the floor and centred on 'at'.</summary>
  static GameObject Place (string path, Transform parent, Vector3 at, float yaw, float width, float height) {
    var holder = new GameObject(System.IO.Path.GetFileName(path));
    holder.transform.SetParent(parent, false);
    holder.transform.localPosition = at;

    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Art + path + ".prefab");
    if (prefab == null) { missing.Add(path); return holder; }
    var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
    model.transform.localPosition = Vector3.zero;
    model.transform.localRotation = Quaternion.identity;

    var renderers = model.GetComponentsInChildren<Renderer>();
    if (renderers.Length == 0) return holder;
    var b = BoundsOf(renderers);
    if (b.size.z > b.size.x) {           // long side along x before turning, so 'yaw' means the same for every mesh
      model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
      b = BoundsOf(renderers);
    }
    float wide = width / Mathf.Max(0.01f, b.size.x);
    float tall = height / Mathf.Max(0.01f, b.size.y);
    holder.transform.localScale = new Vector3(wide, tall, wide);
    b = BoundsOf(renderers);
    var foot = new Vector3(b.center.x, b.min.y, b.center.z);
    model.transform.position += holder.transform.position - foot;
    holder.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
    return holder;
  }

  static Bounds BoundsOf (Renderer[] renderers) {
    var b = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
    return b;
  }

  static void StripColliders (GameObject go) {
    foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
  }

  static Material Mat (string name, Color colour, Color emission) {
    var path = MatDir + "/" + name + ".mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat != null) return mat;
    System.IO.Directory.CreateDirectory(MatDir);
    AssetDatabase.Refresh();
    var shader = Shader.Find("Universal Render Pipeline/Lit");
    if (shader == null) shader = Shader.Find("Standard");
    mat = new Material(shader) { color = colour };
    if (emission != Color.black) {
      mat.EnableKeyword("_EMISSION");
      mat.SetColor("_EmissionColor", emission);
    }
    AssetDatabase.CreateAsset(mat, path);
    return mat;
  }
}
