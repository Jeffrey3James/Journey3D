using System.Collections.Generic;
using System.Linq;
using MapsUnity;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey3D > Build Den 1 Environment
/// Turns Den_A01 into The Gatewarden's Cellar, following the maze drawing. Environment only: no fights, gates
/// logic or boss. The scene programmer wires those to the objects under "Markers".
/// The old cave is switched off, not deleted. Safe to run again: hand edits inside "Den01_GatewardensCellar" are lost.
/// Pack prefabs are found by name; where one is missing a greybox shape stands in.
/// </summary>
public static class Den01Builder {
  const string ScenePath = "Assets/Scenes/Dens/Den_A01.unity";
  const string ArtRoot = "Assets/PolygonDarkFantasy";
  const string MatDir = "Assets/Journey3D/Materials";
  const string RootName = "Den01_GatewardensCellar";

  const int N = 13;              // the drawing is 13 x 13
  const float Cell = 8f;
  const float WallHeight = 4f;
  const float WallThick = 0.8f;
  const float CellarRadius = 13f;
  const float CellarFloor = 2f;  // the boss cellar sits up the gatewarden's stair

  // The drawing, read off the picture. "--" and "|" are walls. Row 0 is the top (+z).
  static readonly string[] Maze = {
    "+--+--+--+--+--+--+--+--+--+--+--+--+--+",
    "|     |                    |           |",
    "+--+  +--+  +--+--+--+--+  +--+  +--+  +",
    "|  |     |              |     |     |  |",
    "+  +--+  +  +--+--+--+  +--+  +  +  +--+",
    "|  |     |  |        |     |  |  |     |",
    "+  +  +--+  +  +--+  +--+  +  +--+--+  +",
    "|  |  |  |  |  |     |     |        |  |",
    "+  +  +  +  +  +  +--+  +--+--+--+  +  +",
    "|  |  |        |     |        |        |",
    "+  +  +  +--+--+--+--+--+--+  +--+--+  +",
    "|     |  |        |        |     |     |",
    "+  +--+--+  +--+  +  +--+  +--+  +--+--+",
    "|        |     |  |  |  |     |        |",
    "+--+--+  +--+  +  +  +  +--+  +--+--+  +",
    "|     |  |     |     |     |  |        |",
    "+  +  +  +  +--+--+--+  +--+  +  +--+  +",
    "|  |  |  |     |     |        |  |  |  |",
    "+--+  +  +--+  +  +  +  +--+--+  +  +  +",
    "|     |     |  |  |  |  |        |     |",
    "+  +--+--+  +  +--+  +  +  +--+--+  +--+",
    "|  |     |     |     |     |     |  |  |",
    "+  +  +  +--+--+  +  +--+--+  +  +  +  +",
    "|     |  |        |     |     |  |     |",
    "+  +--+  +  +--+  +--+--+  +  +--+--+  +",
    "|     |        |           |           |",
    "+--+--+--+--+--+--+--+--+--+--+--+--+--+",
  };

  static readonly Vector2Int Start = new Vector2Int(12, 1), End = new Vector2Int(0, 0);
  static readonly Vector2Int PointA = new Vector2Int(8, 3), PointB = new Vector2Int(6, 7);
  // W1..W9, then the red dots, as (column, row).
  static readonly Vector2Int[] Rooms = {
    new Vector2Int(9, 0), new Vector2Int(10, 2), new Vector2Int(11, 5), new Vector2Int(10, 4), new Vector2Int(2, 0),
    new Vector2Int(6, 4), new Vector2Int(0, 8), new Vector2Int(8, 7), new Vector2Int(0, 1) };
  static readonly Vector2Int[] Skirmishes = {
    new Vector2Int(2, 3), new Vector2Int(2, 5), new Vector2Int(7, 6), new Vector2Int(11, 8), new Vector2Int(5, 9),
    new Vector2Int(12, 10), new Vector2Int(7, 11), new Vector2Int(10, 11), new Vector2Int(1, 12), new Vector2Int(4, 12) };
  static readonly string[] RoomNames = { "Cask Store", "Sump", "Guard Bunk", "Cold Larder" };
  static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

