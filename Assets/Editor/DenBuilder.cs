using System.Collections.Generic;
using System.Linq;
using MapsUnity;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Shared den environment builder: turns a copied den scene into the maze in its drawing. Each den is a subclass that
/// gives the maze and the look. Environment only; the scene programmer wires the objects under "Markers".
/// The old cave is switched off, not deleted. Safe to run again: hand edits inside the den's own object are lost.
/// Pack prefabs are found by name; where one is missing a greybox shape stands in.
/// </summary>
public abstract class DenBuilder {
  const string ArtRoot = "Assets/PolygonDarkFantasy";
  const string MatDir = "Assets/Journey3D/Materials";

  protected const float Cell = 8f;
  protected const float WallHeight = 4f;
  protected const float WallThick = 0.8f;

  // ------------------------------------------------------------------ what a den provides

  protected abstract string SceneName { get; }
  protected abstract string RootName { get; }
  /// <summary>Wall lines and cell lines alternating; "--" and "|" are walls. Row 0 is the top (+z).</summary>
  protected abstract string[] Maze { get; }
  protected abstract Vector2Int Start { get; }
  protected abstract Vector2Int End { get; }
  protected abstract Vector2Int PointA { get; }
  protected abstract Vector2Int PointB { get; }
  protected abstract Vector2Int[] Rooms { get; }        // W1.., as (column, row)
  protected abstract Vector2Int[] Skirmishes { get; }
  protected abstract string[] RoomNames { get; }        // repeat in order
  /// <summary>Join straight runs of wall into one piece. Worth it in the big mazes.</summary>
  protected virtual bool MergeWalls { get { return false; } }

  protected abstract void Materials ();
  protected abstract void DressWall (Transform wall, float length);
  protected virtual void DressCell (Vector2Int cell) { }
  protected abstract void DressRoom (int type, Transform room, Transform marker, Vector3 at);
  protected abstract void DressRoute (List<Vector2Int> route);
  protected abstract void BuildFinale ();
  protected abstract void Lighting (List<Vector2Int> route, Light sun);

  // ------------------------------------------------------------------ build

  int Columns { get { return (Maze[0].Length - 1) / 3; } }
  int RowCount { get { return (Maze.Length - 1) / 2; } }
  static readonly Vector2Int[] Steps = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

  protected Transform root, walls, dressing, markers;
  protected System.Random rng;
  protected Material floorMat, gateMat;
  readonly Dictionary<string, GameObject> found = new Dictionary<string, GameObject>();
  readonly HashSet<string> missing = new HashSet<string>();

