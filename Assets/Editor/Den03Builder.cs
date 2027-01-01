using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Tools > Journey3D > Build Den 3 Environment: the Ironvault Barracks, a fortress armory held by deserters.</summary>
public sealed class Den03Builder : DenBuilder {
  [MenuItem("Tools/Journey3D/Build Den 3 Environment")]
  public static void Build () { new Den03Builder().Run(); }

  static readonly string[] Drawing = {
    "+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+",
    "|  |           |                 |        |        |     |",
    "+  +--+  +--+  +--+  +  +--+--+  +--+  +  +  +--+  +--+  +",
    "|     |     |     |  |     |  |     |  |     |  |  |     |",
    "+--+  +--+  +--+  +  +--+  +  +--+  +  +--+--+  +  +  +  +",
    "|  |     |  |     |  |  |  |           |     |     |  |  |",
    "+  +--+  +  +  +--+  +  +  +  +--+--+--+  +  +  +--+  +  +",
    "|  |     |  |     |     |  |  |     |     |     |     |  |",
    "+  +  +--+  +--+  +--+  +  +--+  +  +--+  +--+--+  +  +--+",
    "|     |     |  |     |  |        |     |  |        |     |",
    "+  +--+  +--+  +--+  +--+--+--+--+--+  +  +--+--+--+  +  +",
    "|  |     |        |     |        |     |           |  |  |",
    "+  +  +  +--+  +--+--+  +  +--+  +  +--+--+--+--+  +--+  +",
    "|  |  |  |     |        |     |     |                    |",
    "+  +--+  +  +--+  +--+--+  +  +--+--+--+--+  +--+--+--+--+",
    "|        |  |     |  |     |        |     |  |     |     |",
    "+--+--+--+  +  +--+  +  +--+--+--+  +  +  +--+  +  +  +  +",
    "|           |     |  |     |     |  |  |        |     |  |",
    "+  +--+  +  +--+  +  +--+  +  +--+  +  +--+--+--+--+--+  +",
    "|  |     |  |     |     |  |  |     |  |  |           |  |",
    "+  +  +--+--+  +--+  +  +  +  +  +--+  +  +  +--+--+  +  +",
    "|  |  |        |     |        |  |     |  |     |     |  |",
    "+--+  +  +--+--+--+  +--+--+--+  +  +--+  +--+  +--+  +  +",
    "|     |     |     |  |        |        |     |     |     |",
    "+  +--+--+  +  +  +  +  +--+  +--+--+  +  +  +--+  +--+--+",
    "|        |     |  |  |     |     |     |  |     |  |     |",
    "+  +  +--+--+--+  +--+--+  +--+  +--+  +--+  +  +  +  +  +",
    "|  |  |        |           |  |     |  |     |  |     |  |",
    "+  +  +  +  +--+--+--+--+--+  +--+  +  +  +--+  +--+--+  +",
    "|  |     |              |        |  |  |  |     |        |",
    "+  +--+--+--+  +--+--+--+  +--+  +  +  +  +  +--+  +--+--+",
    "|           |  |           |     |  |     |     |        |",
    "+--+--+  +--+  +  +--+--+--+  +  +  +--+--+  +--+--+--+  +",
    "|  |     |     |     |  |     |  |     |     |        |  |",
    "+  +  +--+  +--+--+  +  +  +--+  +--+  +--+--+  +--+  +  +",
    "|  |     |        |  |  |  |        |  |        |  |  |  |",
    "+  +--+  +--+--+  +  +  +  +--+--+--+  +  +--+--+  +  +  +",
    "|              |        |                 |              |",
    "+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+--+",
  };

  const float VaultSize = 24f;
  static readonly Color Torch = new Color(1f, 0.55f, 0.2f);
  Material stone, iron, wood, cloth, dark;