  static Transform root, walls, dressing, markers;
  static System.Random rng;
  static readonly Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
  static readonly HashSet<string> missing = new HashSet<string>();
  static Material stone, brick, wood, water, iron;

  [MenuItem("Tools/Journey3D/Build Den 1 Environment")]
  public static void Build () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    rng = new System.Random(1);   // same cellar every build
    found.Clear();
    missing.Clear();

    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var spawn = all.Select(t => t.GetComponent<SpawnPoint>()).FirstOrDefault(c => c != null);
    var exit = all.Select(t => t.GetComponent<SceneTransitionTrigger>()).FirstOrDefault(c => c != null);
    var map = all.Select(t => t.GetComponent<MapAreaAuthoring>()).FirstOrDefault(c => c != null);
    var sun = all.Select(t => t.GetComponent<Light>()).FirstOrDefault(l => l != null && l.type == LightType.Directional);
    if (spawn == null || exit == null) { Debug.LogError("Den 1: the scene has no Entrance or Exit."); return; }

    // Keep what links the scene to the world, then switch off the copied cave.
    foreach (var keep in new Component[] { spawn, exit, map, sun })
      if (keep != null) keep.transform.SetParent(null, true);
    foreach (var g in scene.GetRootGameObjects()) {
      if (g.name == RootName) Object.DestroyImmediate(g);
      else if (g.name == "Den_A01") { g.name = "OldCave"; g.SetActive(false); }
    }

    stone = Mat("CellarStone", new Color(0.14f, 0.13f, 0.13f), 0.2f);
    brick = Mat("CellarBrick", new Color(0.30f, 0.15f, 0.11f), 0.1f);
    wood = Mat("CellarWood", new Color(0.28f, 0.18f, 0.09f), 0.15f);
    water = Mat("CellarWater", new Color(0.015f, 0.025f, 0.03f), 0.95f);
    iron = Mat("CellarRust", new Color(0.22f, 0.10f, 0.05f), 0.3f);

    root = new GameObject(RootName).transform;
    walls = Group("Walls", root);
    dressing = Group("Dressing", root);
    markers = Group("Markers", root);