  protected void Run () {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene("Assets/Scenes/Dens/" + SceneName + ".unity", OpenSceneMode.Single);
    rng = new System.Random(1);   // same den every build

    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var spawn = all.Select(t => t.GetComponent<SpawnPoint>()).FirstOrDefault(c => c != null);
    var exit = all.Select(t => t.GetComponent<SceneTransitionTrigger>()).FirstOrDefault(c => c != null);
    var map = all.Select(t => t.GetComponent<MapAreaAuthoring>()).FirstOrDefault(c => c != null);
    var sun = all.Select(t => t.GetComponent<Light>()).FirstOrDefault(l => l != null && l.type == LightType.Directional);
    if (spawn == null || exit == null) { Debug.LogError(SceneName + ": the scene has no Entrance or Exit."); return; }

    // Keep what links the scene to the world, then switch off what was there.
    foreach (var keep in new Component[] { spawn, exit, map, sun })
      if (keep != null) keep.transform.SetParent(null, true);
    foreach (var g in scene.GetRootGameObjects()) {
      if (g.name == RootName) Object.DestroyImmediate(g);
      else if (g.name == SceneName) { g.name = "OldCave"; g.SetActive(false); }
    }

    Materials();
    root = new GameObject(RootName).transform;
    walls = Group("Walls", root);
    dressing = Group("Dressing", root);
    markers = Group("Markers", root);

    var route = Route();
    BuildMaze();
    BuildEntrance(spawn, exit);
    PlaceFinale();
    BuildRooms();
    DressRoute(route);
    Lighting(route, sun);
    foreach (var t in walls.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
    MapArea(map);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning(SceneName + ": greybox used for: " + string.Join(", ", missing));
    Debug.Log(SceneName + " built. Route is " + (route.Count - 1) + " steps.");
  }

  // ------------------------------------------------------------------ the maze

  protected Vector3 At (Vector2Int c) { return new Vector3((c.x - Columns / 2) * Cell, 0f, (RowCount / 2 - c.y) * Cell); }

  bool Inside (Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < Columns && c.y < RowCount; }

  /// <summary>Is there a wall on this side of the cell? 'd' is in grid terms (+y is down the drawing).</summary>
  protected bool Walled (Vector2Int c, Vector2Int d) {
    if (d.x != 0) return Maze[c.y * 2 + 1][(c.x + (d.x > 0 ? 1 : 0)) * 3] == '|';
    return Maze[(c.y + (d.y > 0 ? 1 : 0)) * 2][c.x * 3 + 1] == '-';
  }

  List<Vector2Int> Route () {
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

  void BuildMaze () {
    var middle = (At(new Vector2Int(0, 0)) + At(new Vector2Int(Columns - 1, RowCount - 1))) / 2f;
    Block("Floor", root, middle + Vector3.down * 0.5f, new Vector3(Columns * Cell, 1f, RowCount * Cell), floorMat, true);

    for (int y = 0; y < RowCount; y++)
      for (int x = 0; x < Columns; x++) DressCell(new Vector2Int(x, y));

    // Wall lines running east-west (line 0 is the top edge), then north-south.
    for (int line = 0; line <= RowCount; line++)
      Run(Columns, i => Maze[line * 2][i * 3 + 1] == '-' && !Doorway(new Vector2Int(i, line == RowCount ? line - 1 : line), new Vector2Int(0, line == RowCount ? 1 : -1)),
          (from, count) => Wall(new Vector3(At(new Vector2Int(from, 0)).x + (count - 1) * Cell / 2f, 0f, At(new Vector2Int(0, line)).z + Cell / 2f), true, count * Cell));
    for (int line = 0; line <= Columns; line++)
      Run(RowCount, i => Maze[i * 2 + 1][line * 3] == '|' && !Doorway(new Vector2Int(line == Columns ? line - 1 : line, i), new Vector2Int(line == Columns ? 1 : -1, 0)),
          (from, count) => Wall(new Vector3(At(new Vector2Int(line, 0)).x - Cell / 2f, 0f, At(new Vector2Int(0, from)).z - (count - 1) * Cell / 2f), false, count * Cell));
  }

  void Run (int length, System.Func<int, bool> has, System.Action<int, int> build) {
    for (int i = 0; i < length; i++) {
      if (!has(i)) continue;
      int from = i;
      while (MergeWalls && i + 1 < length && has(i + 1)) i++;
      build(from, i - from + 1);
    }
  }

  /// <summary>The way in, and the way to the boss.</summary>
  bool Doorway (Vector2Int c, Vector2Int side) {
    return (c == Start && side == Out) || (c == End && side == (SwingWest ? new Vector2Int(-1, 0) : new Vector2Int(0, -1)));
  }

  /// <summary>The border the entrance leaves by, in grid terms.</summary>
  Vector2Int Out {
    get {
      if (Start.x == Columns - 1) return new Vector2Int(1, 0);
      if (Start.x == 0) return new Vector2Int(-1, 0);
      return Start.y == 0 ? new Vector2Int(0, -1) : new Vector2Int(0, 1);
    }
  }

  bool SwingWest { get { return Start.y == 0 && Start.x < 4; } }

  // The finale is built heading north from the top left cell. If the entrance is up there too, it is swung to the west.
  void PlaceFinale () {
    var parents = new[] { root, walls, dressing, markers };
    var before = parents.Select(p => p.childCount).ToArray();
    BuildFinale();
    if (!SwingWest) return;
    var pivot = At(End);
    for (int k = 0; k < parents.Length; k++)
      for (int i = before[k]; i < parents[k].childCount; i++) {
        var t = parents[k].GetChild(i);
        if (t != walls && t != dressing && t != markers) t.RotateAround(pivot, Vector3.up, -90f);
      }
  }

  /// <summary>One flat collider stops the player; the den dresses it.</summary>
  protected void Wall (Vector3 at, bool alongX, float length) {
    var w = Group("Wall", walls);
    w.localPosition = at;
    w.localRotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    var box = w.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * WallHeight / 2f;
    box.size = new Vector3(length + WallThick, WallHeight, WallThick);
    DressWall(w, length);
  }

  void BuildEntrance (SpawnPoint spawn, SceneTransitionTrigger exit) {
    var way = new Vector3(Out.x, 0f, -Out.y);
    var side = new Vector3(way.z, 0f, way.x) * (Cell / 2f);
    var mouth = At(Start) + way * (Cell / 2f);
    float length = Cell * 2f;
    bool alongX = way.x != 0f;

    var middle = mouth + way * (length / 2f);
    Block("Entry Floor", root, middle + Vector3.down * 0.5f, alongX ? new Vector3(length, 1f, Cell) : new Vector3(Cell, 1f, length), floorMat, true);
    Wall(middle + side, alongX, length);
    Wall(middle - side, alongX, length);
    Wall(mouth + way * length, !alongX, Cell);
    Arch(mouth, !alongX);

    spawn.transform.SetPositionAndRotation(mouth + way * 6f + Vector3.up * 0.1f, Quaternion.LookRotation(-way));
    exit.transform.position = mouth + way * (length - 1.5f) + Vector3.up;
    exit.transform.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 90f, 0f);
  }

  // ------------------------------------------------------------------ rooms and skirmishes

  void BuildRooms () {
    for (int i = 0; i < Rooms.Length; i++) {
      var c = Rooms[i];
      int type = i % RoomNames.Length;
      var open = Steps.First(d => !Walled(c, d) && Inside(c + d));    // a dead end has one
      var toDoor = new Vector3(open.x, 0f, -open.y);
      var at = At(c);
      var facing = Quaternion.LookRotation(-toDoor);                  // local +z = from the door into the room
      string name = "W" + (i + 1) + " " + RoomNames[type];

      var room = Group(name, dressing);
      room.SetPositionAndRotation(at, facing);
      var mark = Marker(name, at);
      mark.rotation = facing;
      var area = mark.gameObject.AddComponent<BoxCollider>();
      area.isTrigger = true;
      area.center = Vector3.up * 1.5f;
      area.size = new Vector3(4.5f, 3f, 4.5f);                        // well inside, so a shut gate never traps half a player
      DressRoom(type, room, mark, at);

      var door = at + toDoor * (Cell / 2f);
      Arch(door, open.y != 0);
      Gate("W" + (i + 1) + " Gate", door, open.y != 0, Cell - WallThick);
    }

    for (int i = 0; i < Skirmishes.Length; i++)
      Marker("Skirmish " + (i + 1), At(Skirmishes[i]) + Vector3.up * 0.1f);
  }

  protected virtual void Arch (Vector3 at, bool alongX) {
    var a = Group("Brick Arch", dressing);
    a.position = at;
    a.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    foreach (float side in new[] { -1f, 1f })
      Block("Jamb", a, new Vector3(side * (Cell / 2f - 0.6f), WallHeight / 2f, 0f), new Vector3(0.6f, WallHeight, 1f), gateMat, false);
    Block("Lintel", a, Vector3.up * (WallHeight + 0.3f), new Vector3(Cell, 0.6f, 1f), gateMat, false);
  }

  /// <summary>A gate, saved switched off (open). The programmer switches "Bars" on to shut it.</summary>
  protected virtual void Gate (string name, Vector3 at, bool alongX, float width) {
    var gate = Marker(name, at);
    gate.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 0f);
    var bars = Child("Bars", gate, Vector3.zero, 0f);
    var box = bars.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * WallHeight / 2f;
    box.size = new Vector3(width, WallHeight, 0.4f);
    for (float x = -width / 2f + 0.3f; x < width / 2f; x += 0.7f)
      Block("Bar", bars, new Vector3(x, WallHeight / 2f, 0f), new Vector3(0.14f, WallHeight, 0.14f), gateMat, false);
    bars.gameObject.SetActive(false);
  }

