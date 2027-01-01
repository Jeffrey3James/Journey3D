using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Journey3D > Build Den 1 Environment: the Gatewarden's Cellar, a flooded storehouse under a gatehouse.</summary>
public sealed class Den01Builder : DenBuilder {
  [MenuItem("Tools/Journey3D/Build Den 1 Environment")]
  public static void Build () { new Den01Builder().Run(); }

  static readonly string[] Drawing = {
    "+--+--+--+--+--+--+--+--+--+--+--+",
    "|     |  |                 |     |",
    "+--+  +  +  +--+--+--+  +  +--+  +",
    "|  |  |              |  |        |",
    "+  +  +--+  +--+--+--+  +--+--+  +",
    "|  |     |  |           |     |  |",
    "+  +--+  +  +  +--+--+--+  +--+  +",
    "|  |     |  |  |     |           |",
    "+  +  +--+--+  +  +--+  +--+--+--+",
    "|     |     |  |        |     |  |",
    "+  +--+  +  +  +--+--+  +  +  +  +",
    "|  |     |  |        |     |  |  |",
    "+  +  +  +  +--+--+  +--+--+  +  +",
    "|  |  |  |           |     |     |",
    "+  +--+  +--+--+--+--+  +  +--+  +",
    "|        |     |        |  |     |",
    "+--+--+--+  +--+  +  +--+--+  +--+",
    "|        |        |           |  |",
    "+  +--+--+  +--+--+--+--+--+--+  +",
    "|  |        |              |     |",
    "+  +  +--+--+--+--+--+  +  +  +  +",
    "|                       |     |  |",
    "+--+--+--+--+--+--+--+--+--+--+--+",
  };

  const float CellarRadius = 13f;
  const float CellarFloor = 2f;  // the boss cellar sits up the gatewarden's stair
  static readonly Color Amber = new Color(1f, 0.62f, 0.28f);
  Material stone, brick, wood, water, iron;

  protected override string SceneName { get { return "Den_A01"; } }
  protected override string RootName { get { return "Den01_GatewardensCellar"; } }
  protected override string[] Maze { get { return Drawing; } }
  protected override Vector2Int Start { get { return new Vector2Int(10, 8); } }
  protected override Vector2Int End { get { return new Vector2Int(0, 0); } }
  protected override Vector2Int PointA { get { return new Vector2Int(9, 7); } }
  protected override Vector2Int PointB { get { return new Vector2Int(4, 4); } }
  protected override Vector2Int[] Rooms { get { return new[] { new Vector2Int(10, 10), new Vector2Int(4, 9), new Vector2Int(2, 8), new Vector2Int(4, 7), new Vector2Int(8, 7), new Vector2Int(10, 4), new Vector2Int(6, 3), new Vector2Int(9, 2), new Vector2Int(9, 0), new Vector2Int(6, 1), new Vector2Int(1, 6), new Vector2Int(0, 1) }; } }
  protected override Vector2Int[] Skirmishes { get { return new[] { new Vector2Int(2, 0), new Vector2Int(3, 3) }; } }
  protected override string[] RoomNames { get { return new[] { "Cask Store", "Sump", "Guard Bunk", "Cold Larder" }; } }

  protected override void Materials () {
    stone = Mat("CellarStone", new Color(0.14f, 0.13f, 0.13f), 0.2f);
    brick = Mat("CellarBrick", new Color(0.30f, 0.15f, 0.11f), 0.1f);
    wood = Mat("CellarWood", new Color(0.28f, 0.18f, 0.09f), 0.15f);
    water = Mat("CellarWater", new Color(0.015f, 0.025f, 0.03f), 0.95f);
    iron = Mat("CellarRust", new Color(0.22f, 0.10f, 0.05f), 0.3f);
    floorMat = stone;
    gateMat = iron;
  }

