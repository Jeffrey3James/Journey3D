using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>One den's maze and rooms, from the den data files.</summary>
public sealed class DenSpec {
  public int Number;
  public Vector2Int Start;
  public string[] Maze, RoomNames;
  public Vector2Int[] Rooms, Alcoves;
  public int[] Enemies;                 // per W room
}

/// <summary>Tools > Journey3D > Build Den 4 to 8 Environment. The looks are taken from each den's room names.</summary>
public sealed class DataDenBuilder : DenBuilder {
  [MenuItem("Tools/Journey3D/Build Den 4 Environment")] public static void Den4 () { new DataDenBuilder(DenData.Den4).Run(); }
  [MenuItem("Tools/Journey3D/Build Den 5 Environment")] public static void Den5 () { new DataDenBuilder(DenData.Den5).Run(); }
  [MenuItem("Tools/Journey3D/Build Den 6 Environment")] public static void Den6 () { new DataDenBuilder(DenData.Den6).Run(); }
  [MenuItem("Tools/Journey3D/Build Den 7 Environment")] public static void Den7 () { new DataDenBuilder(DenData.Den7).Run(); }
  [MenuItem("Tools/Journey3D/Build Den 8 Environment")] public static void Den8 () { new DataDenBuilder(DenData.Den8).Run(); }

  /// <summary>A prop in a room. x/z are local: the door is at -z. Solid ones are cover.</summary>
  struct Item {
    public string Prefab; public Vector3 At, Size; public float Yaw; public bool Solid;
    public Item (string prefab, float x, float z, float w, float h, float d, bool solid = true, float yaw = 0f) {
      Prefab = prefab; At = new Vector3(x, 0f, z); Size = new Vector3(w, h, d); Solid = solid; Yaw = yaw;
    }
  }

  sealed class Look {
    public string Root;
    public Color Floor, Wall, Trim, Light;
    public float BossRoom;
    public string RouteProp;
    public Vector3 RouteSize;
    public Item[][] Rooms;              // same order as the den's room names
  }

  readonly DenSpec den;
  readonly Look look;
  Material stone, wallMat, trim;

  DataDenBuilder (DenSpec spec) { den = spec; look = LookFor(spec.Number); }

  protected override string SceneName { get { return "Den_A" + den.Number.ToString("00"); } }
  protected override string RootName { get { return look.Root; } }
  protected override string[] Maze { get { return den.Maze; } }
  protected override Vector2Int Start { get { return den.Start; } }
  protected override Vector2Int End { get { return new Vector2Int(0, 0); } }
  protected override Vector2Int PointA { get { return den.Start; } }   // the data has no section points
  protected override Vector2Int PointB { get { return den.Start; } }
  protected override Vector2Int[] Rooms { get { return den.Rooms; } }
  protected override Vector2Int[] Skirmishes { get { return den.Alcoves; } }
  protected override string[] RoomNames { get { return den.RoomNames; } }
  protected override bool MergeWalls { get { return true; } }

  protected override void Materials () {
    string key = "Den" + den.Number.ToString("00");
    stone = Mat(key + "Floor", look.Floor, 0.2f);
    wallMat = Mat(key + "Wall", look.Wall, 0.15f);
    trim = Mat(key + "Trim", look.Trim, 0.4f);
    floorMat = stone;
    gateMat = trim;
  }

