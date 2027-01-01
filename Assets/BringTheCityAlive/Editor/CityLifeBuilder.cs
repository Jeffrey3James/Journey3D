using System.Collections.Generic;
using System.Linq;
using CityLife;
using GameModel;
using GameUnity;
using JadedBelles.AI;
using Journey3D.Towns;
using Journey3D.Towns.EditorTools;
using MapsUnity;
using Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Behaviour = CityLife.Behaviour;

/// <summary>
/// Bring The City Alive. Give it a city name; it reads what the story says about that city and builds it in OpenWorld:
/// a walled town (unless one already stands there), the quest triggers, things and enemies, people who move, side quests.
/// Safe to run again: it replaces its own CityLife_ object. Hand edits inside that object are lost on a rebuild.
/// </summary>
public static class CityLifeBuilder {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string Gen = "Assets/Synty/PolygonGeneric/Prefabs/";
  const string Dark = "Assets/PolygonDarkFantasy/Prefabs/";
  static readonly Vector2 RoadEnd = new Vector2(-215f, 4f);   // east end of the gravel road that is already built

  static Transform root;
  static List<string> missing;

  // [MenuItem("Tools/Journey To The End/Bring Stormfang Alive")]
  static void Stormfang () { Build("Stormfang", true); }

  public static void Build (string cityName, bool approachRoad) {
    var site = CityMatcher.Resolve(cityName);
    if (site == null) { Debug.LogError("Bring The City Alive: no city like '" + cityName + "'."); return; }
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

    var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
    if (area == null) { Debug.LogError("Bring The City Alive: OpenWorld has no MapAreaAuthoring, so the city cannot be placed."); return; }
    var so = new SerializedObject(area);
    Vector2 size = so.FindProperty("size").vector2Value;
    Vector2 offset = so.FindProperty("centreOffset").vector2Value;
    var origin = area.transform.position + new Vector3(offset.x, 0f, offset.y);
    origin += new Vector3((site.X / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - site.Y / WorldSites.MapPixels) * size.y);
    origin.y = 0f;

    var plan = CityMatcher.Plan(site.Name, JourneyToTheEndQuest.JourneyToTheCapital());
    var content = new CityContent(plan);
    Debug.Log("[City] " + plan.Report());

    string rootName = "CityLife_" + site.Id;
    var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == rootName);
    if (old != null) Object.DestroyImmediate(old);
    missing = new List<string>();
    CityAnimations.Problems.Clear();

    bool hasTown = Object.FindObjectsByType<TownRoot>(FindObjectsSortMode.None)
      .Any(t => Vector2.Distance(new Vector2(t.transform.position.x, t.transform.position.z), new Vector2(origin.x, origin.z)) < 40f);

    root = new GameObject(rootName).transform;
    var city = root.gameObject.AddComponent<CityLifeRoot>();
    city.cityName = site.Name;
    city.missionId = plan.MissionIds.FirstOrDefault();

    if (!hasTown) BuildTown(site);
    else Debug.Log("[City] A town already stands at " + site.Name + "; adding only the life to it. Check nothing overlaps.");

    foreach (var z in content.Zones) Zone(z);
    foreach (var p in content.Props) Prop(p, city);
    foreach (var e in content.Enemies) EnemyGroup(e);
    int i = 0;
    foreach (var n in content.Npcs) Npc(n, i++);

    root.position = origin;
    if (approachRoad) Road(new Vector2(origin.x, origin.z + CityContent.Half + 3f));

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    AssetDatabase.SaveAssets();