  protected override string SceneName { get { return "Den_A03"; } }
  protected override string RootName { get { return "Den03_IronvaultBarracks"; } }
  protected override string[] Maze { get { return Drawing; } }
  protected override Vector2Int Start { get { return new Vector2Int(18, 3); } }
  protected override Vector2Int End { get { return new Vector2Int(0, 0); } }
  protected override Vector2Int PointA { get { return new Vector2Int(11, 9); } }
  protected override Vector2Int PointB { get { return new Vector2Int(10, 13); } }
  protected override Vector2Int[] Rooms { get { return new[] {
    new Vector2Int(17, 0), new Vector2Int(14, 4), new Vector2Int(17, 5), new Vector2Int(12, 6), new Vector2Int(12, 3),
    new Vector2Int(15, 1), new Vector2Int(11, 0), new Vector2Int(9, 3), new Vector2Int(7, 4), new Vector2Int(6, 12),
    new Vector2Int(13, 16), new Vector2Int(16, 10), new Vector2Int(14, 18), new Vector2Int(0, 16), new Vector2Int(1, 0),
    new Vector2Int(1, 6), new Vector2Int(0, 2) }; } }
  protected override Vector2Int[] Skirmishes { get { return new[] {
    new Vector2Int(5, 0), new Vector2Int(9, 1), new Vector2Int(7, 2), new Vector2Int(4, 4), new Vector2Int(3, 5),
    new Vector2Int(5, 5), new Vector2Int(6, 7), new Vector2Int(14, 7), new Vector2Int(10, 8), new Vector2Int(3, 9),
    new Vector2Int(13, 9), new Vector2Int(0, 10), new Vector2Int(5, 10), new Vector2Int(2, 12), new Vector2Int(11, 12),
    new Vector2Int(13, 12), new Vector2Int(4, 13), new Vector2Int(9, 13), new Vector2Int(7, 14), new Vector2Int(3, 15),
    new Vector2Int(15, 15), new Vector2Int(7, 16), new Vector2Int(9, 17), new Vector2Int(11, 17), new Vector2Int(16, 17),
    new Vector2Int(4, 18) }; } }
  protected override string[] RoomNames { get { return new[] { "Drill Yard", "Armory", "Mess Hall", "Kennel" }; } }

  protected override void Materials () {
    stone = Mat("BarracksStone", new Color(0.20f, 0.20f, 0.22f), 0.15f);
    iron = Mat("BarracksIron", new Color(0.12f, 0.13f, 0.15f), 0.55f);
    wood = Mat("BarracksWood", new Color(0.24f, 0.15f, 0.08f), 0.15f);
    cloth = Mat("BarracksBanner", new Color(0.35f, 0.05f, 0.05f), 0.1f);
    dark = Mat("BarracksSlot", new Color(0.02f, 0.02f, 0.02f), 0f);
    floorMat = stone;
    gateMat = iron;
  }

  // ------------------------------------------------------------------ walls: riveted stone, weapon racks, banners

  protected override void DressWall (Transform w, float length) {
    Block("Stone", w, Vector3.up * WallHeight / 2f, new Vector3(length + WallThick, WallHeight, WallThick), stone, false);
    foreach (float y in new[] { 0.6f, 3.2f }) {      // iron bands with rivets, both faces
      Block("Band", w, Vector3.up * y, new Vector3(length, 0.18f, WallThick + 0.06f), iron, false);
      for (float x = -length / 2f + 0.5f; x < length / 2f; x += 1f)
        Block("Rivet", w, new Vector3(x, y, 0f), new Vector3(0.12f, 0.12f, WallThick + 0.16f), iron, false);
    }
    double roll = rng.NextDouble();
    float face = (rng.Next(2) == 0 ? 1f : -1f) * (WallThick / 2f + 0.15f);
    if (roll < 0.18) Prop("SM_Prop_Rack_Weapon_01", w, new Vector3(0f, 0.7f, face), 0f, new Vector3(2.4f, 2f, 0.3f), false, wood);
    else if (roll < 0.28) Block("Banner", w, new Vector3(0f, 2.3f, face * 0.75f), new Vector3(1.4f, 2.6f, 0.08f), cloth, false);
  }

  // ------------------------------------------------------------------ rooms (local +z = away from the door)