  protected void Lamp (Vector3 at, Color colour, float range, float intensity) {
    var l = Group("Light", dressing);
    l.position = at;
    var light = l.gameObject.AddComponent<Light>();
    light.type = LightType.Point;
    light.color = colour;
    light.range = range;
    light.intensity = intensity;
    light.shadows = LightShadows.None;
  }

  void MapArea (MapAreaAuthoring area) {
    if (area == null) return;
    var b = BoundsOf(root.GetComponentsInChildren<Renderer>());
    area.transform.position = new Vector3(b.center.x, 0f, b.center.z);
    var so = new SerializedObject(area);
    so.FindProperty("size").vector2Value = new Vector2(b.size.x + 4f, b.size.z + 4f);
    so.FindProperty("centreOffset").vector2Value = Vector2.zero;
    so.FindProperty("art").objectReferenceValue = null;
    so.ApplyModifiedPropertiesWithoutUndo();
  }

  // ------------------------------------------------------------------ helpers

  protected static Transform Group (string name, Transform parent) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    return t;
  }

  protected static Transform Child (string name, Transform parent, Vector3 local, float yaw) {
    var t = Group(name, parent);
    t.localPosition = local;
    t.localRotation = Quaternion.Euler(0f, yaw, 0f);
    return t;
  }

  protected Transform Marker (string name, Vector3 at, float yaw = 0f) {
    var t = Group(name, markers);
    t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
    return t;
  }

  /// <summary>A plain box at a position local to its parent. Every parent passed with a world spot sits at the origin.</summary>
  protected static GameObject Block (string name, Transform parent, Vector3 at, Vector3 size, Material mat, bool solid) {
    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
    go.name = name;
    if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.SetParent(parent, false);
    go.transform.localPosition = at;
    go.transform.localScale = size;
    go.GetComponent<Renderer>().sharedMaterial = mat;
    return go;
  }

  GameObject Find (string name) {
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
  protected void Prop (string name, Transform parent, Vector3 at, float yaw, Vector3 size, bool solid, Material fallback) {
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

  protected static Material Mat (string name, Color colour, float smoothness) {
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