    var problems = missing.Distinct().Concat(CityAnimations.Problems.Distinct()).ToList();
    if (problems.Count > 0) Debug.LogWarning("[City] " + problems.Count + " problem(s):\n" + string.Join("\n", problems));
    Debug.Log("[City] " + site.Name + " is alive: " + content.Npcs.Count + " people, " + content.Props.Count + " things, " +
      content.Enemies.Sum(e => e.Count) + " enemies, " + content.SideQuests.Count + " side quests.");
    Selection.activeGameObject = root.gameObject;
    SceneView.lastActiveSceneView?.FrameSelected();
  }

  // ------------------------------------------------------------------ town

  static void BuildTown (WorldSites.Site site) {
    int seed = 5;
    foreach (var c in site.Id) seed = unchecked(seed * 31 + c);
    var kit = new TownKit(seed);
    float h = CityContent.Half;

    kit.DirtPatch(0f, 0f, 40f, 40f);
    kit.Road(TownKit.V(0f, -h), TownKit.V(0f, h));
    kit.Road(TownKit.V(-h, 0f), TownKit.V(-5f, 0f));
    kit.Road(TownKit.V(5f, 0f), TownKit.V(h, 0f));

    var houses = new[] { new Vector2(-10, 31), new Vector2(10, 31), new Vector2(-10, -31), new Vector2(10, -31),
                         new Vector2(-31, 10), new Vector2(31, 10), new Vector2(-31, -10), new Vector2(31, -10) };
    for (int i = 0; i < houses.Length; i++) {
      var p = houses[i];
      float face = Mathf.Abs(p.y) > 20f ? TownKit.Face(p.x, p.y, p.x, 0f) : TownKit.Face(p.x, p.y, 0f, p.y);
      kit.Bld("house" + i, TownBuildingKind.House, p.x, p.y, 3, 2, face, new BOpt { stories = 1 + i % 3 / 2, windows = 0.5f });
    }

    kit.WallRun(TownKit.V(-h, h), TownKit.V(h, h), "Wall_01", new[] { h }, 6f, false, true);
    kit.WallRun(TownKit.V(-h, -h), TownKit.V(h, -h), "Wall_01", new[] { h }, 6f, false, true);
    kit.WallRun(TownKit.V(-h, -h), TownKit.V(-h, h), "Wall_01", null, 0f, false, true);
    kit.WallRun(TownKit.V(h, -h), TownKit.V(h, h), "Wall_01", null, 0f, false, true);
    kit.Gate("north", TownGateKind.Both, TownKit.V(0f, h), Vector3.forward, 10f, true);
    kit.Gate("south", TownGateKind.Both, TownKit.V(0f, -h), Vector3.back, 10f, true);

    foreach (var m in kit.Missing) missing.Add(m);
    kit.Root.name = "Town";
    kit.Root.transform.SetParent(root, false);
  }

  static void Road (Vector2 gate) {
    if (Vector2.Distance(gate, RoadEnd) > 260f) return;
    var holder = new GameObject("Approach road").transform;
    holder.SetParent(root, true);
    var d = gate - RoadEnd;
    float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
    var turn = Quaternion.Euler(0f, yaw, 0f);
    int n = Mathf.CeilToInt(d.magnitude / 5f);
    for (int i = 0; i <= n; i++) {
      var p = Vector2.Lerp(RoadEnd, gate, i / (float)n);
      var at = new Vector3(p.x, 0.11f, p.y) + turn * new Vector3(2.5f, 0f, -2.5f);
      Place(Gen + "Environment/SM_Gen_Env_Road_Small_0" + (1 + i % 3), holder, at, turn, true);
    }
  }

  // ------------------------------------------------------------------ things

  static Vector3 V (Spot s) { return new Vector3(s.X, 0f, s.Z); }

  static Transform Child (string name, Transform parent, Vector3 at) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    t.localPosition = at;
    return t;
  }

  static GameObject Place (string path, Transform parent, Vector3 at, Quaternion turn, bool world = false) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
    if (prefab == null) { missing.Add(path); return null; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    if (world) go.transform.SetPositionAndRotation(at, turn);
    else { go.transform.localPosition = at; go.transform.localRotation = turn; }
    return go;
  }

  static void Zone (ZoneSpec z) {
    var t = Child("Zone " + z.Key, root, V(z.At));
    if (z.HoldSeconds > 0f) {
      var hold = t.gameObject.AddComponent<HoldZone>();
      hold.stepId = z.StepId; hold.eventType = z.EventType; hold.key = z.Key; hold.title = z.Title;
      hold.seconds = z.HoldSeconds; hold.radius = z.Size / 2f;
    } else {
      var box = t.gameObject.AddComponent<BoxCollider>();
      box.isTrigger = true;
      box.center = new Vector3(0f, 2f, 0f);
      box.size = new Vector3(z.Size, 6f, z.Size);
      var emit = t.gameObject.AddComponent<QuestEventEmitter>();
      emit.eventType = z.EventType;
      emit.eventKey = z.Key;
      emit.emitOnTrigger = true;
      emit.onlyForTag = "Player";
      emit.once = false;
    }
    if (z.Key.StartsWith(CityMatcher.Token(CityMatcher.Resolve(root.GetComponent<CityLifeRoot>().cityName))) && z.Size < 16f)
      Place(Dark + "Props/SM_Prop_Flag_Pole_01", t, new Vector3(-5f, 0f, 5f), Quaternion.identity);
  }

  static void Prop (PropSpec p, CityLifeRoot city) {
    var t = Child(p.Name, root, V(p.At));
    string model;
    switch (p.Look) {
      case PropLook.Barrels: model = Dark + "Props/SM_Prop_Barrel_01"; break;
      case PropLook.Fire: model = Dark + "Props/SM_Prop_Campfire_Setup_01"; break;
      case PropLook.Cart: model = Gen + "Props/SM_Gen_Prop_Sack_Stack_01"; break;
      case PropLook.Lantern: model = Dark + "Props/SM_Prop_Lantern_01"; break;
      case PropLook.Sack: model = Gen + "Props/SM_Gen_Prop_Sack_Stack_02"; break;
      case PropLook.Parcel: model = Dark + "Props/SM_Prop_Sack_01"; break;
      case PropLook.Lever: model = Gen + "Props/SM_Gen_Prop_Lever_01"; break;
      default: model = Dark + "Props/SM_Prop_Crate_01"; break;
    }
    // A lantern sits on a barrel so it is at hand height.
    if (p.Look == PropLook.Lantern) Place(Dark + "Props/SM_Prop_Barrel_01", t, Vector3.zero, Quaternion.identity);
    Place(model, t, new Vector3(0f, p.Look == PropLook.Lantern ? 1.1f : 0f, 0f), Quaternion.identity);

    if (p.PickItem != null) {
      var pick = t.gameObject.AddComponent<PickAuthoring>();
      pick.id = p.Id; pick.itemId = p.PickItem;
      pick.kind = InteractableKind.ItemInteractable;
      pick.once = true;
      pick.requiresActive = p.RequiresActive;
      t.gameObject.AddComponent<HideWhenUsed>();
      Interact(pick, p.Name, p.Prompt);
    } else {
      var talk = t.gameObject.AddComponent<CityTalkAuthoring>();
      talk.id = p.Id; talk.conversation = p.Conversation;
      talk.kind = InteractableKind.ItemInteractable;
      Interact(talk, p.Name, p.Prompt);
    }
    if (p.HideWhen != null) city.hideWhenFlag.Add(new CityLifeRoot.Hidden { target = t.gameObject, flag = p.HideWhen.Name });
  }

  static void Interact (InteractableAuthoring a, string name, string prompt) {
    a.displayName = name;
    a.prompt = prompt;
    a.range = 2.5f;
  }

  // ------------------------------------------------------------------ people

  static string Model (string model) {
    return model.StartsWith("Peasent") ? Gen + "Characters/SM_Gen_Chr_" + model + "_01" : Dark + "Characters/SM_Chr_" + model + "_01";
  }

  static void Body (Transform person, string model, Behaviour behaviour, bool female, int variant) {
    var body = Place(Model(model), person, Vector3.zero, Quaternion.identity);
    if (body == null) return;
    var animator = body.GetComponentInChildren<Animator>();
    if (animator == null || animator.avatar == null) { missing.Add("No humanoid Animator on " + model); return; }
    animator.runtimeAnimatorController = CityAnimations.Controller(behaviour, female, variant);
    animator.applyRootMotion = false;
    var driver = person.gameObject.AddComponent<CityAnimator>();
    driver.animator = animator;
  }

  static CharacterController Capsule (Transform t) {
    var cc = t.gameObject.AddComponent<CharacterController>();
    cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
    return cc;
  }

  static void Npc (NpcSpec n, int index) {
    var t = Child(n.Name + " (" + n.Behaviour + ")", root, V(n.At) + Vector3.up * 0.05f);
    t.localRotation = Quaternion.Euler(0f, n.Yaw, 0f);
    Body(t, n.Model, n.Behaviour, n.Female, index);

    var talk = t.gameObject.AddComponent<CityTalkAuthoring>();
    talk.id = n.Id; talk.conversation = n.Conversation;
    talk.kind = InteractableKind.Npc;
    Interact(talk, n.Name, "Talk");

    if (n.Behaviour == Behaviour.Spline) {
      var walker = t.gameObject.AddComponent<SplineWalker>();
      walker.points = n.Path.Select(s => V(s) + Vector3.up * 0.05f).ToArray();
      walker.speed = n.Speed;
      walker.pauseEvery = n.Path.Count >= 8 ? n.Path.Count / 2 : 0;
      return;
    }
    if (n.Behaviour != Behaviour.Wander && n.Behaviour != Behaviour.Patrol) return;   // stands still; the engine adds a stationary brain

    Capsule(t);
    var brain = t.gameObject.AddComponent<BrainHost>();
    brain.type = n.Behaviour == Behaviour.Wander ? BrainType.Wander : BrainType.Patrol;
    brain.plane = BrainPlane.XZ;
    brain.walkSpeed = n.Speed;
    brain.wanderRadius = 3f;
    brain.pingPong = true;
    if (n.Behaviour == Behaviour.Patrol)
      brain.waypoints = n.Path.Select((s, i) => Child(n.Name + " waypoint " + i, root, V(s))).ToArray();
  }

  static void EnemyGroup (EnemySpec spec) {
    // Asleep until the quest step is Active, so they cannot be killed before it can count them.
    var gate = Child("While " + spec.StepId, root, V(spec.At));
    var content = Child(spec.Name, gate, Vector3.zero);
    for (int i = 0; i < spec.Count; i++) {
      var t = Child(spec.Name + " " + (i + 1), content, new Vector3((i - (spec.Count - 1) / 2f) * 2.5f, 0.05f, 0f));
      Body(t, spec.Boss ? "Witch_Female" : "Hunter_Male", Behaviour.Stand, spec.Boss, i);
      Capsule(t);
      var brain = t.gameObject.AddComponent<BrainHost>();
      brain.type = BrainType.Enemy;
      brain.plane = BrainPlane.XZ;
      brain.walkSpeed = 1.2f;
      brain.wanderRadius = 2f;
      brain.aggroRange = 7f;
      var enemy = t.gameObject.AddComponent<EnemyController3D>();
      enemy.key = spec.Key;
      enemy.tier = spec.Boss ? Game.Combat.EnemyTier.Elite : Game.Combat.EnemyTier.Normal;
      enemy.maxHealth = spec.Health;
      enemy.lootItemId = "";
      enemy.brain = brain;
    }
    content.gameObject.SetActive(false);
    var sleeper = gate.gameObject.AddComponent<ActivateWhileStep>();
    sleeper.stepId = spec.StepId;
    sleeper.target = content.gameObject;
  }
}