  protected override void DressRoom (int type, Transform room, Transform mark, Vector3 at) {
    if (type == 0) {                               // Drill Yard: open square, dummies in the corners only
      foreach (float x in new[] { -3f, 3f }) Dummy(room, new Vector3(x, 0f, 3f));
      Spawns(mark, "Swordsman", new Vector3(-1.5f, 0f, 1.5f), new Vector3(1.5f, 0f, 1.5f));
      Spawns(mark, "Shield Bearer", new Vector3(0f, 0f, 2.5f));
    } else if (type == 1) {                        // Armory: rack aisles, cover in front of the crossbows
      foreach (float x in new[] { -1.6f, 1.6f }) {
        var rack = Cover("Rack Aisle", room, new Vector3(x, 0f, -0.2f), new Vector3(0.6f, 2.2f, 2.8f));
        Prop("SM_Prop_Rack_Weapon_01", rack.transform, Vector3.zero, 90f, new Vector3(2.8f, 2.2f, 0.6f), false, wood);
      }
      foreach (float x in new[] { -2.5f, 2.5f })
        Prop("SM_Prop_Crate_01", room, new Vector3(x, 0f, 2.2f), 0f, new Vector3(1.4f, 1.1f, 0.9f), true, wood);
      Spawns(mark, "Crossbow", new Vector3(-2.5f, 0f, 3.2f), new Vector3(2.5f, 0f, 3.2f));
    } else if (type == 2) {                        // Mess Hall: low tables to vault
      foreach (float x in new[] { -1.9f, 1.9f })
        foreach (float z in new[] { -0.6f, 1.6f })
          Prop("SM_Prop_Table_01", room, new Vector3(x, 0f, z), 0f, new Vector3(2.2f, 0.9f, 0.9f), true, wood);
      Spawns(mark, "Brawler", new Vector3(-1.5f, 0f, 3.1f), new Vector3(0f, 0f, 3.1f), new Vector3(1.5f, 0f, 3.1f));
    } else {                                       // Kennel: three pens, each with its own gate
      for (int i = 0; i < 3; i++) {
        float x = (i - 1) * 2.4f;
        var gate = Child("Pen Gate " + (i + 1), mark, new Vector3(x, 0f, 2f), 0f);
        Bars(Child("Bars", gate, Vector3.zero, 0f), 2.3f, 1.8f);       // saved shut: switch "Bars" off to open
        Child("Spawn Hound " + (i + 1), mark, new Vector3(x, 0.1f, 3f), 180f);
      }
      for (int i = 0; i < 4; i++) Bars(Child("Pen Side", room, new Vector3(-3.6f + i * 2.4f, 0f, 2.9f), 90f), 1.8f, 1.8f);
      Spawns(mark, "Handler", new Vector3(0f, 0f, 0.5f));
    }
  }

  static void Spawns (Transform mark, string who, params Vector3[] at) {
    for (int i = 0; i < at.Length; i++) Child("Spawn " + who + " " + (i + 1), mark, at[i] + Vector3.up * 0.1f, 180f);
  }

  static BoxCollider Cover (string name, Transform parent, Vector3 at, Vector3 size) {
    var t = Child(name, parent, at, 0f);
    var box = t.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * size.y / 2f;
    box.size = size;
    return box;
  }

  /// <summary>A solid run of iron bars along the parent's x.</summary>
  void Bars (Transform parent, float width, float height) {
    var box = parent.gameObject.AddComponent<BoxCollider>();
    box.center = Vector3.up * height / 2f;
    box.size = new Vector3(width, height, 0.15f);
    for (float x = -width / 2f + 0.15f; x < width / 2f; x += 0.4f)
      Block("Bar", parent, new Vector3(x, height / 2f, 0f), new Vector3(0.08f, height, 0.08f), iron, false);
    Block("Rail", parent, Vector3.up * height, new Vector3(width, 0.12f, 0.12f), iron, false);
  }

  void Dummy (Transform parent, Vector3 at) {
    var d = Cover("Drill Dummy", parent, at, new Vector3(0.5f, 1.8f, 0.5f)).transform;
    Block("Post", d, Vector3.up * 0.9f, new Vector3(0.18f, 1.8f, 0.18f), wood, false);
    Block("Arms", d, Vector3.up * 1.35f, new Vector3(1f, 0.14f, 0.14f), wood, false);
  }

  // ------------------------------------------------------------------ route

  protected override void DressRoute (List<Vector2Int> route) {
    int a = route.IndexOf(PointA), b = route.IndexOf(PointB);
    Marker("Point A", At(PointA));
    Marker("Point B", At(PointB));

    for (int i = 3; i < a; i += 6)                 // S to A: drill galleries, dummies against the wall
      foreach (var side in Sides(route[i], 1)) Dummy(dressing, At(route[i]) + side * 3f);

    for (int i = a + 2; i < b; i += 3)             // A to B: barred cells, shallow fronts on a walled side
      foreach (var side in Sides(route[i], 1)) {
        var cell = Child("Barred Cell", dressing, At(route[i]) + side * 2.9f, side.x != 0f ? 90f : 0f);
        Bars(cell, 3.6f, 3f);
      }

    int n = 0;                                     // pressure-plate darts
    foreach (float f in new[] { 0.15f, 0.4f, 0.62f, 0.85f }) {
      int i = (int)(route.Count * f);
      var at = At(route[i]);
      var mark = Marker("Hazard Darts " + (++n), at);
      var area = mark.gameObject.AddComponent<BoxCollider>();
      area.isTrigger = true;
      area.center = Vector3.up * 0.5f;
      area.size = new Vector3(2f, 1f, 2f);
      Block("Pressure Plate", dressing, at + Vector3.up * 0.03f, new Vector3(2f, 0.06f, 2f), iron, false);
      foreach (var side in Sides(route[i], 1)) {   // the darts come out of this wall
        var slot = Child("Dart Source", mark, side * (Cell / 2f - 0.45f) + Vector3.up * 1.2f, 0f);
        slot.rotation = Quaternion.LookRotation(-side);
        Block("Dart Slot", slot, Vector3.zero, new Vector3(0.8f, 0.2f, 0.08f), dark, false);
      }
    }
  }

