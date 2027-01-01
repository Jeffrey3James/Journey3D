using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Journey3D > Build Den 2 Environment: the Rootbound Chapel, a sunken chapel split by tree roots.</summary>
public sealed class Den02Builder : DenBuilder {
  [MenuItem("Tools/Journey3D/Build Den 2 Environment")]
  public static void Build () { new Den02Builder().Run(); }

  static readonly string[] Drawing = {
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

  const float ApseRadius = 12f;
  const float AltarFloor = 2f;    // the apse sits up the altar stair

  static readonly Color Green = new Color(0.45f, 1f, 0.55f), Candle = new Color(1f, 0.7f, 0.4f);
  Material stone, moss, root_, wood, glass, gold;

  protected override string SceneName { get { return "Den_A02"; } }
  protected override string RootName { get { return "Den02_RootboundChapel"; } }
  protected override string[] Maze { get { return Drawing; } }
  protected override Vector2Int Start { get { return new Vector2Int(12, 1); } }
  protected override Vector2Int End { get { return new Vector2Int(0, 0); } }
  protected override Vector2Int PointA { get { return new Vector2Int(8, 3); } }
  protected override Vector2Int PointB { get { return new Vector2Int(6, 7); } }
  protected override Vector2Int[] Rooms { get { return new[] {
    new Vector2Int(9, 0), new Vector2Int(10, 2), new Vector2Int(11, 5), new Vector2Int(10, 4), new Vector2Int(2, 0),
    new Vector2Int(6, 4), new Vector2Int(0, 8), new Vector2Int(8, 7), new Vector2Int(0, 1) }; } }
  protected override Vector2Int[] Skirmishes { get { return new[] {
    new Vector2Int(2, 3), new Vector2Int(2, 5), new Vector2Int(7, 6), new Vector2Int(11, 8), new Vector2Int(5, 9),
    new Vector2Int(12, 10), new Vector2Int(7, 11), new Vector2Int(10, 11), new Vector2Int(1, 12), new Vector2Int(4, 12) }; } }
  protected override string[] RoomNames { get { return new[] { "Vestry", "Baptistry", "Bell Fall", "Root Nave" }; } }

  protected override void Materials () {
    stone = Mat("ChapelStone", new Color(0.24f, 0.25f, 0.22f), 0.15f);
    moss = Mat("ChapelMoss", new Color(0.10f, 0.22f, 0.08f), 0.3f);
    root_ = Mat("ChapelRoot", new Color(0.20f, 0.12f, 0.06f), 0.1f);
    wood = Mat("ChapelPew", new Color(0.26f, 0.17f, 0.09f), 0.2f);
    glass = Mat("ChapelGlass", new Color(0.30f, 0.60f, 0.65f), 0.95f);
    gold = Mat("ChapelBronze", new Color(0.35f, 0.25f, 0.08f), 0.5f);
    floorMat = stone;
    gateMat = root_;              // room gates are root barriers, arches are root-wound
  }

  // ------------------------------------------------------------------ walls: mossy stone or root curtain

  protected override void DressWall (Transform w, float length) {
    if (rng.Next(3) > 0) {
      Block("Stone", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, WallThick), stone, false);
      for (int i = 0; i < 3; i++)      // moss along the top, dripping down
        Block("Moss", w, new Vector3((float)(rng.NextDouble() - 0.5) * (length - 1f), WallHeight - 0.5f, 0f),
              new Vector3(1.2f, 0.6f + (float)rng.NextDouble(), WallThick + 0.1f), moss, false);
    } else {
      Block("Backing", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, 0.3f), moss, false);
      for (float x = -length / 2f + 0.3f; x < length / 2f; x += 0.6f)
        Root(w, new Vector3(x, WallHeight, (float)(rng.NextDouble() - 0.5) * 0.4f),
             new Vector3(x + (float)(rng.NextDouble() - 0.5), 0f, (float)(rng.NextDouble() - 0.5) * 0.6f), 0.22f);
    }
  }

  protected override void DressCell (Vector2Int c) {
    if (rng.NextDouble() < 0.12)
      for (int i = 0; i < 6; i++)
        Block("Broken Glass", dressing, At(c) + new Vector3(Range(2.8f), 0.02f, Range(2.8f)), new Vector3(0.25f, 0.02f, 0.18f), glass, false);
  }

  float Range (float r) { return (float)(rng.NextDouble() * 2.0 - 1.0) * r; }

  /// <summary>A straight length of root between two points local to the parent. No collider.</summary>
  void Root (Transform parent, Vector3 from, Vector3 to, float thick) {
    var seg = Block("Root", parent, (from + to) / 2f, new Vector3(thick, thick, (to - from).magnitude + thick * 0.5f), root_, false);
    seg.transform.localRotation = Quaternion.LookRotation(to - from);
  }

  void Pew (Transform parent, Vector3 at, float yaw, bool toppled) {
    var pew = Child("Pew", parent, at, yaw);
    var seat = Block("Seat", pew, new Vector3(0f, toppled ? 0.35f : 0.5f, 0f), new Vector3(2.2f, 0.12f, 0.6f), wood, false);
    var back = Block("Back", pew, new Vector3(0f, toppled ? 0.1f : 0.9f, toppled ? -0.5f : -0.3f), new Vector3(2.2f, toppled ? 0.12f : 0.8f, toppled ? 0.8f : 0.12f), wood, false);
    if (toppled) seat.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
    back.transform.localRotation = Quaternion.Euler(0f, 0f, toppled ? 6f : 0f);
  }

  static BoxCollider Cover (string name, Transform parent, Vector3 at, Vector3 size) {
    var t = Child(name, parent, at, 0f);
    var box = t.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * size.y / 2f;
    box.size = size;
    return box;
  }

  // ------------------------------------------------------------------ rooms (local +z = away from the door)

  protected override void DressRoom (int type, Transform room, Transform mark, Vector3 at) {
    float spawnZ = 2.2f;
    if (type == 0) {                               // Vestry: cupboards and a table
      foreach (float side in new[] { -3f, 3f }) {
        var cupboard = Cover("Cupboard", room, new Vector3(side, 0f, 0.5f), new Vector3(1.2f, 2.4f, 4f));
        Prop("SM_Prop_Shelf_01", cupboard.transform, Vector3.zero, 90f, new Vector3(4f, 2.4f, 1.2f), false, wood);
      }
      Prop("SM_Prop_Table_01", room, new Vector3(0f, 0f, 3.1f), 0f, new Vector3(2.4f, 1f, 1f), true, wood);
    } else if (type == 1) {                        // Baptistry: a ring around a dry font
      var font = Cover("Dry Font", room, Vector3.zero, new Vector3(2f, 1f, 2f));
      for (int i = 0; i < 8; i++) {
        var side = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
        var lip = Block("Rim", font.transform, side + Vector3.up * 0.5f, new Vector3(0.9f, 1f, 0.3f), stone, false);
        lip.transform.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
      }
      spawnZ = 2.8f;
    } else if (type == 2) {                        // Bell Fall: the fallen bell is the cover
      var bell = Cover("Fallen Bell", room, new Vector3(0f, 0f, 0.2f), new Vector3(2.4f, 2f, 2.2f));
      var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      body.name = "Bell";
      Object.DestroyImmediate(body.GetComponent<Collider>());
      body.transform.SetParent(bell.transform, false);
      body.transform.localPosition = new Vector3(0f, 1f, 0f);
      body.transform.localRotation = Quaternion.Euler(0f, 0f, 80f);
      body.transform.localScale = new Vector3(2f, 1.1f, 2f);
      body.GetComponent<Renderer>().sharedMaterial = gold;
      spawnZ = 2.8f;
    } else {                                       // Root Nave: a long, narrow hall
      foreach (float side in new[] { -2.9f, 2.9f }) {
        Cover("Nave Side", room, new Vector3(side, 0f, 0f), new Vector3(1.4f, 1f, Cell - 1.5f));
        for (int i = -1; i <= 1; i++) Pew(room, new Vector3(side, 0f, i * 2.2f), 90f, i == 0);
        Root(room, new Vector3(side, 0.2f, -3f), new Vector3(side, 3.5f, 3.2f), 0.5f);
      }
    }
    for (int s = 0; s < 3; s++) Child("Spawn " + (s + 1), mark, new Vector3((s - 1) * 1.2f, 0.1f, spawnZ), 180f);
  }

  // ------------------------------------------------------------------ route

  protected override void DressRoute (List<Vector2Int> route) {
    int a = route.IndexOf(PointA), b = route.IndexOf(PointB);
    Marker("Point A", At(PointA));
    Marker("Point B", At(PointB));

    for (int i = 2; i < a; i += 3)                 // S to A: toppled pews, against the sides
      Pew(dressing, At(route[i]) + new Vector3(rng.Next(2) == 0 ? -2.8f : 2.8f, 0f, Range(2f)), 90f + Range(25f), true);

    for (int i = a; i < b; i++) {                  // A to B: follow the thickest root
      var from = At(route[i]) + Vector3.up * 0.06f;
      var to = At(route[i + 1]) + Vector3.up * 0.06f;
      Root(dressing, from, to, 0.55f);
    }

    int n = 0;                                     // tripping roots that slow
    foreach (float f in new[] { 0.18f, 0.5f, 0.78f }) {
      int i = (int)(route.Count * f);
      var at = At(route[i]);
      var mark = Marker("Hazard Tripping Roots " + (++n), at);
      var area = mark.gameObject.AddComponent<BoxCollider>();
      area.isTrigger = true;
      area.center = Vector3.up;
      area.size = new Vector3(4f, 2f, 4f);
      for (int r = 0; r < 5; r++)
        Root(dressing, at + new Vector3(-2f, 0.12f, Range(1.8f)), at + new Vector3(2f, 0.12f, Range(1.8f)), 0.2f);
    }
  }

  // ------------------------------------------------------------------ altar stair and domed apse

  protected override void BuildFinale () {
    var e = At(End);
    float z0 = e.z + Cell / 2f, run = Cell, z1 = z0 + run;
    const float width = 5f;
    var stair = Group("Altar Stair", root);

    // A smooth ramp carries the player; the steps are only for the eye.
    var ramp = Group("Ramp", stair);
    ramp.position = new Vector3(e.x, AltarFloor / 2f, z0 + run / 2f);
    ramp.rotation = Quaternion.Euler(-Mathf.Atan2(AltarFloor, run) * Mathf.Rad2Deg, 0f, 0f);
    var rampBox = ramp.gameObject.AddComponent<BoxCollider>();
    rampBox.center = Vector3.down * 0.25f;
    rampBox.size = new Vector3(width, 0.5f, Mathf.Sqrt(run * run + AltarFloor * AltarFloor));
    for (int i = 0; i < 8; i++) {
      float h = AltarFloor * (i + 1) / 8f;
      Block("Step", stair, new Vector3(e.x, h / 2f - 0.05f, z0 + (i + 0.5f) * run / 8f), new Vector3(width, h, run / 8f), stone, false);
    }
    foreach (float side in new[] { -1f, 1f }) {
      Wall(new Vector3(e.x + side * (width / 2f + 0.4f), 0f, z0 + run / 2f), false, run);
      Wall(new Vector3(e.x + side * (Cell + width) / 4f, 0f, z0), true, (Cell - width) / 2f);
    }

    // A half circle with a flat front, the stair coming in through the middle of the front.
    var apse = Group("Domed Apse", root);
    apse.position = new Vector3(e.x, AltarFloor, z1);
    Block("Apse Floor", apse, new Vector3(0f, -0.5f, ApseRadius / 2f), new Vector3(ApseRadius * 2f, 1f, ApseRadius), stone, true);

    float front = ApseRadius - width / 2f;
    foreach (float side in new[] { -1f, 1f })
      Edge(apse, new Vector3(side * (width / 2f + front / 2f), 0f, 0f), 0f, front);

    const int sides = 16;
    for (int i = 0; i < sides; i++) {
      float deg = -90f + (i + 0.5f) * 180f / sides;
      var dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
      Edge(apse, dir * ApseRadius, deg, 2f * ApseRadius * Mathf.Sin(Mathf.PI / sides / 2f) + 0.3f);
    }

    // Open dome ribs overhead: it reads as a dome and leaves the camera and the green light free.
    var top = new Vector3(0f, 10f, 0f);
    for (int i = 0; i <= 6; i++) {
      var dir = Quaternion.Euler(0f, -90f + i * 30f, 0f) * Vector3.forward;
      var mid = dir * ApseRadius * 0.6f + Vector3.up * 8.5f;
      Root(apse, dir * ApseRadius + Vector3.up * 5f, mid, 0.45f);
      Root(apse, mid, top, 0.45f);
    }

    Prop("SM_Prop_Altar_Table_01", apse, new Vector3(0f, 0f, ApseRadius - 2f), 0f, new Vector3(4f, 1.4f, 1.4f), true, stone);
    foreach (float x in new[] { -3f, 3f }) Prop("SM_Prop_Candelabra_01", apse, new Vector3(x, 0f, ApseRadius - 2f), 0f, new Vector3(0.8f, 2f, 0.8f), false, gold);

    var centre = apse.position + new Vector3(0f, 0f, ApseRadius * 0.5f);
    var arena = Marker("Boss Arena", centre + Vector3.up * 2f);
    var trigger = arena.gameObject.AddComponent<BoxCollider>();
    trigger.isTrigger = true;
    trigger.size = new Vector3(ApseRadius * 1.4f, 4f, ApseRadius * 0.7f);
    Marker("Boss Spawn Hollow Deacon", centre + new Vector3(0f, 0.1f, 2f), 180f);
    Marker("Boss Sprite Spawn 1", centre + new Vector3(-7f, 0.1f, 0f), 90f);
    Marker("Boss Sprite Spawn 2", centre + new Vector3(7f, 0.1f, 0f), -90f);
    Gate("Boss Gate", apse.position, true, width + 0.4f);
  }

  /// <summary>One piece of apse wall, local to the apse.</summary>
  void Edge (Transform apse, Vector3 at, float yaw, float length) {
    var seg = Child("Apse Wall", apse, at, yaw);
    var box = seg.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * 2.5f;
    box.size = new Vector3(length, 5f, WallThick);
    Block("Stone", seg, box.center, box.size, stone, false);
  }

  // ------------------------------------------------------------------ light

  protected override void Lighting (List<Vector2Int> route, Light sun) {
    for (int i = 0; i < route.Count; i += 5) Lamp(At(route[i]) + Vector3.up * 3.5f, Green, 12f, 1.5f);
    foreach (var c in Rooms) Lamp(At(c) + Vector3.up * 3.5f, Green, 9f, 1.7f);
    var apse = At(End) + new Vector3(0f, AltarFloor, Cell * 1.5f);
    Lamp(apse + new Vector3(0f, 7f, ApseRadius * 0.5f), Green, 22f, 2.2f);
    Lamp(apse + new Vector3(0f, 2.5f, ApseRadius - 2.5f), Candle, 9f, 1.6f);

    if (sun != null) { sun.intensity = 0.25f; sun.color = new Color(0.6f, 0.85f, 0.65f); }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.18f, 0.24f, 0.19f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = new Color(0.03f, 0.06f, 0.035f);
    RenderSettings.fogStartDistance = 20f;
    RenderSettings.fogEndDistance = 60f;
  }
}
