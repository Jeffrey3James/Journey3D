using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameUnity;
using JadedBelles.AI;
using MapsUnity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey To The End > Build Simone's Ranch
/// Grows SimoneProperty to 140 x 140 m, dresses it from PolygonDarkFantasy, swaps the placeholder people and props for
/// prefabs, and hides eight things to find. Run it AFTER Wire Prologue and Set Up Orbs Cutscene.
/// Safe to run again: it replaces its own "RanchLife" object, and hand edits inside that object are lost.
/// All positions are metres from the middle of the Ground object: +x east, +z north.
/// </summary>
public static class SimoneRanchBuilder {
  const string ScenePath = "Assets/Scenes/SimoneProperty.unity";
  const string Art = "Assets/PolygonDarkFantasy/Prefabs/";
  const string FxDir = "Assets/PolygonDarkFantasy/FX/FX_Prefabs/";
  const string Houses = "Assets/Journey3D/Prefabs/Houses/";
  const string Idles = "Assets/Synty/AnimationIdles/";
  const string WalkClip = "Assets/Animations/Locomotion/Polygon/Masculine/Locomotion/Walk/A_Walk_FwdStrafeF_Masc.fbx";
  const string AnimDir = "Assets/Journey3D/Ranch/Animators";
  const string RootName = "RanchLife";
  const string VisualName = "RanchVisual";
  const float Size = 140f;

  // Simone, Carter and Carson use the same prefabs as their actors in the orbs cutscene, read from the scene.
  // These are only used if the cutscene has not been set up.
  const string SyntyChr = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";
  static string simoneChr, carterChr, carsonChr;

  static Transform root;
  static Vector3 centre;
  static Vector3 behindFarmhouse, behindBarn;
  static System.Random rng;
  static List<string> missing;
  static List<Vector3> keepClear;       // x, z, radius: scatter stays out of these

  // [MenuItem("Tools/Journey To The End/Build Simone's Ranch")]
  public static void Build () {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    rng = new System.Random(11);        // same ranch every build
    missing = new List<string>();
    keepClear = new List<Vector3>();

    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var old = all.FirstOrDefault(t => t.name == RootName);
    if (old != null) Object.DestroyImmediate(old.gameObject);
    all.RemoveAll(t => t == null);

    var ground = all.FirstOrDefault(t => t.name == "Ground");
    if (ground == null) { Debug.LogError("Simone's Ranch: there is no 'Ground' object in the scene."); return; }
    centre = ground.position;
    root = new GameObject(RootName).transform;
    root.position = centre;

    ReadCast(all);
    ReserveSpots();
    BuildGround(ground);
    BuildBoundary();
    BuildBuildings();
    BuildYard();
    BuildPaddockAndGarden();
    BuildGraves();
    BuildGrove();
    BuildRockNook();
    BuildSecrets();
    BuildPeople();
    BuildAtmosphere();
    Scatter();
    SwapPlaceholders(all);
    SetUpCast(all);
    ResizeMap(all);
    SimoneFarmSetup.Apply(scene);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    AssetDatabase.SaveAssets();
    if (missing.Count > 0) Debug.LogWarning("Simone's Ranch: not found: " + string.Join(", ", missing.Distinct()));
    Debug.Log("Simone's Ranch built and saved.");
  }

  // ------------------------------------------------------------------ land

  static void ReserveSpots () {
    Keep(0, -2, 12);      // spar yard
    Keep(18.4f, -15.3f, 17);   // orb ring, its cast and both cameras
    Keep(-8, 12, 6);      // arrival point and Simone
    Keep(-10, 6, 3);      // wake-up cutscene camera
    Keep(-18, 18, 5);     // way out
  }

  // The plane stays as the floor you stand on; only its look is replaced by tiles.
  static void BuildGround (Transform ground) {
    ground.localScale = new Vector3(Size / 10f, 1f, Size / 10f);      // a Unity plane is 10 m
    var r = ground.GetComponent<Renderer>();
    if (r != null) r.enabled = false;

    var group = Group("Ground Tiles");
    const int n = 15;
    float tile = Size / n;
    for (int x = 0; x < n; x++)
      for (int z = 0; z < n; z++) {
        float px = -Size / 2f + (x + 0.5f) * tile, pz = -Size / 2f + (z + 0.5f) * tile;
        bool dirt = new Vector2(px, pz + 2f).magnitude < 13f                       // spar yard
                 || (Mathf.Abs(px + 8f) < 6f && pz > 8f && pz < 24f)               // path to the house
                 || (px > 6f && px < 26f && pz > 10f && pz < 24f);                 // barn yard
        Flat(dirt ? "Environment/SM_Env_Ground_Dirt_Flat_01" : "Environment/SM_Env_Ground_Grass_Flat_01",
             group, new Vector3(px, dirt ? 0.02f : 0.01f, pz), tile);
      }
  }