  protected override void DressWall (Transform w, float length) {
    Block("Wall", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, WallThick), wallMat, false);
    Block("Trim", w, Vector3.up * (WallHeight - 0.3f), new Vector3(length + WallThick, 0.25f, WallThick + 0.1f), trim, false);
    for (float x = -length / 2f + Cell / 2f; x < length / 2f; x += Cell)      // one buttress per cell breaks up long walls
      if (rng.Next(3) == 0) Block("Buttress", w, new Vector3(x, WallHeight / 2f, 0f), new Vector3(0.7f, WallHeight, WallThick + 0.3f), trim, false);
  }

  protected override void DressRoom (int type, Transform room, Transform mark, Vector3 at) {
    foreach (var item in look.Rooms[type])
      Prop(item.Prefab, room, item.At, item.Yaw, item.Size, item.Solid, trim);

    int number = int.Parse(mark.name.Substring(1, mark.name.IndexOf(' ') - 1));
    int count = den.Enemies[number - 1];
    for (int i = 0; i < count; i++)        // one spawn point per enemy, in rows of three
      Child("Spawn " + (i + 1), mark, new Vector3((i % 3 - 1) * 1.2f, 0.1f, (i / 3) * 0.9f), 180f);
  }

  protected override void DressRoute (List<Vector2Int> route) {
    for (int i = 3; i < route.Count - 1; i += 7) {
      float d = Cell / 2f - 1.2f;
      var corner = new Vector3(rng.Next(2) == 0 ? -d : d, 0f, rng.Next(2) == 0 ? -d : d);
      Prop(look.RouteProp, dressing, At(route[i]) + corner, rng.Next(360), look.RouteSize, false, trim);
    }
  }

  // A square boss chamber behind a gate, north of the top left cell.
  protected override void BuildFinale () {
    var e = At(End);
    float size = look.BossRoom, half = size / 2f;
    const float door = 5f;
    var hall = Group("Boss Chamber", root);
    hall.position = new Vector3(e.x, 0f, e.z + Cell / 2f);

    // A short passage keeps the chamber clear of the maze.
    Block("Approach Floor", hall, new Vector3(0f, -0.5f, Cell / 2f), new Vector3(Cell, 1f, Cell), stone, true);
    foreach (float s in new[] { -1f, 1f }) Wall(hall.position + new Vector3(s * Cell / 2f, 0f, Cell / 2f), false, Cell);

    var front = hall.position + new Vector3(0f, 0f, Cell);
    Block("Chamber Floor", hall, new Vector3(0f, -0.5f, Cell + half), new Vector3(size, 1f, size), stone, true);
    Wall(front + new Vector3(0f, 0f, size), true, size);
    Wall(front + new Vector3(-half, 0f, half), false, size);
    Wall(front + new Vector3(half, 0f, half), false, size);
    float stub = half - door / 2f;
    foreach (float s in new[] { -1f, 1f }) Wall(front + new Vector3(s * (door / 2f + stub / 2f), 0f, 0f), true, stub);
    Gate("Boss Gate", front, true, door);

    var centre = front + new Vector3(0f, 0f, half);
    var arena = Marker("Boss Arena", centre + Vector3.up * 2f);
    var trigger = arena.gameObject.AddComponent<BoxCollider>();
    trigger.isTrigger = true;
    trigger.size = new Vector3(size - 6f, 4f, size - 8f);
    Marker("Boss Spawn", centre + new Vector3(0f, 0.1f, half * 0.4f), 180f);
    foreach (float x in new[] { -1f, 1f })
      foreach (float z in new[] { -1f, 1f }) Lamp(centre + new Vector3(x * half * 0.6f, 3.5f, z * half * 0.6f), look.Light, 16f, 1.8f);
  }

  protected override void Lighting (List<Vector2Int> route, Light sun) {
    for (int i = 0; i < route.Count; i += 7) Lamp(At(route[i]) + Vector3.up * 3.5f, look.Light, 14f, 1.5f);
    foreach (var c in Rooms) Lamp(At(c) + Vector3.up * 3.5f, look.Light, 9f, 1.6f);

    if (sun != null) { sun.intensity = 0.3f; sun.color = Color.Lerp(look.Light, Color.white, 0.5f); }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = Color.Lerp(look.Light, Color.black, 0.75f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = Color.Lerp(look.Light, Color.black, 0.95f);
    RenderSettings.fogStartDistance = 20f;
    RenderSettings.fogEndDistance = 60f;
  }

  // ------------------------------------------------------------------ the five looks

  static Item[] Set (params Item[] items) { return items; }

  /// <summary>The same prop on both sides of a room.</summary>
  static Item[] Pair (string prefab, float z, float w, float h, float d, bool solid = true) {
    return Set(new Item(prefab, -2.7f, z, w, h, d, solid), new Item(prefab, 2.7f, z, w, h, d, solid));
  }

  static Item[] Both (Item[] a, params Item[] b) {
    var all = new List<Item>(a);
    all.AddRange(b);
    return all.ToArray();
  }

  static Look LookFor (int number) {
    switch (number) {
      case 4: return new Look {        // Specimen Hall, Archive, Distillery, Cold Room: an old alchemist's works
        Root = "Den04_Laboratory", BossRoom = 24f,
        Floor = new Color(0.17f, 0.18f, 0.19f), Wall = new Color(0.25f, 0.28f, 0.27f), Trim = new Color(0.32f, 0.22f, 0.10f),
        Light = new Color(0.55f, 0.9f, 0.75f), RouteProp = "SM_Prop_Crate_01", RouteSize = new Vector3(1f, 1f, 1f),
        Rooms = new[] {
          Pair("SM_Prop_Cage_Large_01", 1f, 1.5f, 2.2f, 2f),
          Both(Pair("SM_Prop_Keg_01", 1.8f, 1.4f, 1.6f, 1.4f), new Item("SM_Prop_Table_01", 0f, 3f, 2.4f, 1f, 0.9f)),
          Both(Pair("SM_Prop_Shelf_01", -0.8f, 1.2f, 2.6f, 2.4f), Pair("SM_Prop_Shelf_01", 2.2f, 1.2f, 2.6f, 2.4f)),
          Both(Pair("SM_Prop_Table_01", 0.8f, 1.2f, 1f, 2.4f), Pair("SM_Prop_Barrel_01", 2.9f, 1f, 1.3f, 1f)) } };
      case 5: return new Look {        // Tide Tomb, Reliquary, Bone Choir, Sealed Vault: a drowned crypt
        Root = "Den05_DrownedCrypt", BossRoom = 28f,
        Floor = new Color(0.07f, 0.12f, 0.14f), Wall = new Color(0.20f, 0.27f, 0.28f), Trim = new Color(0.45f, 0.44f, 0.36f),
        Light = new Color(0.35f, 0.7f, 0.9f), RouteProp = "SM_Prop_Bone_Pile_01", RouteSize = new Vector3(1.4f, 0.6f, 1.4f),
        Rooms = new[] {
          Pair("SM_Prop_Altar_Table_01", 1f, 1.3f, 0.9f, 2.6f),
          Both(Pair("SM_Prop_Skull_Pile_01", 2.4f, 1.6f, 1.2f, 1.6f), Pair("SM_Prop_Candelabra_01", -1f, 0.6f, 2f, 0.6f)),
          Both(Pair("SM_Prop_Statue_01", 2.4f, 1.1f, 2.8f, 1.1f), new Item("SM_Prop_Chest_01", 0f, 3f, 1.4f, 0.9f, 0.9f)),
          Both(Pair("SM_Prop_Chest_01", 0.5f, 0.9f, 0.9f, 1.4f), new Item("SM_Prop_Gargoyle_Statue_01", 0f, 3f, 1.4f, 2.6f, 1f)) } };
      case 6: return new Look {        // Chapel of Oaths, Siege Store, War Room, Trophy Hall: a knights' citadel
        Root = "Den06_OathCitadel", BossRoom = 32f,
        Floor = new Color(0.12f, 0.10f, 0.11f), Wall = new Color(0.22f, 0.18f, 0.19f), Trim = new Color(0.38f, 0.07f, 0.07f),
        Light = new Color(1f, 0.5f, 0.3f), RouteProp = "SM_Prop_Flag_Dark_01", RouteSize = new Vector3(0.8f, 3f, 0.4f),
        Rooms = new[] {
          Both(Pair("SM_Prop_Candelabra_01", 2.6f, 0.6f, 2f, 0.6f), new Item("SM_Prop_Altar_Table_01", 0f, 3f, 2.6f, 1.2f, 0.9f)),
          Both(Pair("SM_Prop_Crate_01", 0.5f, 1.3f, 1.3f, 1.3f), Pair("SM_Prop_Barrel_01", 2.4f, 1.1f, 1.4f, 1.1f)),
          Both(Pair("SM_Prop_Statue_01", 0f, 1.1f, 2.8f, 1.1f), Pair("SM_Prop_Flag_Dark_01", 2.8f, 0.8f, 3f, 0.4f, false)),
          Both(Pair("SM_Prop_Rack_Weapon_01", 1f, 0.6f, 2.2f, 2.8f), new Item("SM_Prop_Table_01", 0f, 3f, 2.8f, 0.9f, 1f)) } };
      case 7: return new Look {        // Cart Shed, Shaft Head, Ore Pile, Lamp Room: a mine
        Root = "Den07_Mine", BossRoom = 22f,
        Floor = new Color(0.15f, 0.11f, 0.08f), Wall = new Color(0.27f, 0.19f, 0.13f), Trim = new Color(0.20f, 0.13f, 0.06f),
        Light = new Color(1f, 0.72f, 0.35f), RouteProp = "SM_Prop_Lantern_01", RouteSize = new Vector3(0.5f, 0.7f, 0.5f),
        Rooms = new[] {
          Both(Pair("SM_Veh_Wagon_01", 1f, 1.5f, 1.4f, 2.6f)),
          Both(Pair("SM_Prop_Shelf_01", 1f, 1f, 2.2f, 2.8f), Pair("SM_Prop_Lantern_01", -1.5f, 0.5f, 0.7f, 0.5f, false)),
          Both(Pair("SM_Env_Rock_01", 1.8f, 1.8f, 1.2f, 2f), new Item("SM_Env_Rock_02", 0f, 3f, 2f, 1.5f, 1f)),
          Both(Pair("SM_Bld_Pillar_01", -0.5f, 0.8f, 3.6f, 0.8f), Pair("SM_Bld_Pillar_01", 2.8f, 0.8f, 3.6f, 0.8f)) } };
      default: return new Look {       // Puffball Bed, Beetle Run, Cap Garden, Mulch Pit: a fungus cave
        Root = "Den08_FungusWarren", BossRoom = 22f,
        Floor = new Color(0.12f, 0.10f, 0.07f), Wall = new Color(0.20f, 0.17f, 0.22f), Trim = new Color(0.45f, 0.30f, 0.50f),
        Light = new Color(0.7f, 0.55f, 1f), RouteProp = "SM_Env_Mushroom_01", RouteSize = new Vector3(0.9f, 0.8f, 0.9f),
        Rooms = new[] {
          Both(Pair("SM_Env_Mushroom_01", -0.6f, 1.2f, 0.9f, 1.2f), Pair("SM_Env_Mushroom_01", 2.4f, 1.5f, 1.2f, 1.5f)),
          Both(Pair("SM_Env_Rock_01", 0f, 1.4f, 0.8f, 1.6f), Pair("SM_Env_Rock_02", 2.6f, 1.4f, 1f, 1.4f)),
          Both(Pair("SM_Env_Mushroom_02", 1.5f, 1.3f, 3f, 1.3f), new Item("SM_Env_Mushroom_02", 0f, 3f, 1.4f, 2.4f, 1.2f)),
          Both(Pair("SM_Prop_Barrel_Open_01", 2.6f, 1.1f, 1f, 1.1f), Pair("SM_Env_Rocks_Small_01", 0f, 1.5f, 0.5f, 1.8f, false)) } };
    }
  }
}
