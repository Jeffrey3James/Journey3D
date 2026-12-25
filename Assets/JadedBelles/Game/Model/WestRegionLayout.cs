using System;
using System.Collections.Generic;

namespace GameModel {
  /// <summary>
  /// Where everything in the western region goes. Plain data and placement rules, no Unity.
  /// All positions are pixels on OpenWorld_map.png (like WorldSites); one pixel is about half a metre.
  /// Change a number here and run Tools > Journey3D > Build West Region again.
  /// </summary>
  public static class WestRegionLayout {
    public const float MaxX = 425f, MaxY = 660f;
    public const float PixelsPerMetre = 1024f / 500f;

    public struct Point { public float X, Y; public Point (float x, float y) { X = x; Y = y; } }

    public struct Prop {
      public float X, Y;
      public float Width, Height;   // metres
      public float Yaw;
      public int Variant;
    }

    public struct Town {
      public string Id, Name;
      public float X, Y;
      public int Spawn;             // SceneSystem.SpawnId value
      public Town (string id, string name, float x, float y, int spawn) { Id = id; Name = name; X = x; Y = y; Spawn = spawn; }
    }

    public static readonly Town[] Towns = {
      new Town("ravnholm_castle", "Ravnholm Castle", 345, 142, 8),
      new Town("wolfmoor", "Wolfmoor", 145, 489, 9),
      new Town("ironfjord", "Ironfjord", 347, 602, 10),
      new Town("fjordgate", "Fjordgate", 62, 76, 11),
      new Town("west_gate", "West Gate", 16, 224, 12),
    };

    /// <summary>Same order as WestRegionModel.Quests.</summary>
    public static readonly Point[] Npcs = {
      new Point(322, 152), new Point(362, 165), new Point(162, 472), new Point(322, 612), new Point(196, 300), new Point(318, 556),
    };

    /// <summary>The marked spot each NPC sends you to. Same order.</summary>
    public static readonly Point[] QuestSpots = {
      new Point(215, 110), new Point(350, 265), new Point(70, 390), new Point(388, 648), new Point(130, 330), new Point(372, 470),
    };

    /// <summary>Same order as WestRegionModel.Secrets.</summary>
    public static readonly Point[] Secrets = {
      new Point(128, 72), new Point(78, 180), new Point(30, 345), new Point(232, 395), new Point(172, 596), new Point(398, 232),
    };

    /// <summary>Land outline. Nothing is placed outside it.</summary>
    static readonly float[] Land = {
      40,62, 110,58, 200,55, 300,95, 345,108, 400,160, 400,290, 425,330, 425,660,
      170,660, 110,575, 60,480, 12,390, 0,320, 0,200, 40,130,
    };

    /// <summary>River and inlet centre lines, with half-width in pixels.</summary>
    public static readonly float[][] Water = {
      new float[] { 0,282, 40,292, 75,278, 110,290 },
      new float[] { 8,140, 36,170, 42,215, 60,262, 75,278 },
    };
    public const float WaterHalfWidth = 8f;

    // Mountain ridges, traced from the map.
    static readonly float[][] Ridges = {
      new float[] { 55,140, 85,190, 125,235 },
      new float[] { 140,262, 185,320, 205,385, 228,450, 258,500, 295,535 },
      new float[] { 235,405, 290,460, 350,515 },
      new float[] { 100,305, 145,352, 168,425 },
      new float[] { 218,505, 255,550, 292,588 },
    };

    // Forests: x, y, radius.
    static readonly float[] Forests = {
      92,95,28, 145,85,32, 200,85,28, 130,128,30, 190,132,34, 252,100,38, 295,108,28, 245,152,34, 300,168,26,
      230,195,40, 290,200,36, 335,205,24, 232,242,30, 292,238,28, 368,195,22, 372,290,24, 315,290,22, 392,352,24,
    };

