using System.Collections.Generic;

/// <summary>
/// The floor plan of DireWolfCave, in metres from the dungeon root. +x east, +z north. Change numbers here and rebuild.
/// No Unity types, so the plan can be checked on its own.
/// </summary>
public static class DireWolfDenLayout {
  public struct Area {
    public string name; public int x0, z0, x1, z1;
    public Area (string name, int x0, int z0, int x1, int z1) { this.name = name; this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; }
    public bool Has (int x, int z) { return x >= x0 && x < x1 && z >= z0 && z < z1; }
  }

  public static readonly Area[] Areas = {
    new Area("1 Den Mouth",     -22, -16,  22,  16),
    new Area("Seal Passage",     -3,  16,   3,  24),
    new Area("2 Howling Hall",  -13,  24,  13,  46),
    new Area("Howl Passage",     -3,  46,   3,  54),
    new Area("3 Pack Den",      -14,  54,  14,  78),
    new Area("Den Passage",     -22,  63, -14,  69),
    new Area("4 Bone Vault",    -46,  56, -22,  76),
    new Area("Vault Passage",   -54,  63, -46,  69),
    new Area("5 Guard's Watch", -80,  54, -54,  80),
    new Area("Throne Passage",  -70,  80, -64,  88),
    new Area("6 Alpha's Throne",-86,  88, -48, 124),
  };

  /// <summary>Gate positions, in story order. alongX: the passage runs east-west, so the gate is turned.</summary>
  public struct GateSpot {
    public float x, z; public bool alongX;
    public GateSpot (float x, float z, bool alongX) { this.x = x; this.z = z; this.alongX = alongX; }
  }

  public static readonly GateSpot[] Gates = {
    new GateSpot(  0, 20, false),   // seal
    new GateSpot(  0, 50, false),   // howl
    new GateSpot(-18, 66, true),    // elite
    new GateSpot(-50, 66, true),    // vault
    new GateSpot(-67, 84, false),   // throne
  };

  public const int PassageWidth = 6;

  public static bool Floor (int x, int z) {
    for (int i = 0; i < Areas.Length; i++) if (Areas[i].Has(x, z)) return true;
    return false;
  }

  /// <summary>A straight run of wall. outX/outZ points away from the floor.</summary>
  public struct Wall { public float x, z, length; public int outX, outZ; }

  public static List<Wall> Walls () {
    var walls = new List<Wall>();
    int[][] dirs = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
    foreach (var d in dirs) {
      bool vertical = d[0] != 0;            // a wall facing east or west runs along z
      for (int line = -140; line < 140; line++) {
        int start = 0; bool open = false;
        for (int at = -140; at <= 140; at++) {
          int x = vertical ? line : at, z = vertical ? at : line;
          bool edge = at < 140 && Floor(x, z) && !Floor(x + d[0], z + d[1]);
          if (edge && !open) { open = true; start = at; }
          if (!edge && open) {
            open = false;
            float mid = (start + at) * 0.5f;
            float face = line + (vertical ? (d[0] > 0 ? 1 : 0) : (d[1] > 0 ? 1 : 0));
            walls.Add(new Wall { x = vertical ? face : mid, z = vertical ? mid : face, length = at - start, outX = d[0], outZ = d[1] });
          }
        }
      }
    }
    return walls;
  }
}