  /// <summary>Directions (world) from a cell to up to 'most' of its walls.</summary>
  List<Vector3> Sides (Vector2Int c, int most) {
    var found = new List<Vector3>();
    foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
      if (found.Count < most && Walled(c, d)) found.Add(new Vector3(d.x, 0f, -d.y));
    return found;
  }

  // ------------------------------------------------------------------ the vault

  protected override void BuildFinale () {
    var e = At(End);
    const float door = 5f;
    var vault = Group("Vault", root);
    vault.position = new Vector3(e.x, 0f, e.z + Cell / 2f);    // the vault door sits here

    float half = VaultSize / 2f;
    Block("Vault Floor", vault, new Vector3(0f, -0.5f, half), new Vector3(VaultSize, 1f, VaultSize), stone, true);
    Wall(vault.position + new Vector3(0f, 0f, VaultSize), true, VaultSize);
    Wall(vault.position + new Vector3(-half, 0f, half), false, VaultSize);
    Wall(vault.position + new Vector3(half, 0f, half), false, VaultSize);
    float front = half - door / 2f;
    foreach (float side in new[] { -1f, 1f })
      Wall(vault.position + new Vector3(side * (door / 2f + front / 2f), 0f, 0f), true, front);

    foreach (float side in new[] { -1f, 1f })
      Block("Vault Door Frame", vault, new Vector3(side * (door / 2f + 0.3f), 2.5f, 0f), new Vector3(0.9f, 5f, 1.4f), iron, true);
    Block("Vault Door Lintel", vault, Vector3.up * 5.3f, new Vector3(door + 1.5f, 0.8f, 1.4f), iron, false);
    Gate("Boss Gate", vault.position, true, door);

    int n = 0;                                     // the two racks; he takes a halberd from one in phase 2
    foreach (float side in new[] { -1f, 1f }) {
      var at = vault.position + new Vector3(side * (half - 1.4f), 0f, half);
      var rack = Marker("Weapon Rack " + (++n), at, side * -90f);
      Cover("Rack", rack, Vector3.zero, new Vector3(3f, 2.2f, 0.8f));
      Prop("SM_Prop_Rack_Weapon_01", rack, Vector3.zero, 0f, new Vector3(3f, 2.2f, 0.8f), false, wood);
      var halberd = Child("Halberd", rack, new Vector3(0f, 0f, 0.5f), 0f);
      Block("Shaft", halberd, Vector3.up * 1.4f, new Vector3(0.1f, 2.8f, 0.1f), wood, false);
      Block("Blade", halberd, new Vector3(0.2f, 2.5f, 0f), new Vector3(0.5f, 0.6f, 0.06f), iron, false);
    }

    var centre = vault.position + new Vector3(0f, 0f, half + 2f);
    var arena = Marker("Boss Arena", centre + Vector3.up * 2f);
    var trigger = arena.gameObject.AddComponent<BoxCollider>();
    trigger.isTrigger = true;
    trigger.size = new Vector3(VaultSize - 5f, 4f, VaultSize - 9f);
    Marker("Boss Spawn Quartermaster Vell", centre + new Vector3(0f, 0.1f, 5f), 180f);
  }

  // ------------------------------------------------------------------ light

  protected override void Lighting (List<Vector2Int> route, Light sun) {
    for (int i = 0; i < route.Count; i += 5) Lamp(At(route[i]) + Vector3.up * 3.2f, Torch, 12f, 1.5f);
    foreach (var c in Rooms) Lamp(At(c) + Vector3.up * 3.2f, Torch, 9f, 1.7f);
    var vault = At(End) + new Vector3(0f, 3.5f, Cell / 2f);
    foreach (float x in new[] { -8f, 8f })
      foreach (float z in new[] { 6f, 18f }) Lamp(vault + new Vector3(x, 0f, z), Torch, 14f, 1.8f);

    if (sun != null) { sun.intensity = 0.2f; sun.color = new Color(0.55f, 0.6f, 0.75f); }
    RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(0.2f, 0.2f, 0.23f);
    RenderSettings.fog = true;
    RenderSettings.fogMode = FogMode.Linear;
    RenderSettings.fogColor = new Color(0.025f, 0.025f, 0.03f);
    RenderSettings.fogStartDistance = 20f;
    RenderSettings.fogEndDistance = 60f;
  }
}