    // Boulder fields (the cairns and moorland): x, y, radius.
    static readonly float[] Boulders = { 62,365,30, 85,432,34, 110,385,30, 195,545,28, 235,610,34, 282,340,22, 380,620,24, 195,450,20 };

    public sealed class Plan {
      public readonly List<Prop> Mountains = new List<Prop>();
      public readonly List<Prop> Trees = new List<Prop>();       // Variant 0-2 living, 3 dead
      public readonly List<Prop> Rocks = new List<Prop>();
    }

    public static bool InRegion (float x, float y) { return x >= 0 && x <= MaxX && y >= 0 && y <= MaxY; }

    public static bool OnLand (float x, float y) {
      bool inside = false;
      for (int i = 0, j = Land.Length - 2; i < Land.Length; j = i, i += 2) {
        float xi = Land[i], yi = Land[i + 1], xj = Land[j], yj = Land[j + 1];
        if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
      }
      return inside;
    }

    static float SegmentDistance (float px, float py, float ax, float ay, float bx, float by) {
      float dx = bx - ax, dy = by - ay, len = dx * dx + dy * dy;
      float t = len <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (py - ay) * dy) / len));
      float ex = px - ax - t * dx, ey = py - ay - t * dy;
      return (float)Math.Sqrt(ex * ex + ey * ey);
    }

    static float LineDistance (float x, float y, float[][] lines) {
      float best = float.MaxValue;
      foreach (var line in lines)
        for (int i = 0; i + 3 < line.Length; i += 2)
          best = Math.Min(best, SegmentDistance(x, y, line[i], line[i + 1], line[i + 2], line[i + 3]));
      return best;
    }

    /// <summary>The closest point on any road, and how far away it is (pixels).</summary>
    public static float NearestRoad (float x, float y, out Point closest) {
      float best = float.MaxValue;
      closest = new Point(x, y);
      foreach (var line in WorldSites.Roads)
        for (int i = 0; i + 3 < line.Length; i += 2) {
          float ax = line[i], ay = line[i + 1], dx = line[i + 2] - ax, dy = line[i + 3] - ay, len = dx * dx + dy * dy;
          float t = len <= 0f ? 0f : Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (y - ay) * dy) / len));
          float cx = ax + t * dx, cy = ay + t * dy;
          float d = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
          if (d < best) { best = d; closest = new Point(cx, cy); }
        }
      return best;
    }

    /// <summary>Den clearings: the map marker, pushed off the road when it sits on one, plus the direction the mouth faces.</summary>
    public static void DenPlacement (WorldSites.Site site, out Point centre, out Point mouth) {
      Point road;
      float d = NearestRoad(site.X, site.Y, out road);
      float dx = site.X - road.X, dy = site.Y - road.Y;
      if (d < 0.5f) { dx = -1f; dy = 1f; }
      float len = (float)Math.Sqrt(dx * dx + dy * dy);
      dx /= len; dy /= len;
      float push = Math.Max(0f, 22f - d);
      centre = new Point(site.X + dx * push, site.Y + dy * push);
      mouth = new Point(-dx, -dy);   // towards the road
    }

    public static List<WorldSites.Site> Dens () {
      var list = new List<WorldSites.Site>();
      foreach (var s in WorldSites.All)
        if (s.Kind == WorldSites.SiteKind.Den && InRegion(s.X, s.Y)) list.Add(s);
      return list;
    }

    /// <summary>True when something of this radius (pixels) would block a road, town, den, person, quest spot, secret or the water.</summary>
    public static bool Blocks (float x, float y, float radius) {
      if (!InRegion(x, y) || !OnLand(x, y)) return true;
      Point unused;
      if (NearestRoad(x, y, out unused) < radius + 8f) return true;
      if (LineDistance(x, y, Water) < radius + WaterHalfWidth) return true;
      foreach (var t in Towns) if (Near(x, y, t.X, t.Y, radius + 30f)) return true;
      foreach (var p in Npcs) if (Near(x, y, p.X, p.Y, radius + 10f)) return true;
      foreach (var p in QuestSpots) if (Near(x, y, p.X, p.Y, radius + 10f)) return true;
      foreach (var p in Secrets) if (Near(x, y, p.X, p.Y, radius + 7f)) return true;
      foreach (var s in Dens()) {
        Point centre, mouth;
        DenPlacement(s, out centre, out mouth);
        if (Near(x, y, centre.X, centre.Y, radius + 17f)) return true;
        if (Near(x, y, centre.X + mouth.X * 18f, centre.Y + mouth.Y * 18f, radius + 8f)) return true;   // the way in
      }
      return false;
    }

    static bool Near (float ax, float ay, float bx, float by, float d) { return (ax - bx) * (ax - bx) + (ay - by) * (ay - by) < d * d; }

    public static Plan Build () {
      var plan = new Plan();
      var rng = new Random(11);   // the same region every build

      foreach (var ridge in Ridges)
        for (int i = 0; i + 3 < ridge.Length; i += 2) {
          float dx = ridge[i + 2] - ridge[i], dy = ridge[i + 3] - ridge[i + 1];
          int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dy * dy) / 17f));
          for (int s = 0; s < steps; s++) {
            float t = (s + 0.5f) / steps;
            float x = ridge[i] + dx * t + Range(rng, -5f, 5f), y = ridge[i + 1] + dy * t + Range(rng, -5f, 5f);
            float width = Range(rng, 10f, 15f);
            float radius = width * 0.5f * PixelsPerMetre;
            while (width > 4f && Blocks(x, y, radius)) { width -= 2f; radius = width * 0.5f * PixelsPerMetre; }
            if (Blocks(x, y, radius)) continue;   // a pass: a road or a clearing goes through here
            plan.Mountains.Add(new Prop { X = x, Y = y, Width = width, Height = width * Range(rng, 0.6f, 0.9f), Yaw = Range(rng, 0f, 360f), Variant = rng.Next(3) });
          }
        }

      Scatter(plan, plan.Trees, Forests, 9.5f, rng, (r, p) => {
        p.Variant = r.Next(10) == 0 ? 3 : r.Next(3);
        p.Height = Range(r, 4f, 7f);
        p.Width = p.Height * 0.55f;
        return p;
      });
      Scatter(plan, plan.Rocks, Boulders, 14f, rng, (r, p) => {
        p.Variant = r.Next(3);
        p.Width = Range(r, 1.2f, 3.2f);
        p.Height = p.Width * Range(r, 0.5f, 0.9f);
        return p;
      });
      return plan;
    }

    static void Scatter (Plan plan, List<Prop> into, float[] circles, float spacing, Random rng, Func<Random, Prop, Prop> shape) {
      for (int c = 0; c + 2 < circles.Length; c += 3) {
        float cx = circles[c], cy = circles[c + 1], r = circles[c + 2];
        for (float y = cy - r; y <= cy + r; y += spacing)
          for (float x = cx - r; x <= cx + r; x += spacing) {
            float px = x + Range(rng, -3f, 3f), py = y + Range(rng, -3f, 3f);
            if (!Near(px, py, cx, cy, r) || Blocks(px, py, 2f)) continue;
            bool crowded = false;
            foreach (var other in into) if (Near(px, py, other.X, other.Y, spacing * 0.7f)) { crowded = true; break; }
            if (!crowded)
              foreach (var m in plan.Mountains) if (Near(px, py, m.X, m.Y, m.Width * 0.5f * PixelsPerMetre + 2f)) { crowded = true; break; }
            if (crowded) continue;
            into.Add(shape(rng, new Prop { X = px, Y = py, Yaw = Range(rng, 0f, 360f) }));
          }
      }
    }

    static float Range (Random rng, float a, float b) { return a + (float)rng.NextDouble() * (b - a); }
  }
}