  static void Flat (string path, Transform parent, Vector3 top, float size) {
    var go = Spawn(Art + path + ".prefab", parent);
    if (go == null) return;
    var b = BoundsOf(go);
    if (b.size.x < 0.01f || b.size.z < 0.01f) return;
    go.transform.localScale = new Vector3(size / b.size.x, 1f, size / b.size.z);
    b = BoundsOf(go);
    go.transform.position += centre + top - new Vector3(b.center.x, b.max.y, b.center.z);
    StripColliders(go);
    go.isStatic = true;
  }

  static void BuildBoundary () {
    var fence = Group("Boundary Fence");
    float h = Size / 2f - 3f;
    FenceLine(fence, new Vector2(-h, -h), new Vector2(h, -h));
    FenceLine(fence, new Vector2(-h, h), new Vector2(h, h));
    FenceLine(fence, new Vector2(-h, -h), new Vector2(-h, h));
    FenceLine(fence, new Vector2(h, -h), new Vector2(h, h));

    // Invisible walls, so nobody slips through a gap in the fence art.
    foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) {
      var wall = Group("Edge Wall", fence);
      wall.localPosition = side * (h + 0.5f) + Vector3.up * 3f;
      var box = wall.gameObject.AddComponent<BoxCollider>();
      box.size = Mathf.Abs(side.z) > 0.5f ? new Vector3(Size, 6f, 0.5f) : new Vector3(0.5f, 6f, Size);
    }

