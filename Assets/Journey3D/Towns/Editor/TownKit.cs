using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    public enum RoofKind { Gable, Flat, None }

    /// <summary>How one building is put together. Defaults make a plain one-storey gabled house.</summary>
    public sealed class BOpt
    {
        public int stories = 1;
        public RoofKind roof = RoofKind.Gable;
        /// <summary>Side that holds the front door: 0 = local south (-Z), 1 = east, 2 = north, 3 = west.</summary>
        public int door = 0;
        public bool large;       // taller door piece
        public bool dbl;         // double door
        public float windows = 0.45f;   // chance a wall cell is a window
        public bool ruined;      // broken walls, no roof
        public bool parapet;     // half-height wall around a flat roof
    }

    /// <summary>
    /// Helpers for assembling a town out of Synty PolygonGeneric prefabs.
    /// Measured from the Synty prefab colliders (which are in Unity space): a Base wall is 2.5 m wide and 3.0 m tall and runs along
    /// **-X** from its pivot (Unity mirrors the FBX X axis on import), centred on its thickness. A roof slab is 2.5 x 2.5 m with the
    /// ridge on its pivot edge, also extending -X, sloping down toward +Z. Ceiling and road tiles extend -X / +Z from their pivot.
    /// So every "edge-pivot" piece placed at yaw 0 covers [pivot.x - 2.5, pivot.x]; the helpers below account for that.
    /// All coordinates are metres in town space (town centre at 0,0).
    /// </summary>
    public sealed class TownKit
    {
        public const string Gen = "Assets/Synty/PolygonGeneric/Prefabs/";
        public const float CELL = 2.5f;
        public const float WALL_H = 3.0f;
        public const float ROOF_RISE = 3.14f;
        const float GROUND_TOP = 0.09f;

        public readonly System.Random Rng;
        public readonly GameObject Root;
        public readonly List<string> Missing = new List<string>();

        readonly Transform ground, roads, bldGroup, walls, gates, anchors, scenery;
        readonly List<Rect> blocked = new List<Rect>();
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        public TownKit(int seed)
        {
            Rng = new System.Random(seed);
            Root = new GameObject("Town");
            Root.AddComponent<TownRoot>();
            ground = Child("Ground");
            roads = Child("Roads");
            bldGroup = Child("Buildings");
            walls = Child("Walls");
            gates = Child("Gates");
            anchors = Child("Anchors");
            scenery = Child("Scenery");
        }

        Transform Child(string n)
        {
            var g = new GameObject(n);
            g.transform.SetParent(Root.transform, false);
            return g.transform;
        }

        // ---------- loading / placing ----------

        public GameObject Load(string rel)
        {
            GameObject go;
            if (cache.TryGetValue(rel, out go) && go != null) return go;
            go = AssetDatabase.LoadAssetAtPath<GameObject>(Gen + rel);
            if (go == null) { if (!Missing.Contains(rel)) Missing.Add(rel); return null; }
            cache[rel] = go;
            return go;
        }

        public GameObject BasePf(string n) { return Load("Base/SM_Bld_Base_" + n + ".prefab"); }
        public GameObject PropPf(string n) { return Load("Props/SM_Gen_Prop_" + n + ".prefab"); }
        public GameObject EnvPf(string n) { return Load("Environment/SM_Gen_Env_" + n + ".prefab"); }

        public static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        public GameObject Put(Transform parent, GameObject prefab, Vector3 pos, float yaw, Vector3 scale)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = scale;
            return go;
        }

        public GameObject Put(Transform parent, GameObject prefab, Vector3 pos, float yaw)
        {
            return Put(parent, prefab, pos, yaw, Vector3.one);
        }

        public Transform Group(Transform parent, string name, Vector3 pos, float yaw)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return g.transform;
        }

        /// <summary>Yaw that turns a building's south (-Z) face toward the point (tx,tz) when it stands at (x,z).</summary>
        public static float Face(float x, float z, float tx, float tz)
        {
            return Mathf.Atan2(-(tx - x), -(tz - z)) * Mathf.Rad2Deg;
        }

        // ---------- reserved space ----------

        public bool Free(Rect r)
        {
            for (int i = 0; i < blocked.Count; i++) if (blocked[i].Overlaps(r)) return false;
            return true;
        }

        public void Reserve(Rect r) { blocked.Add(r); }

        Rect Footprint(float x, float z, float w, float d, float yaw, float margin)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector3((i & 1) == 0 ? -w * 0.5f : w * 0.5f, 0f, (i & 2) == 0 ? -d * 0.5f : d * 0.5f);
                var p = q * c;
                minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z);
            }
            return Rect.MinMaxRect(x + minX - margin, z + minZ - margin, x + maxX + margin, z + maxZ + margin);
        }

        public bool FreeFootprint(float x, float z, int cx, int cz, float yaw, float margin)
        {
            return Free(Footprint(x, z, cx * CELL, cz * CELL, yaw, margin));
        }

        // ---------- ground and roads ----------

        /// <summary>Tiles the ground out to +-halfX / +-halfZ. kind is "Grass" or "Dirt".</summary>
        public void Ground(string kind, float halfX, float halfZ)
        {
            var pf = EnvPf("Ground_" + kind + "_Large_01");
            int cxn = Mathf.CeilToInt(halfX / 10f), czn = Mathf.CeilToInt(halfZ / 10f);
            int n = 0;
            for (int ix = -cxn; ix <= cxn; ix++)
                for (int iz = -czn; iz <= czn; iz++)
                    Put(ground, pf, new Vector3(ix * 10f, (n++ % 3) * 0.002f, iz * 10f), 0f);
        }

        /// <summary>A patch of dirt on top of the ground (fields, yards, camps).</summary>
        public void DirtPatch(float x, float z, float w, float d)
        {
            var pf = EnvPf("Ground_Dirt_01");
            int nx = Mathf.Max(1, Mathf.RoundToInt(w / 4.5f)), nz = Mathf.Max(1, Mathf.RoundToInt(d / 4.5f));
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Put(ground, pf, new Vector3(x - w * 0.5f + (i + 0.5f) * (w / nx), 0.03f + ((i + j) % 2) * 0.002f, z - d * 0.5f + (j + 0.5f) * (d / nz)), Rng.Next(4) * 90f,
                        new Vector3(w / nx / 4.5f, 1f, d / nz / 4.5f));
        }

        /// <summary>An axis-aligned road from a to b made of 5 m tiles. Reserves the strip so nothing is built on it.</summary>
        public void Road(Vector3 a, Vector3 b)
        {
            var d = b - a; d.y = 0f;
            float len = d.magnitude;
            if (len < 0.01f) return;
            d /= len;
            float yaw = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 90f : 0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 5f));
            var q = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i <= n; i++)
            {
                var c = a + d * (len * i / n);
                var pf = EnvPf("Road_Small_0" + (1 + Rng.Next(3)));
                var p = c + q * new Vector3(2.5f, 0f, -2.5f);
                Put(roads, pf, new Vector3(p.x, 0.1f, p.z), yaw);
            }
            blocked.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 2.5f, Mathf.Min(a.z, b.z) - 2.5f, Mathf.Max(a.x, b.x) + 2.5f, Mathf.Max(a.z, b.z) + 2.5f));
        }

        // ---------- buildings ----------

        public Transform Bld(string id, TownBuildingKind kind, float x, float z, int cx, int cz, float yaw, BOpt o)
        {
            if (o == null) o = new BOpt();
            if (o.ruined) o.roof = RoofKind.None;
            float W = cx * CELL, D = cz * CELL;
            var g = Group(bldGroup, id, new Vector3(x, 0f, z), yaw);
            blocked.Add(Footprint(x, z, W, D, yaw, 0.8f));

            var starts = new[] { new Vector3(-W / 2, 0, -D / 2), new Vector3(W / 2, 0, -D / 2), new Vector3(W / 2, 0, D / 2), new Vector3(-W / 2, 0, D / 2) };
            var yaws = new[] { 180f, 90f, 0f, 270f };
            var dirs = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
            var outs = new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };

            for (int s = 0; s < 4; s++)
            {
                int n = (s % 2 == 0) ? cx : cz;
                for (int st = 0; st < o.stories; st++)
                    for (int i = 0; i < n; i++)
                    {
                        string piece = WallPiece(o, s, i, n, st);
                        if (piece == null) continue;
                        var p = starts[s] + dirs[s] * (i * CELL) + Vector3.up * (st * WALL_H);
                        Put(g, BasePf(piece), p, yaws[s]);
                    }
            }
            var pil = BasePf("Pillar_01");
            for (int st = 0; st < o.stories; st++)
                for (int c = 0; c < 4; c++)
                    Put(g, pil, starts[c] + Vector3.up * (st * WALL_H), 0f);

            float baseY = o.stories * WALL_H;
            if (o.roof == RoofKind.Gable) GableRoof(g, W, D, baseY);
            else if (o.roof == RoofKind.Flat)
            {
                var ceil = BasePf("Ceiling_01");
                for (int i = 0; i < cx; i++)
                    for (int j = 0; j < cz; j++)
                        Put(g, ceil, new Vector3(-W / 2 + (i + 1) * CELL, baseY, -D / 2 + j * CELL), 0f);
                if (o.parapet)
                    for (int s = 0; s < 4; s++)
                    {
                        int n = (s % 2 == 0) ? cx : cz;
                        for (int i = 0; i < n; i++)
                            Put(g, BasePf("Wall_Half_01"), starts[s] + dirs[s] * (i * CELL) + Vector3.up * baseY, yaws[s]);
                    }
            }

            var doorLocal = starts[o.door] + dirs[o.door] * (((o.door % 2 == 0 ? cx : cz) / 2 + 0.5f) * CELL);
            var door = new GameObject("DoorPoint").transform;
            door.SetParent(g, false);
            door.localPosition = doorLocal + outs[o.door] * 1.8f;
            door.localRotation = Quaternion.LookRotation(outs[o.door]);

            var tb = g.gameObject.AddComponent<TownBuilding>();
            tb.buildingId = id; tb.kind = kind; tb.doorPoint = door;
            return g;
        }

        string WallPiece(BOpt o, int side, int i, int n, int story)
        {
            if (side == o.door && i == n / 2 && story == 0)
                return o.dbl ? (o.large ? "Wall_Door_Double_Large_01" : "Wall_Door_Double_01") : (o.large ? "Wall_Door_Large_01" : "Wall_Door_01");
            double r = Rng.NextDouble();
            if (o.ruined)
            {
                if (r < 0.22) return null;
                if (r < 0.48) return "Wall_Destroyed_01";
                if (r < 0.62) return "Wall_Destroyed_02";
                return "Wall_01";
            }
            if (r < o.windows + (story > 0 ? 0.2f : 0f)) return Rng.NextDouble() < 0.25 ? "Wall_Window_Double_01" : "Wall_Window_01";
            return "Wall_01";
        }

        void GableRoof(Transform parent, float W, float D, float baseY)
        {
            bool alongX = W >= D;
            float L = alongX ? W : D, S = alongX ? D : W;
            var rg = Group(parent, "Roof", Vector3.zero, alongX ? 0f : 90f);
            int cells = Mathf.Max(1, Mathf.RoundToInt(L / CELL));
            float sz = (S * 0.5f + 0.35f) / CELL;
            float sy = Mathf.Clamp(sz, 0.7f, 1.4f);
            float oy = baseY + ROOF_RISE * sy;
            var slab = BasePf("Roof_Straight_01");
            var cap = BasePf("Roof_Cap_01");
            var sc = new Vector3(1f, sy, sz);
            for (int i = 0; i < cells; i++)
            {
                // yaw 0 covers [x-2.5, x] and slopes toward +Z; yaw 180 covers [x, x+2.5] and slopes toward -Z.
                Put(rg, slab, new Vector3(-L / 2 + (i + 1) * CELL, oy, 0f), 0f, sc);
                Put(rg, slab, new Vector3(L / 2 - (i + 1) * CELL, oy, 0f), 180f, sc);
                Put(rg, cap, new Vector3(-L / 2 + (i + 1) * CELL, oy, 0f), 0f);
            }
        }

        /// <summary>An open market stall: four posts, a small roof and a table.</summary>
        public Transform Stall(string id, float x, float z, float yaw)
        {
            var g = Group(bldGroup, id, new Vector3(x, 0f, z), yaw);
            blocked.Add(Footprint(x, z, 3f, 3f, yaw, 0.3f));
            var pil = BasePf("Pillar_01");
            foreach (var sx in new[] { -1.1f, 1.1f })
                foreach (var sz in new[] { -1.1f, 1.1f })
                    Put(g, pil, new Vector3(sx, 0f, sz), 0f, new Vector3(1f, 0.8f, 1f));
            GableRoof(g, CELL, CELL, 2.4f);
            Put(g, PropPf("Table_01"), new Vector3(0f, 0f, 0.2f), 0f);
            var tb = g.gameObject.AddComponent<TownBuilding>();
            tb.buildingId = id; tb.kind = TownBuildingKind.Stall;
            var door = new GameObject("DoorPoint").transform;
            door.SetParent(g, false); door.localPosition = new Vector3(0f, 0f, -2.2f); door.localRotation = Quaternion.LookRotation(Vector3.back);
            tb.doorPoint = door;
            return g;
        }

        /// <summary>
        /// A row of houses along the line a-b, set back from it and facing it. side is +1 or -1 (which side of the line).
        /// Sizes vary at random. Returns the number built.
        /// </summary>
        public int Row(string prefix, Vector3 a, Vector3 b, float setback, int side, int minCx, int maxCx, int minCz, int maxCz, float gap, float twoStoryChance, float ruinedChance = 0f)
        {
            var d = b - a; d.y = 0f;
            float len = d.magnitude;
            d /= len;
            var n = new Vector3(d.z, 0f, -d.x) * side;
            float cur = 1.0f;
            int built = 0;
            while (true)
            {
                int cx = Rng.Next(minCx, maxCx + 1), cz = Rng.Next(minCz, maxCz + 1);
                float w = cx * CELL;
                if (cur + w > len - 0.5f) break;
                var onLine = a + d * (cur + w * 0.5f);
                var c = onLine + n * (setback + cz * CELL * 0.5f);
                float yaw = Face(c.x, c.z, onLine.x, onLine.z);
                if (FreeFootprint(c.x, c.z, cx, cz, yaw, 0.5f))
                {
                    var o = new BOpt();
                    o.stories = Rng.NextDouble() < twoStoryChance ? 2 : 1;
                    bool ruin = Rng.NextDouble() < ruinedChance;
                    o.ruined = ruin;
                    o.large = Rng.NextDouble() < 0.2;
                    o.windows = 0.5f;
                    Bld(prefix + (++built), cz >= 3 && cx >= 3 ? TownBuildingKind.Shop : TownBuildingKind.House, c.x, c.z, cx, cz, yaw, o);
                }
                cur += w + gap;
            }
            return built;
        }

        // ---------- walls, gates, anchors, scenery ----------

        /// <summary>A straight run of wall from a to b. gapCentres are distances along the run where a doorway of gapHalf*2 is left open.</summary>
        public void WallRun(Vector3 a, Vector3 b, string piece, float[] gapCentres, float gapHalf, bool ruined, bool pillars)
        {
            var d = b - a; d.y = 0f;
            float len = d.magnitude;
            d /= len;
            float yaw = Mathf.Atan2(d.z, -d.x) * Mathf.Rad2Deg;   // local -X must point along the run
            int n = Mathf.Max(1, Mathf.RoundToInt(len / CELL));
            float step = len / n;
            var sc = new Vector3(step / CELL, 1f, 1f);
            var pil = BasePf("Pillar_01");
            for (int i = 0; i < n; i++)
            {
                float mid = (i + 0.5f) * step;
                bool skip = false;
                if (gapCentres != null) foreach (var gc in gapCentres) if (Mathf.Abs(mid - gc) < gapHalf) skip = true;
                if (skip) continue;
                string pn = piece;
                if (ruined)
                {
                    double r = Rng.NextDouble();
                    if (r < 0.2) continue;
                    pn = r < 0.5 ? "Wall_Destroyed_01" : r < 0.65 ? "Wall_Destroyed_02" : piece;
                }
                Put(walls, BasePf(pn), a + d * (i * step), yaw, pn.StartsWith("Wall_Destroyed") ? Vector3.one : sc);
            }
            if (pillars) { Put(walls, pil, a, 0f); Put(walls, pil, b, 0f); }
            if (gapCentres != null && pillars)
                foreach (var gc in gapCentres)
                {
                    Put(walls, pil, a + d * (gc - gapHalf), 0f);
                    Put(walls, pil, a + d * (gc + gapHalf), 0f);
                }
            blocked.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.9f, Mathf.Min(a.z, b.z) - 0.9f, Mathf.Max(a.x, b.x) + 0.9f, Mathf.Max(a.z, b.z) + 0.9f));
        }

        /// <summary>
        /// A town entrance/exit: two posts (optionally a lintel), a trigger volume and an arrival point just inside.
        /// outward is the direction that leads away from the town.
        /// </summary>
        public TownGate Gate(string id, TownGateKind kind, Vector3 pos, Vector3 outward, float width, bool arch)
        {
            outward.y = 0f; outward.Normalize();
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            var g = Group(gates, "Gate_" + id, pos, yaw);
            var pil = BasePf("Pillar_01");
            Put(g, pil, new Vector3(-width / 2 - 0.25f, 0f, 0f), 0f, new Vector3(1.3f, 1f, 1.3f));
            Put(g, pil, new Vector3(width / 2 + 0.25f, 0f, 0f), 0f, new Vector3(1.3f, 1f, 1.3f));
            if (arch)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(width / CELL));
                float step = width / n;
                for (int i = 0; i < n; i++)
                    Put(g, BasePf("Wall_Half_01"), new Vector3(-width / 2 + (i + 1) * step, WALL_H, 0f), 0f, new Vector3(step / CELL, 1f, 1f));
            }
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(width, 3f, 2.5f); col.center = new Vector3(0f, 1.5f, 0f);
            var arrive = new GameObject("Arrival").transform;
            arrive.SetParent(g, false);
            arrive.localPosition = new Vector3(0f, 0f, -4f);
            arrive.localRotation = Quaternion.identity;
            var tg = g.gameObject.AddComponent<TownGate>();
            tg.gateId = id; tg.kind = kind; tg.arrivalPoint = arrive;
            return tg;
        }

        public TownAnchor Anchor(string id, TownAnchorRole role, Vector3 pos, string note)
        {
            var g = new GameObject("Anchor_" + id);
            g.transform.SetParent(anchors, false);
            g.transform.localPosition = pos;
            var a = g.AddComponent<TownAnchor>();
            a.anchorId = id; a.role = role; a.note = note;
            return a;
        }

        /// <summary>Anchor placed on a building's doorstep.</summary>
        public TownAnchor AnchorAtDoor(string id, TownAnchorRole role, Transform building, string note)
        {
            var tb = building.GetComponent<TownBuilding>();
            var a = Anchor(id, role, Vector3.zero, note);
            a.transform.position = tb.doorPoint.position;
            a.transform.rotation = tb.doorPoint.rotation;
            return a;
        }

        public void Prop(string name, float x, float z, float yaw, float scale)
        {
            Put(scenery, PropPf(name), new Vector3(x, GROUND_TOP * 0.5f, z), yaw, Vector3.one * scale);
            blocked.Add(new Rect(x - 0.6f, z - 0.6f, 1.2f, 1.2f));
        }

        /// <summary>A statue on a plinth.</summary>
        public void Monument(float x, float z, float scale)
        {
            Put(scenery, PropPf("Plinth_01"), new Vector3(x, 0.16f, z), 0f, Vector3.one * scale);
            Put(scenery, PropPf("Statue_01"), new Vector3(x, 0.3f * scale, z), Rng.Next(4) * 90f, Vector3.one * scale);
            blocked.Add(new Rect(x - 1.8f, z - 1.8f, 3.6f, 3.6f));
        }

        /// <summary>Scatter environment prefabs (trees, rocks, bushes...) wherever nothing is reserved. Returns how many were placed.</summary>
        public int Scatter(string[] envNames, int count, float halfX, float halfZ, float minRadius, float margin, float minScale, float maxScale)
        {
            int placed = 0;
            for (int attempt = 0; attempt < count * 10 && placed < count; attempt++)
            {
                float x = (float)(Rng.NextDouble() * 2 - 1) * halfX, z = (float)(Rng.NextDouble() * 2 - 1) * halfZ;
                if (new Vector2(x, z).magnitude < minRadius) continue;
                var r = new Rect(x - margin, z - margin, margin * 2, margin * 2);
                if (!Free(r)) continue;
                float s = minScale + (float)Rng.NextDouble() * (maxScale - minScale);
                Put(scenery, EnvPf(envNames[Rng.Next(envNames.Length)]), new Vector3(x, 0f, z), (float)Rng.NextDouble() * 360f, Vector3.one * s);
                blocked.Add(r);
                placed++;
            }
            return placed;
        }

        // ---------- saving ----------

        public const string OutDir = "Assets/Journey3D/Towns/Prefabs/";

        public string Save(string fileName, string townName, string description, Vector2 size)
        {
            var tr = Root.GetComponent<TownRoot>();
            tr.townName = townName; tr.description = description; tr.size = size;
            Root.name = fileName;
            string path = OutDir + fileName + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(Root, path);
            Object.DestroyImmediate(Root);
            return path;
        }
    }
}