  protected override void DressWall (Transform w, float length) {
    if (rng.Next(2) == 0) {                          // stacked crates
      int across = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
      for (int row = 0; row < 2; row++)
        for (int i = 0; i < across; i++)
          Prop(rng.Next(3) == 0 ? "SM_Prop_Crate_02" : "SM_Prop_Crate_01", w,
               new Vector3(-length / 2f + (i + 0.5f) * length / across, row * WallHeight / 2f, 0f), 0f,
               new Vector3(length / across, WallHeight / 2f, WallThick), false, wood);
    } else Block("Brick", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, WallThick), brick, false);
  }

  protected override void DressCell (Vector2Int c) {
    if (rng.NextDouble() < 0.25) Puddle(At(c), 0.03f, Cell * 0.7f);
  }

  void Puddle (Vector3 at, float height, float size) {
    Block("Black Water", dressing, at + Vector3.up * (height / 2f), new Vector3(size, height, size), water, false);
  }

  // Brick arches, whatever the gates are made of.
  protected override void Arch (Vector3 at, bool alongX) {
    var keep = gateMat;
    gateMat = brick;
    base.Arch(at, alongX);
    gateMat = keep;
  }

  protected override void Gate (string name, Vector3 at, bool alongX, float width) {
    base.Gate(name, at, alongX, width);
    var gate = markers.Find(name);
    foreach (float side in new[] { -1f, 1f })          // rusted chains hang there either way
      Prop("SM_Prop_Chain_01", gate, new Vector3(side * (width / 2f - 0.2f), 1.8f, 0f), 0f, new Vector3(0.2f, 2.2f, 0.2f), false, iron);
  }

  protected override void BuildFinale () {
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
      Block("Brick", seg, box.center, box.size, brick, false);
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
    Gate("Boss Gate", new Vector3(e.x, CellarFloor, z1), true, width + 1f);
  }

  // ------------------------------------------------------------------ rooms (local +z = away from the door)

  protected override void DressRoom (int type, Transform room, Transform mark, Vector3 at) {
    for (int s = 0; s < 3; s++) Child("Spawn " + (s + 1), mark, new Vector3((s - 1) * 1.2f, 0.1f, 1.5f), 180f);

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

  protected override void DressRoute (List<Vector2Int> route) {
    int a = route.IndexOf(PointA), b = route.IndexOf(PointB);
    Marker("Point A", At(PointA));
    Marker("Point B", At(PointB));

    for (int i = 2; i < a; i += 4)                 // S to A: broken casks
      Prop("SM_Prop_Barrel_Open_01", dressing, Corner(route[i]), rng.Next(360), new Vector3(1.1f, 1f, 1.1f), false, wood);

    for (int i = a + 2; i < b; i += 4) {           // A to B: lantern hooks
      var at = Corner(route[i]);
      Block("Hook Post", dressing, at + Vector3.up * 1.4f, new Vector3(0.15f, 2.8f, 0.15f), iron, false);
      Prop("SM_Prop_Lantern_01", dressing, at + Vector3.up * 2.8f, 0f, new Vector3(0.4f, 0.6f, 0.4f), false, iron);
      Lamp(at + Vector3.up * 2.6f, Amber, 9f, 1.4f);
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
  Vector3 Corner (Vector2Int c) {
    float d = Cell / 2f - 1.2f;
    return At(c) + new Vector3(rng.Next(2) == 0 ? -d : d, 0f, rng.Next(2) == 0 ? -d : d);
  }

  protected override void Lighting (List<Vector2Int> route, Light sun) {
    for (int i = 0; i < route.Count; i += 5) Lamp(At(route[i]) + Vector3.up * 3f, Amber, 12f, 1.6f);
    foreach (var c in Rooms) Lamp(At(c) + Vector3.up * 3f, Amber, 9f, 1.8f);
    var cellar = At(End) + new Vector3(0f, CellarFloor + 4f, Cell * 1.5f + CellarRadius - 0.5f);
    Lamp(cellar, Amber, 24f, 2.2f);

    if (sun != null) { sun.intensity = 0.2f; sun.color = new Color(0.55f, 0.65f, 0.8f); }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.22f, 0.2f, 0.2f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.03f);
    RenderSettings.fogStartDistance = 20f;
    RenderSettings.fogEndDistance = 60f;
  }

}