    var route = Route();
    BuildMaze();
    BuildEntrance(spawn, exit);
    BuildStairAndCellar();
    BuildRooms();
    DressRoute(route);
    Lighting(route, sun);
    MapArea(map);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning("Den 1: greybox used for: " + string.Join(", ", missing));
    Debug.Log("Den 1 built. Route is " + route.Count + " cells.");
  }

  // ------------------------------------------------------------------ the maze

  static Vector3 At (Vector2Int c) { return new Vector3((c.x - N / 2) * Cell, 0f, (N / 2 - c.y) * Cell); }

  static bool Inside (Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < N && c.y < N; }

  /// <summary>Is there a wall on this side of the cell? 'd' is in grid terms (+y is down the drawing).</summary>
  static bool Walled (Vector2Int c, Vector2Int d) {
    if (d.x != 0) return Maze[c.y * 2 + 1][(c.x + (d.x > 0 ? 1 : 0)) * 3] == '|';
    return Maze[(c.y + (d.y > 0 ? 1 : 0)) * 2][c.x * 3 + 1] == '-';
  }

  static List<Vector2Int> Route () {
    var from = new Dictionary<Vector2Int, Vector2Int> { { Start, Start } };
    var open = new Queue<Vector2Int>();
    open.Enqueue(Start);
    while (open.Count > 0) {
      var c = open.Dequeue();
      foreach (var d in Steps)
        if (!Walled(c, d) && Inside(c + d) && !from.ContainsKey(c + d)) { from[c + d] = c; open.Enqueue(c + d); }
    }
    var route = new List<Vector2Int> { End };
    while (route[0] != Start) route.Insert(0, from[route[0]]);
    return route;
  }

  static void BuildMaze () {
    float size = N * Cell;
    Block("Floor", root, new Vector3(0f, -0.5f, 0f), new Vector3(size, 1f, size), stone, true);

    for (int y = 0; y < N; y++)
      for (int x = 0; x < N; x++) {
        var c = new Vector2Int(x, y);
        if (Walled(c, Vector2Int.down) && !(c == End)) Wall(At(c) + new Vector3(0f, 0f, Cell / 2f), true, Cell);
        if (Walled(c, Vector2Int.left)) Wall(At(c) + new Vector3(-Cell / 2f, 0f, 0f), false, Cell);
        if (y == N - 1) Wall(At(c) + new Vector3(0f, 0f, -Cell / 2f), true, Cell);
        if (x == N - 1 && c != Start) Wall(At(c) + new Vector3(Cell / 2f, 0f, 0f), false, Cell);
        if (rng.NextDouble() < 0.25) Puddle(At(c), 0.03f, Cell * 0.7f);
      }
  }

  /// <summary>One flat collider stops the player; crates or brick dress it.</summary>
  static void Wall (Vector3 at, bool alongX, float length) {
    var w = Group("Wall", walls);
    w.localPosition = at;
    w.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    var box = w.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * WallHeight / 2f;
    box.size = new Vector3(length + WallThick, WallHeight, WallThick);

    bool crates = rng.Next(2) == 0 && Find("SM_Prop_Crate_01") != null;
    if (crates) {
      int across = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
      for (int row = 0; row < 2; row++)
        for (int i = 0; i < across; i++)
          Prop(rng.Next(3) == 0 ? "SM_Prop_Crate_02" : "SM_Prop_Crate_01", w,
               new Vector3(-length / 2f + (i + 0.5f) * length / across, row * WallHeight / 2f, 0f), 0f,
               new Vector3(length / across, WallHeight / 2f, WallThick), false, wood);
    } else {
      Block("Brick", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, WallThick), brick, false);
    }
  }

  static void BuildEntrance (SpawnPoint spawn, SceneTransitionTrigger exit) {
    var s = At(Start);
    float x0 = s.x + Cell / 2f, length = Cell * 2f;
    Block("Entry Floor", root, new Vector3(x0 + length / 2f, -0.5f, s.z), new Vector3(length, 1f, Cell), stone, true);
    Wall(new Vector3(x0 + length / 2f, 0f, s.z + Cell / 2f), true, length);
    Wall(new Vector3(x0 + length / 2f, 0f, s.z - Cell / 2f), true, length);
    Wall(new Vector3(x0 + length, 0f, s.z), false, Cell);
    Arch(new Vector3(x0, 0f, s.z), false);

    spawn.transform.SetPositionAndRotation(new Vector3(x0 + 6f, 0.1f, s.z), Quaternion.Euler(0f, -90f, 0f));
    exit.transform.position = new Vector3(x0 + length - 1.5f, 1f, s.z);
  }

  // ------------------------------------------------------------------ the gatewarden's stair and cellar

  static void BuildStairAndCellar () {
    var e = At(End);
    float z0 = e.z + Cell / 2f, run = Cell, z1 = z0 + run;
    const float width = 5f;
    var stair = Group("Gatewarden Stair", root);

    // A smooth ramp carries the player; the steps are only for the eye.
    var ramp = Group("Ramp", stair);
    ramp.position = new Vector3(e.x, CellarFloor / 2f, z0 + run / 2f);
    ramp.rotation = Quaternion.Euler(-Mathf.Atan2(CellarFloor, run) * Mathf.Rad2Deg, 0f, 0f);
    var rampBox = ramp.gameObject.AddComponent<BoxCollider>();
    rampBox.center = Vector3.down * 0.25f;
    rampBox.size = new Vector3(width, 0.5f, Mathf.Sqrt(run * run + CellarFloor * CellarFloor));
    for (int i = 0; i < 8; i++) {
      float h = CellarFloor * (i + 1) / 8f;
      Block("Step", stair, new Vector3(e.x, h / 2f - 0.05f, z0 + (i + 0.5f) * run / 8f), new Vector3(width, h, run / 8f), stone, false);
    }
    Wall(new Vector3(e.x - width / 2f - 0.4f, 0f, z0 + run / 2f), false, run);
    Wall(new Vector3(e.x + width / 2f + 0.4f, 0f, z0 + run / 2f), false, run);
    Wall(new Vector3(e.x - (Cell + width) / 4f, 0f, z0), true, (Cell - width) / 2f);
    Wall(new Vector3(e.x + (Cell + width) / 4f, 0f, z0), true, (Cell - width) / 2f);

    // Short returns at the top of the stair, so nobody slips between it and the round wall.
    foreach (float side in new[] { -1f, 1f })
      Wall(new Vector3(e.x + side * (width / 2f + 1.1f), CellarFloor, z1 + 0.1f), true, 1.6f);

    var cellar = Group("Round Cellar", root);
    cellar.position = new Vector3(e.x, CellarFloor, z1 + CellarRadius - 0.5f);

    var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    floor.name = "Cellar Floor";
    floor.transform.SetParent(cellar, false);
    floor.transform.localPosition = Vector3.down * 0.5f;
    floor.transform.localScale = new Vector3(CellarRadius * 2f, 0.5f, CellarRadius * 2f);
    Object.DestroyImmediate(floor.GetComponent<Collider>());     // a capsule would dome the floor
    floor.AddComponent<MeshCollider>();
    floor.GetComponent<Renderer>().sharedMaterial = stone;

    const int sides = 32;
    float chord = 2f * CellarRadius * Mathf.Sin(Mathf.PI / sides);
    float door = Mathf.Asin((width / 2f + 0.5f) / CellarRadius) * Mathf.Rad2Deg;
    for (int i = 0; i < sides; i++) {
      float deg = i * 360f / sides;                       // 180 faces the stair
      if (Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < door) continue;
      var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
      var seg = Group("Cellar Wall", cellar);
      seg.localPosition = dir * CellarRadius;
      seg.localRotation = Quaternion.Euler(0f, deg, 0f);
      var box = seg.gameObject.AddComponent<BoxCollider>();
      box.center = Vector3.up * 2.5f;
      box.size = new Vector3(chord + 0.3f, 5f, WallThick);
      Block("Brick", seg, Vector3.up * 2.5f, box.size, brick, false);
    }

    // Four pillars for the shoulder charge to hit. Each is its own object with its own collider.
    var spots = new[] { new Vector3(-5.5f, 0f, -5.5f), new Vector3(5.5f, 0f, -5.5f), new Vector3(5.5f, 0f, 5.5f), new Vector3(-5.5f, 0f, 5.5f) };
    for (int i = 0; i < spots.Length; i++) {
      var p = Group("Pillar " + (i + 1), cellar);
      p.localPosition = spots[i];
      var box = p.gameObject.AddComponent<BoxCollider>();
      box.center = Vector3.up * 2.5f;
      box.size = new Vector3(2f, 5f, 2f);
      Prop("SM_Bld_Pillar_01", p, Vector3.zero, 0f, box.size, false, stone);
    }

    var arena = Marker("Boss Arena", cellar.position + Vector3.up * 2f);
    var trigger = arena.gameObject.AddComponent<BoxCollider>();
    trigger.isTrigger = true;
    trigger.size = new Vector3(CellarRadius * 1.3f, 4f, CellarRadius * 1.3f);
    Marker("Boss Spawn Odo", cellar.position + new Vector3(0f, 0.1f, 6f), 180f);
    Portcullis("Boss Gate", new Vector3(e.x, CellarFloor, z1), true, width + 1f);
  }

  // ------------------------------------------------------------------ rooms and skirmishes

  static void BuildRooms () {
    for (int i = 0; i < Rooms.Length; i++) {
      var c = Rooms[i];
      int type = i % 4;
      var open = Steps.First(d => !Walled(c, d) && Inside(c + d));    // a dead end has one
      var toDoor = new Vector3(open.x, 0f, -open.y);
      var at = At(c);
      var facing = Quaternion.LookRotation(-toDoor);                  // local +z = from the door into the room

      var room = Group("W" + (i + 1) + " " + RoomNames[type], dressing);
      room.SetPositionAndRotation(at, facing);
      var mark = Marker("W" + (i + 1) + " " + RoomNames[type], at);
      mark.rotation = facing;
      var area = mark.gameObject.AddComponent<BoxCollider>();
      area.isTrigger = true;
      area.center = Vector3.up * 1.5f;
      area.size = new Vector3(4.5f, 3f, 4.5f);                        // well inside, so a shut gate never traps half a player
      for (int s = 0; s < 3; s++)
        Child("Spawn " + (s + 1), mark, new Vector3((s - 1) * 1.2f, 0.1f, 1.5f), 180f);

      var door = at + toDoor * (Cell / 2f);
      Arch(door, open.y != 0);
      Portcullis("W" + (i + 1) + " Gate", door, open.y != 0, Cell - WallThick);

      if (type == 0) {                                                 // barrels as cover
        foreach (var p in new[] { new Vector3(-2.2f, 0f, -0.5f), new Vector3(2.2f, 0f, 0.5f), new Vector3(-2.8f, 0f, 2.8f), new Vector3(2.8f, 0f, 2.8f) })
          Prop("SM_Prop_Barrel_01", room, p, rng.Next(360), new Vector3(1f, 1.3f, 1f), true, wood);
      } else if (type == 1) {                                          // ankle-deep water
        Puddle(at, 0.12f, Cell - WallThick);
      } else if (type == 2) {                                          // two bunk rows
        foreach (float side in new[] { -2.8f, 2.8f })
          foreach (float z in new[] { -1.4f, 1.8f })
            Prop("SM_Prop_Bed_01", room, new Vector3(side, 0f, z), 90f, new Vector3(2.4f, 0.8f, 1.2f), true, wood);
      } else {                                                         // narrow hall
        foreach (float side in new[] { -2.7f, 2.7f }) {
          var rack = Group("Larder Shelves", room);
          rack.localPosition = new Vector3(side, 0f, 0f);
          var box = rack.gameObject.AddComponent<BoxCollider>();
          box.center = Vector3.up * 1.25f;
          box.size = new Vector3(1.8f, 2.5f, Cell - 1.5f);
          for (int s = -1; s <= 1; s++)
            Prop("SM_Prop_Shelf_01", rack, new Vector3(0f, 0f, s * 2.1f), 90f, new Vector3(2f, 2.5f, 1.6f), false, wood);
        }
      }
    }

    for (int i = 0; i < Skirmishes.Length; i++)
      Marker("Skirmish " + (i + 1), At(Skirmishes[i]) + Vector3.up * 0.1f);
  }

  // ------------------------------------------------------------------ route dressing and hazards

  static void DressRoute (List<Vector2Int> route) {
    int a = route.IndexOf(PointA), b = route.IndexOf(PointB);
    Marker("Point A", At(PointA));
    Marker("Point B", At(PointB));

    for (int i = 2; i < a; i += 4)                 // S to A: broken casks
      Prop("SM_Prop_Barrel_Open_01", dressing, Corner(route[i]), rng.Next(360), new Vector3(1.1f, 1f, 1.1f), false, wood);

    for (int i = a + 2; i < b; i += 4) {           // A to B: lantern hooks
      var at = Corner(route[i]);
      Block("Hook Post", dressing, at + Vector3.up * 1.4f, new Vector3(0.15f, 2.8f, 0.15f), iron, false);
      Prop("SM_Prop_Lantern_01", dressing, at + Vector3.up * 2.8f, 0f, new Vector3(0.4f, 0.6f, 0.4f), false, iron);
      Lamp(at + Vector3.up * 2.6f, 9f, 1.4f);
    }

    var steps = At(route[b + (route.Count - b) / 2]);      // wet patch on the climb to the stair
    Puddle(steps, 0.05f, 4f);
    Marker("Hazard Slick Steps", steps);

    var swing = At(route[a / 2]);
    var cask = Marker("Hazard Swinging Cask", swing + Vector3.up * 4f);   // pivot: the programmer swings this
    Block("Chain", cask, Vector3.down * 1.1f, new Vector3(0.1f, 2.2f, 0.1f), iron, false);
    Prop("SM_Prop_Barrel_01", cask, new Vector3(0f, -3.2f, 0f), 0f, new Vector3(1.2f, 1.4f, 1.2f), false, wood);
  }

  // A spot tucked into a cell's corner, out of the walking line.
  static Vector3 Corner (Vector2Int c) {
    float d = Cell / 2f - 1.2f;
    return At(c) + new Vector3(rng.Next(2) == 0 ? -d : d, 0f, rng.Next(2) == 0 ? -d : d);
  }

  static void Arch (Vector3 at, bool alongX) {
    var a = Group("Brick Arch", dressing);
    a.position = at;
    a.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    foreach (float side in new[] { -1f, 1f })
      Block("Jamb", a, new Vector3(side * (Cell / 2f - 0.6f), WallHeight / 2f, 0f), new Vector3(0.6f, WallHeight, 1f), brick, false);
    Block("Lintel", a, Vector3.up * (WallHeight + 0.3f), new Vector3(Cell, 0.6f, 1f), brick, false);
  }

  /// <summary>A rusted gate, saved switched off (open). The programmer switches "Bars" on to shut it.</summary>
  static void Portcullis (string name, Vector3 at, bool alongX, float width) {
    var gate = Marker(name, at);
    gate.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    var bars = Child("Bars", gate, Vector3.zero, 0f);
    var box = bars.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * WallHeight / 2f;
    box.size = new Vector3(width, WallHeight, 0.4f);
    for (float x = -width / 2f + 0.3f; x < width / 2f; x += 0.7f)
      Block("Bar", bars, new Vector3(x, WallHeight / 2f, 0f), new Vector3(0.14f, WallHeight, 0.14f), iron, false);
    bars.gameObject.SetActive(false);
    foreach (float side in new[] { -1f, 1f })          // the chains hang there either way
      Prop("SM_Prop_Chain_01", gate, new Vector3(side * (width / 2f - 0.2f), 1.8f, 0f), 0f, new Vector3(0.2f, 2.2f, 0.2f), false, iron);
  }

  // ------------------------------------------------------------------ light and map

  static void Lamp (Vector3 at, float range, float intensity) {
    var l = Group("Lantern Light", dressing);
    l.position = at;
    var light = l.gameObject.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = new Color(1f, 0.62f, 0.28f);
    light.range = range;
    light.intensity = intensity;
    light.shadows = LightShadows.None;
  }

  static void Lighting (List<Vector2Int> route, Light sun) {
    for (int i = 0; i < route.Count; i += 5) Lamp(At(route[i]) + Vector3.up * 3f, 12f, 1.6f);
    foreach (var c in Rooms) Lamp(At(c) + Vector3.up * 3f, 9f, 1.8f);
    var cellar = At(End) + new Vector3(0f, CellarFloor + 4f, Cell * 1.5f + CellarRadius - 0.5f);
    Lamp(cellar, 24f, 2.2f);

    if (sun != null) { sun.intensity = 0.2f; sun.color = new Color(0.55f, 0.65f, 0.8f); }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.22f, 0.2f, 0.2f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.03f);
    RenderSettings.fogStartDistance = 20f;
    RenderSettings.fogEndDistance = 60f;
  }

  static void MapArea (MapAreaAuthoring area) {
    if (area == null) return;
    float half = N * Cell / 2f, top = half + Cell + CellarRadius * 2f, right = half + Cell * 2f;
    area.transform.position = new Vector3((right - half) / 2f, 0f, (top - half) / 2f);
    var so = new SerializedObject(area);
    so.FindProperty("size").vector2Value = new Vector2(right + half + 4f, top + half + 4f);
    so.FindProperty("centreOffset").vector2Value = Vector2.zero;
    so.FindProperty("art").objectReferenceValue = null;
    so.ApplyModifiedPropertiesWithoutUndo();
  }

  // ------------------------------------------------------------------ helpers

  static Transform Group (string name, Transform parent) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  static Transform Child (string name, Transform parent, Vector3 local, float yaw) {
    var t = Group(name, parent);
    t.localPosition = local;
    t.localRotation = Quaternion.Euler(0f, yaw, 0f);
    return t;
  }

  static Transform Marker (string name, Vector3 at, float yaw = 0f) {
    var t = Group(name, markers);
    t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
    return t;
  }

  /// <summary>A plain box at a position local to its parent. Every parent passed with a world spot sits at the origin.</summary>
  static GameObject Block (string name, Transform parent, Vector3 at, Vector3 size, Material mat, bool solid) {
    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
    go.name = name;
    if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.SetParent(parent, false);
    go.transform.localPosition = at;
    go.transform.localScale = size;
    go.GetComponent<Renderer>().sharedMaterial = mat;
    return go;
  }

  static void Puddle (Vector3 at, float height, float size) {
    Block("Black Water", dressing, at + Vector3.up * (height / 2f), new Vector3(size, height, size), water, false);
  }

  static GameObject Find (string name) {
    GameObject prefab;
    if (found.TryGetValue(name, out prefab)) return prefab;
    if (AssetDatabase.IsValidFolder(ArtRoot))
      prefab = AssetDatabase.FindAssets(name + " t:Prefab", new[] { ArtRoot })
        .Select(AssetDatabase.GUIDToAssetPath)
        .Where(p => System.IO.Path.GetFileNameWithoutExtension(p) == name)
        .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p))
        .FirstOrDefault();
    if (prefab == null) missing.Add(name);
    found[name] = prefab;
    return prefab;
  }

  /// <summary>A pack prop fitted to 'size', standing on 'at' (local to parent). A box of that size if the pack lacks it.</summary>
  static void Prop (string name, Transform parent, Vector3 at, float yaw, Vector3 size, bool solid, Material fallback) {
    var holder = Child(name, parent, at, yaw);
    var prefab = Find(name);
    var renderers = new Renderer[0];
    GameObject model = null;
    if (prefab != null) {
      model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
      model.transform.localPosition = Vector3.zero;
      model.transform.localRotation = Quaternion.identity;
      foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
      renderers = model.GetComponentsInChildren<Renderer>();
    }

    if (renderers.Length == 0) {
      Block(name + " greybox", holder, Vector3.up * size.y / 2f, size, fallback, false);
    } else {
      // Measure unrotated, then scale each axis to fit.
      var turn = holder.rotation;
      holder.rotation = Quaternion.identity;
      var b = BoundsOf(renderers);
      holder.localScale = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), size.y / Mathf.Max(0.01f, b.size.y), size.z / Mathf.Max(0.01f, b.size.z));
      b = BoundsOf(renderers);
      model.transform.position += holder.position - new Vector3(b.center.x, b.min.y, b.center.z);
      holder.rotation = turn;
    }

    if (!solid) return;
    var box = holder.gameObject.AddComponent<BoxCollider>();
    var s = holder.localScale;
    box.size = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
    box.center = Vector3.up * box.size.y / 2f;
  }

  static Bounds BoundsOf (Renderer[] renderers) {
    var b = renderers[0].bounds;
    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
    return b;
  }

  static Material Mat (string name, Color colour, float smoothness) {
    var path = MatDir + "/" + name + ".mat";
    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (mat != null) return mat;
    System.IO.Directory.CreateDirectory(MatDir);
    AssetDatabase.Refresh();
    var shader = Shader.Find("Universal Render Pipeline/Lit");
    if (shader == null) shader = Shader.Find("Standard");
    mat = new Material(shader) { color = colour };
    mat.SetFloat(shader.name == "Standard" ? "_Glossiness" : "_Smoothness", smoothness);
    AssetDatabase.CreateAsset(mat, path);
    return mat;
  }
}