    // Dead trees and cliffs beyond the fence, so the edge does not look like the end of the world.
    var back = Group("Backdrop");
    for (int side = 0; side < 4; side++)
      for (float t = -h; t <= h; t += 9f) {
        float o = h + 3.5f + (float)rng.NextDouble() * 2f, a = t + (float)rng.NextDouble() * 3f;
        var p = side == 0 ? new Vector3(a, 0, o) : side == 1 ? new Vector3(a, 0, -o) : side == 2 ? new Vector3(o, 0, a) : new Vector3(-o, 0, a);
        if (rng.Next(3) == 0) Fit("Environment/SM_Env_Rock_Cliff_0" + (1 + rng.Next(4)), back, p, rng.Next(360), 7f, 5f + rng.Next(4));
        else Put("Environment/SM_Env_Tree_Dead_0" + (1 + rng.Next(4)), back, p, rng.Next(360), 1f + (float)rng.NextDouble() * 0.6f);
      }
  }

  static void FenceLine (Transform parent, Vector2 a, Vector2 b) {
    var d = b - a;
    float length = d.magnitude;
    int count = Mathf.Max(1, Mathf.RoundToInt(length / 2.5f));
    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 90f;     // the fence panel runs along its own x
    for (int i = 0; i < count; i++) {
      var p = a + d * ((i + 0.5f) / count);
      Put("Building/SM_Bld_Fence_Cemetary_01", parent, new Vector3(p.x, 0f, p.y), yaw, 1f);
    }
  }

  // ------------------------------------------------------------------ buildings

  static void BuildBuildings () {
    var g = Group("Buildings");
    behindFarmhouse = House(g, "MayorHouse", "Farmhouse", new Vector3(-10, 0, 33), Vector3.back, true);
    behindBarn = House(g, "Stable", "Barn", new Vector3(27, 0, 19), Vector3.left, false);
    House(g, "Smithy", "Forge", new Vector3(-34, 0, -4), Vector3.right, true);
    House(g, "HouseNS_E1", "Hand's Cabin", new Vector3(-40, 0, 30), Vector3.right, true);
    Keep(-10, 33, 12); Keep(27, 19, 11); Keep(-34, -4, 9); Keep(-40, 30, 9);

    Put("Props/SM_Prop_Shed_01", g, new Vector3(-27, 0, -19), 45f, 1f);
    Keep(-27, -19, 4);
  }

  // Your own village houses, turned so their DoorPoint faces 'facing'. Returns a spot just behind the back wall.
  static Vector3 House (Transform parent, string prefab, string label, Vector3 at, Vector3 facing, bool smoke) {
    var go = Spawn(Houses + prefab + ".prefab", parent);
    if (go == null) return at;
    go.name = label;
    go.transform.position = centre + at;
    go.transform.rotation = Quaternion.identity;

    var door = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "DoorPoint");
    var b = BoundsOf(go);
    var out0 = door != null ? door.position - b.center : Vector3.back;
    out0.y = 0f;
    out0 = Mathf.Abs(out0.x) > Mathf.Abs(out0.z) ? new Vector3(Mathf.Sign(out0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(out0.z));
    go.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(out0, facing, Vector3.up), 0f);
    b = BoundsOf(go);
    go.transform.position += new Vector3(centre.x + at.x - b.center.x, 0f, centre.z + at.z - b.center.z);
    b = BoundsOf(go);

    var front = at + facing * ((Mathf.Abs(facing.x) > 0.5f ? b.extents.x : b.extents.z) + 0.8f);
    var side = new Vector3(facing.z, 0, -facing.x);
    Put("Props/SM_Prop_Barrel_01", parent, front + side * 2.2f, rng.Next(360), 1f);
    Put("Props/SM_Prop_Crate_01", parent, front - side * 2.4f, rng.Next(360), 1f);
    Lantern(parent, front + side * 1.4f);
    if (smoke) Fx("FX_Smoke_Small_01", parent, new Vector3(at.x, b.max.y - centre.y, at.z));
    return at - facing * ((Mathf.Abs(facing.x) > 0.5f ? b.extents.x : b.extents.z) + 0.7f);
  }

  // ------------------------------------------------------------------ places

  static void BuildYard () {
    var g = Group("Yard");
    // Spar posts, with wide gaps to walk through.
    for (int i = 0; i < 16; i++) {
      if (i % 4 == 0) continue;
      float a = i * Mathf.PI * 2f / 16f;
      Fit("Props/SM_Prop_Post_01", g, new Vector3(Mathf.Sin(a) * 10.5f, 0, Mathf.Cos(a) * 10.5f - 2f), i * 22.5f, 0.5f, 1.3f);
    }
    Put("Props/SM_Prop_Rack_Weapon_01", g, new Vector3(-11, 0, 1), 90f, 1f);
    Put("Props/SM_Prop_Well_01", g, new Vector3(3, 0, 23), 0f, 1f);
    Keep(3, 23, 3);
    Put("Vehicles/SM_Veh_Wagon_01", g, new Vector3(25, 0, 30), 80f, 1f);
    Keep(25, 30, 4);

    // Fire circle.
    Put("Props/SM_Prop_Campfire_Setup_01", g, new Vector3(-23, 0, 12), 0f, 1f);
    Fx("FX_Fire_01", g, new Vector3(-23, 0.2f, 12));
    Glow(g, new Vector3(-23, 1.2f, 12), 12f, 3f);
    Put("Props/SM_Prop_Stool_Bar_01", g, new Vector3(-23, 0, 14), 0f, 1f);
    Put("Props/SM_Prop_Table_Small_01", g, new Vector3(-25.5f, 0, 12), 0f, 1f);
    Put("Props/SM_Prop_Mug_Beer_01", g, new Vector3(-25.5f, 1f, 12), 0f, 1f);
    Keep(-23, 12, 4);

    // Frame the way out.
    Lantern(g, new Vector3(-20.5f, 0, 18));
    Lantern(g, new Vector3(-15.5f, 0, 18));
  }

  static void BuildPaddockAndGarden () {
    var paddock = Group("Paddock");
    FenceLine(paddock, new Vector2(14, 36), new Vector2(42, 36));
    FenceLine(paddock, new Vector2(14, 52), new Vector2(42, 52));
    FenceLine(paddock, new Vector2(42, 36), new Vector2(42, 52));
    FenceLine(paddock, new Vector2(14, 36), new Vector2(14, 42));
    FenceLine(paddock, new Vector2(14, 46), new Vector2(14, 52));      // gap = gate
    for (int i = 0; i < 6; i++)
      Put("Props/SM_Prop_Sack_0" + (1 + i % 5), paddock, new Vector3(37 + i % 3, 0, 39 + i / 3), rng.Next(360), 1f);
    Put("Props/SM_Prop_Barrel_Open_01", paddock, new Vector3(24, 0, 49), 0f, 1f);
    Put("Props/SM_Prop_Barrel_Open_01", paddock, new Vector3(25, 0, 49), 30f, 1f);
    Put("Weapons/SM_Wep_Pitchfork_01", paddock, new Vector3(40, 0, 50), 0f, 1f);
    Keep(28, 44, 15);

    var garden = Group("Garden");
    for (int row = 0; row < 5; row++)
      for (int i = 0; i < 9; i++)
        Put("Environment/SM_Env_Plant_Grass_0" + (1 + row % 2), garden,
            new Vector3(-30 + i * 1.6f, 0, -40 + row * 2.4f), rng.Next(360), 0.8f);
    FenceLine(garden, new Vector2(-33, -43), new Vector2(-14, -43));
    FenceLine(garden, new Vector2(-33, -43), new Vector2(-33, -28));
    FenceLine(garden, new Vector2(-14, -43), new Vector2(-14, -28));
    Put("Props/SM_Prop_Pyre_Stake_02", garden, new Vector3(-16, 0, -41), 0f, 1f);     // scarecrow
    Put("Weapons/SM_Wep_Shovel_01", garden, new Vector3(-32, 0, -29), 0f, 1f);
    Keep(-23, -36, 12);
  }

  static void BuildGraves () {
    var g = Group("Family Plot");
    for (int i = 0; i < 6; i++)
      Put("Props/SM_Prop_Tomb_Stone_0" + (1 + i), g, new Vector3(42 + (i % 3) * 3f, 0, -46 - (i / 3) * 4f), 0f, 1f);
    Put("Environment/SM_Env_Tree_Dead_02", g, new Vector3(53, 0, -52), 40f, 1f);
    FenceLine(g, new Vector2(38, -54), new Vector2(52, -54));
    FenceLine(g, new Vector2(38, -54), new Vector2(38, -42));
    Lantern(g, new Vector3(40, 0, -43));
    Keep(45, -48, 10);
  }

  static void BuildGrove () {
    var g = Group("Dead Grove");
    for (int i = 0; i < 26; i++) {
      float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 4f + (float)rng.NextDouble() * 10f;
      Put("Environment/SM_Env_Tree_Dead_0" + (1 + rng.Next(4)), g,
          new Vector3(-49 + Mathf.Sin(a) * d, 0, 50 + Mathf.Cos(a) * d), rng.Next(360), 0.9f + (float)rng.NextDouble() * 0.5f);
    }
    Put("Environment/SM_Env_Tree_Trunk_01", g, new Vector3(-49, 0, 52), 20f, 1f);
    Fx("FX_Fireflies_01", g, new Vector3(-49, 1f, 50));
    Keep(-49, 50, 15);
  }

  // A ring of cliffs with one way in, on the side facing away from the yard.
  static void BuildRockNook () {
    var g = Group("Rock Nook");
    var mid = new Vector3(52, 0, 10);
    for (int i = 0; i < 9; i++) {
      float deg = i * 40f;
      if (i == 2) continue;                 // 80 degrees: the opening, to the east
      var p = mid + Quaternion.Euler(0, deg, 0) * Vector3.forward * 7f;
      Fit("Environment/SM_Env_Rock_Cliff_0" + (1 + i % 4), g, p, deg, 5.2f, 4.5f);
    }
    Lantern(g, mid + new Vector3(8.5f, 0, -3));
    Keep(52, 10, 11);
  }

  // ------------------------------------------------------------------ hidden things

  // Each is a small object with a "Search" prompt. It vanishes once taken and stays taken in saves.
  static void BuildSecrets () {
    var g = Group("Hidden Things");
    Chest(g, behindFarmhouse + new Vector3(0, 0, 0.5f), 180f);
    Secret(g, "ranch_secret_house", "old_silver", "Props/SM_Prop_Goblet_01", behindFarmhouse + new Vector3(0, 0, -0.2f));
    Secret(g, "ranch_secret_barn", "rabbit_fur", "Props/SM_Prop_Sack_02", behindBarn + new Vector3(0, 0, -2f));
    Put("Props/SM_Prop_Barrel_01", g, behindBarn + new Vector3(0, 0, -0.8f), 0f, 1f);
    Secret(g, "ranch_secret_well", "old_silver", "Props/SM_Prop_Bottle_01", new Vector3(3, 0, 25.2f));   // behind the well
    Secret(g, "ranch_secret_grove", "basic_herb", "Environment/SM_Env_Plant_Fern_01", new Vector3(-49, 0, 53.5f));
    Chest(g, new Vector3(45, 0, -52), 0f);                                                   // behind the graves
    Secret(g, "ranch_secret_grave", "old_silver", "Props/SM_Prop_Scroll_01", new Vector3(45, 0, -51.2f));
    Chest(g, new Vector3(49, 0, 10), 90f);                                                   // inside the rocks
    Secret(g, "ranch_secret_nook", "dire_wolf_pelt", "Props/SM_Prop_Book_01", new Vector3(49.9f, 0, 10));
    Secret(g, "ranch_secret_wagon", "noodle", "Props/SM_Prop_Bowl_01", new Vector3(27, 0, 32.2f));       // by the wagon
    Secret(g, "ranch_secret_garden", "potato", "Props/SM_Prop_Sack_04", new Vector3(-31.5f, 0, -41.5f)); // garden corner
  }

  static void Chest (Transform parent, Vector3 at, float yaw) {
    Put("Props/SM_Prop_Chest_01", parent, at, yaw, 1.2f);
  }

  static void Secret (Transform parent, string id, string item, string prop, Vector3 at) {
    var t = Group(id, parent);
    t.localPosition = at;
    var art = Put(prop, t, at, rng.Next(360), 1f);
    if (art != null) StripColliders(art);

    var pick = t.gameObject.AddComponent<PickAuthoring>();
    pick.id = id;
    pick.itemId = item;
    pick.kind = InteractableKind.ItemInteractable;
    pick.prompt = "Search";
    pick.range = 1.8f;
    pick.once = true;
    pick.autoBrain = false;
    t.gameObject.AddComponent<HideWhenUsed>();
  }

  // ------------------------------------------------------------------ life

  static void BuildPeople () {
    var g = Group("People");
    Stander(g, "Fire Watcher", DarkChr("Hunter_Male"), "A_POLY_IDL_HandsOnHips_Base_Loop_Masc", new Vector3(-21, 0, 12), 270f);
    Stander(g, "Gravedigger", DarkChr("Gravedigger_Male"), "A_POLY_IDL_ArmsFolded_Casual_Loop_Masc", new Vector3(40, 0, -47), 90f);
    Stander(g, "Mourner", DarkChr("Priest_Female"), "A_POLY_IDL_Pray_Standing_Loop_Masc", new Vector3(45, 0, -43.5f), 180f);

    Walker(g, "Ranch Hand", DarkChr("Hunter_Male"),
           new Vector3(15, 0, 13), new Vector3(10, 0, 30), new Vector3(12, 0, 44), new Vector3(20, 0, 33));
    Walker(g, "Night Watch", DarkChr("Gravedigger_Male"),
           new Vector3(-55, 0, -55), new Vector3(0, 0, -55), new Vector3(30, 0, -40), new Vector3(0, 0, -55));
  }

  static void Stander (Transform parent, string name, string chr, string clip, Vector3 at, float yaw) {
    var go = Character(chr, parent, name);
    if (go == null) return;
    go.transform.position = centre + at;
    go.transform.rotation = Quaternion.Euler(0, yaw, 0);
    Animate(go, IdleController(clip));
    var body = go.AddComponent<CapsuleCollider>();
    body.center = Vector3.up * 0.9f;
    body.height = 1.8f;
    body.radius = 0.35f;
    Keep(at.x, at.z, 2);
  }

  static void Walker (Transform parent, string name, string chr, params Vector3[] route) {
    var holder = Group(name, parent);
    holder.localPosition = route[0] + Vector3.up * 0.05f;
    var go = Character(chr, holder, VisualName);
    if (go == null) return;
    Animate(go, LocomotionController());

    var cc = holder.gameObject.AddComponent<CharacterController>();
    cc.center = Vector3.up * 0.9f;
    cc.height = 1.8f;
    cc.radius = 0.35f;

    var points = Group(name + " Route", parent);
    var brain = holder.gameObject.AddComponent<BrainHost>();
    brain.type = BrainType.Patrol;
    brain.walkSpeed = 1.3f;
    brain.waypoints = new Transform[route.Length];
    for (int i = 0; i < route.Length; i++) {
      var p = Group("Point " + i, points);
      p.localPosition = route[i];
      brain.waypoints[i] = p;
      Keep(route[i].x, route[i].z, 2);
    }
    holder.gameObject.AddComponent<RanchLocomotion>().animator = go.GetComponentInChildren<Animator>();
  }

  static string DarkChr (string name) { return Art + "Characters/SM_Chr_" + name + "_01.prefab"; }

  static GameObject Character (string chr, Transform parent, string name) {
    var go = Spawn(chr, parent);
    if (go == null) return null;
    go.name = name;
    StripColliders(go);
    return go;
  }

  static void Animate (GameObject go, RuntimeAnimatorController controller) {
    var a = go.GetComponentInChildren<Animator>();
    if (a == null || a.avatar == null) { missing.Add("Animator with avatar on " + go.name); return; }
    a.runtimeAnimatorController = controller;
    a.applyRootMotion = false;
  }

  static AnimationClip Clip (string path) {
    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    if (clip == null) missing.Add(path);
    return clip;
  }

  static AnimationClip IdleClip (string name) {
    foreach (var guid in AssetDatabase.FindAssets(name + " t:Model", new[] { Idles.TrimEnd('/') })) {
      var path = AssetDatabase.GUIDToAssetPath(guid);
      if (Path.GetFileNameWithoutExtension(path) == name) return Clip(path);
    }
    missing.Add(name);
    return null;
  }

  static AnimatorController NewController (string name, out bool existed) {
    Directory.CreateDirectory(AnimDir);
    AssetDatabase.Refresh();
    var path = AnimDir + "/" + name + ".controller";
    var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    existed = c != null;
    return existed ? c : AnimatorController.CreateAnimatorControllerAtPath(path);
  }

  static AnimatorController IdleController (string clip) {
    var c = NewController("AC_" + clip, out bool existed);
    if (!existed) c.layers[0].stateMachine.AddState("Idle").motion = IdleClip(clip);
    return c;
  }

  static AnimatorController LocomotionController () {
    var c = NewController("AC_RanchWalk", out bool existed);
    if (existed) return c;
    c.AddParameter("Speed", AnimatorControllerParameterType.Float);
    var machine = c.layers[0].stateMachine;
    var idle = machine.AddState("Idle");
    var walk = machine.AddState("Walk");
    idle.motion = IdleClip("A_POLY_IDL_Base_Masc");
    walk.motion = Clip(WalkClip);
    machine.defaultState = idle;
    Change(idle, walk, AnimatorConditionMode.Greater, 0.2f);
    Change(walk, idle, AnimatorConditionMode.Less, 0.15f);
    return c;
  }

  static void Change (AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float speed) {
    var t = from.AddTransition(to);
    t.hasExitTime = false;
    t.duration = 0.15f;
    t.AddCondition(mode, speed, "Speed");
  }

  // ------------------------------------------------------------------ placeholders to prefabs

  static void SwapPlaceholders (List<Transform> all) {
    var simone = all.Where(t => t != null).Select(t => t.GetComponent<TalkAuthoring>()).FirstOrDefault(t => t != null && t.conversation == "simone_1");
    if (simone != null) {
      var art = SwapBody(simone.transform, simone.transform, simoneChr);
      if (art != null) Animate(art, IdleController("A_POLY_IDL_Base_Masc"));
    } else missing.Add("Simone NPC (run Wire Prologue first)");

    var fighters = all.Where(t => t != null).Where(t => t.name == "spar_twin" || t.name == "carter" || t.name == "carson").ToList();
    int twin = 0;
    foreach (var f in fighters) {
      string chr = f.name == "carter" ? carterChr : f.name == "carson" ? carsonChr : (twin++ % 2 == 0 ? carterChr : carsonChr);
      var body = f.Find("Body");
      var art = SwapBody(f, body, chr);
      if (art == null) continue;
      art.transform.SetAsFirstSibling();           // CombatPuppet animates the first child
      Animate(art, LocomotionController());
      var walk = f.GetComponent<RanchLocomotion>();
      if (walk == null) walk = f.gameObject.AddComponent<RanchLocomotion>();
      walk.animator = art.GetComponentInChildren<Animator>();
    }
    if (fighters.Count == 0) missing.Add("spar twins (run Wire Prologue first)");

    foreach (var t in all.Where(t => t != null && t.name.StartsWith("Pedestal_"))) {
      var r = t.GetComponent<Renderer>();
      if (r != null) r.enabled = false;
      var foot = t.position - centre;
      foot.y = 0f;
      var art = Fit("Props/SM_Prop_Gargoyle_Base_01", Group("Pedestals"), foot, 0f, 0.9f, 1.05f);
      if (art != null) StripColliders(art);
    }

    var exit = all.FirstOrDefault(t => t != null && t.name == "ToOpenWorld");
    if (exit != null) exit.GetComponent<Renderer>().enabled = false;       // the lanterns mark it now
  }

  /// <summary>Hides the capsule and stands a character at its feet, as a child of 'owner'.</summary>
  static GameObject SwapBody (Transform owner, Transform capsule, string chr) {
    var old = owner.Find(VisualName);
    if (old != null) Object.DestroyImmediate(old.gameObject);
    var r = capsule != null ? capsule.GetComponent<Renderer>() : null;
    if (r != null) r.enabled = false;

    var go = Character(chr, owner, VisualName);
    if (go == null) return null;
    var s = owner.lossyScale;
    go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
    go.transform.position = new Vector3(owner.position.x, centre.y, owner.position.z);
    go.transform.localRotation = Quaternion.identity;
    return go;
  }

  static void ReadCast (List<Transform> all) {
    var stage = Stage(all);
    simoneChr = PrefabOf(stage != null ? stage.simone : null, "SM_Gen_Chr_Peasent_Female_01");
    carterChr = PrefabOf(stage != null ? stage.carter : null, "SM_Gen_Chr_Street_Male_01");
    carsonChr = PrefabOf(stage != null ? stage.carson : null, "SM_Gen_Chr_Business_Female_01");
  }

  static string PrefabOf (Transform actor, string fallback) {
    var source = actor != null ? PrefabUtility.GetCorrespondingObjectFromSource(actor.gameObject) : null;
    var path = source != null ? AssetDatabase.GetAssetPath(source) : null;
    return string.IsNullOrEmpty(path) ? SyntyChr + fallback + ".prefab" : path;
  }

  static OrbsCutsceneStage Stage (List<Transform> all) {
    return all.Where(t => t != null).Select(t => t.GetComponent<OrbsCutsceneStage>()).FirstOrDefault(s => s != null);
  }

  // The cutscene actors stay where the stage expects them, but are only seen while the cutscene plays.
  static void SetUpCast (List<Transform> all) {
    var stage = Stage(all);
    if (stage == null) { missing.Add("OrbsCutscene (run Set Up Orbs Cutscene first)"); return; }
    var cast = Group("Cast Visibility").gameObject.AddComponent<RanchCast>();
    cast.actors = new[] { stage.simone, stage.carter, stage.carson }.Where(t => t != null).Select(t => t.gameObject).ToArray();
    var simone = all.Where(t => t != null).Select(t => t.GetComponent<TalkAuthoring>()).FirstOrDefault(t => t != null && t.conversation == "simone_1");
    var visual = simone != null ? simone.transform.Find(VisualName) : null;
    cast.standIns = visual != null ? new[] { visual.gameObject } : new GameObject[0];
  }

  // ------------------------------------------------------------------ air, clutter, map

  static void BuildAtmosphere () {
    var g = Group("Atmosphere");
    foreach (var p in new[] { new Vector3(-35, 0.2f, -35), new Vector3(40, 0.2f, -40), new Vector3(-45, 0.2f, 45) })
      Fx("FX_Fog_01", g, p);
    Fx("FX_Leaves_01", g, new Vector3(0, 6, 10));
    Fx("FX_Bats_01", g, new Vector3(-10, 14, 33));
    Fx("FX_Fireflies_01", g, new Vector3(-23, 1f, -36));
    Fx("FX_Flies_01", g, new Vector3(37, 1f, 40));
  }

  static void Scatter () {
    var g = Group("Scatter");
    var tufts = new[] { "Environment/SM_Env_Plant_Grass_01", "Environment/SM_Env_Plant_Grass_02", "Environment/SM_Env_Plant_Fern_02" };
    var stones = new[] { "Environment/SM_Env_Rocks_Small_01", "Environment/SM_Env_Rocks_Small_02", "Environment/SM_Env_Rock_03" };
    int placed = 0;
    for (int tries = 0; tries < 2500 && placed < 420; tries++) {
      var p = new Vector3((float)rng.NextDouble() * 128f - 64f, 0, (float)rng.NextDouble() * 128f - 64f);
      if (keepClear.Any(k => new Vector2(p.x - k.x, p.z - k.y).magnitude < k.z)) continue;
      bool stone = placed % 7 == 0;
      var go = Put((stone ? stones : tufts)[rng.Next(3)], g, p, rng.Next(360), stone ? 0.6f : 0.7f + (float)rng.NextDouble() * 0.6f);
      if (go != null) StripColliders(go);
      placed++;
    }
  }

  static void ResizeMap (List<Transform> all) {
    var area = all.Select(t => t != null ? t.GetComponent<MapAreaAuthoring>() : null).FirstOrDefault(a => a != null);
    if (area == null) { missing.Add("MapArea (run Wire Prologue first)"); return; }
    area.transform.position = centre;
    var so = new SerializedObject(area);
    so.FindProperty("size").vector2Value = new Vector2(Size, Size);
    so.FindProperty("art").objectReferenceValue = null;
    so.ApplyModifiedPropertiesWithoutUndo();
  }

  // ------------------------------------------------------------------ helpers

  static void Keep (float x, float z, float radius) { keepClear.Add(new Vector3(x, z, radius)); }

  static Transform Group (string name, Transform parent = null) {
    var p = parent != null ? parent : root;
    var existing = p.Find(name);
    if (existing != null) return existing;
    var t = new GameObject(name).transform;
    t.SetParent(p, false);
    return t;
  }

  static GameObject Spawn (string path, Transform parent) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null) { missing.Add(path); return null; }
    return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
  }

  static Bounds BoundsOf (GameObject go) {
    var rs = go.GetComponentsInChildren<Renderer>();
    if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
    var b = rs[0].bounds;
    for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
    return b;
  }

  /// <summary>A pack prefab at 'scale' times its own size, centred on 'at' with its lowest point at at.y.</summary>
  static GameObject Put (string path, Transform parent, Vector3 at, float yaw, float scale) {
    var go = Spawn(Art + path + ".prefab", parent);
    if (go == null) return null;
    go.transform.localScale *= scale;
    go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
    Stand(go, at);
    go.isStatic = true;
    return go;
  }

  /// <summary>Like Put, but stretched to about the given width and height.</summary>
  static GameObject Fit (string path, Transform parent, Vector3 at, float yaw, float width, float height) {
    var go = Spawn(Art + path + ".prefab", parent);
    if (go == null) return null;
    var b = BoundsOf(go);
    float wide = width / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
    float tall = height / Mathf.Max(0.01f, b.size.y);
    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(wide, tall, wide));
    go.transform.rotation = Quaternion.Euler(0, yaw, 0) * go.transform.rotation;
    Stand(go, at);
    go.isStatic = true;
    return go;
  }

  static void Stand (GameObject go, Vector3 at) {
    go.transform.position = centre + at;
    var b = BoundsOf(go);
    go.transform.position += centre + at - new Vector3(b.center.x, b.min.y, b.center.z);
  }

  static void Fx (string name, Transform parent, Vector3 at) {
    var go = Spawn(FxDir + name + ".prefab", parent);
    if (go != null) go.transform.position = centre + at;
  }

  static void Lantern (Transform parent, Vector3 at) {
    Fit("Props/SM_Prop_Post_01", parent, at, rng.Next(360), 0.9f, 2.4f);
    Put("Props/SM_Prop_Lantern_01", parent, at + new Vector3(0, 2.4f, 0), 0f, 1f);
    Glow(parent, at + new Vector3(0, 2.6f, 0), 8f, 2f);
  }

  static void Glow (Transform parent, Vector3 at, float range, float intensity) {
    var go = new GameObject("Warm Light");
    go.transform.SetParent(parent, false);
    go.transform.position = centre + at;
    var light = go.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = new Color(1f, 0.65f, 0.35f);
    light.range = range;
    light.intensity = intensity;
  }

  static void StripColliders (GameObject go) {
    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
  }
}
