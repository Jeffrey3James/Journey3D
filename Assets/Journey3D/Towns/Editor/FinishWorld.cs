using System.Collections.Generic;
using System.Linq;
using GameModel;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    /// <summary>
    /// Tools > Journey3D > Finish World
    /// Fills whatever the other builders have left empty in OpenWorld: the Ice Outpost, the four cities with no town,
    /// the marked story sites (S-01, S-03, F-01, B-01) and farms, ruins, camps and standing stones on the bare land.
    /// Run Build Open World first. Everything new (except the Ice Outpost) is under "FinishedWorld", and a rerun replaces it.
    /// It never changes the terrain's shape. New places sit on the ground as it is; only trees and rocks under them are removed.
    /// </summary>
    public static class FinishWorld
    {
        const string ScenePath = "Assets/Scenes/OpenWorld.unity";
        const string RootName = "FinishedWorld";

        static Vector3 centre;
        static Vector2 size;
        static Transform root;
        static Terrain terrain;
        static Texture2D mask;
        static List<Bounds> taken;
        static readonly List<string> missing = new List<string>();

        static readonly string[][] Cities = {
            new[] { "ravnholm_castle", "Town_12_BanyorpKeepTown" }, new[] { "skojoldborg_hall", "Town_02_Ironhold" },
            new[] { "wolfmoor", "Town_09_Ashenmoor" }, new[] { "ironfjord", "Town_10_Pinewatch" },
        };

        // Off the playable map: beyond the western border mountains (map pixels).
        static readonly Vector2[] OffMap = {
            new Vector2(0, 270), new Vector2(110, 560), new Vector2(160, 700), new Vector2(150, 845), new Vector2(330, 865),
            new Vector2(470, 945), new Vector2(700, 985), new Vector2(1024, 1024), new Vector2(0, 1024),
        };

        // [MenuItem("Tools/Journey3D/Finish World")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (GameObject.Find("OpenWorldGen") == null) { Debug.LogError("Finish World: run Tools > Journey3D > Build Open World first."); return; }
            if (GameObject.Find("Region_IceOutpost") == null)
            {
                IceOutpostBuilder.Build();   // opens and saves the scene itself
                scene = EditorSceneManager.GetActiveScene();
            }

            var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
            terrain = GameObject.Find("OpenWorldGen").GetComponentInChildren<Terrain>();
            if (area == null || terrain == null) { Debug.LogError("Finish World: OpenWorld needs a MapAreaAuthoring and the open world terrain."); return; }
            var so = new SerializedObject(area);
            size = so.FindProperty("size").vector2Value;
            Vector2 offset = so.FindProperty("centreOffset").vector2Value;
            centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
            centre.y = 0f;
            mask = new Texture2D(2, 2) { wrapMode = TextureWrapMode.Clamp };
            mask.LoadImage(System.IO.File.ReadAllBytes("Assets/Journey3D/World/OpenWorld_mask.png"));

            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            root = new GameObject(RootName).transform;
            missing.Clear();
            Physics.SyncTransforms();

            foreach (var city in Cities) City(city[0], city[1]);

            Site("Homestead S-01", 832, 436, 18f, 101, Homestead);
            Site("Simone's Cabin S-03", 769, 628, 12f, 103, Cabin);
            Site("Sealed Barrow Gate F-01", 709, 561, 16f, 104, BarrowGate);
            Site("Banyorp Hideout B-01", 641, 630, 16f, 105, Hideout);

            Countryside();

            Object.DestroyImmediate(mask);
            EditorUtility.SetDirty(terrain.terrainData);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeTransform = root;
            if (missing.Count > 0) Debug.LogWarning("Finish World: prefabs not found: " + string.Join(", ", missing.Distinct()));
            Debug.Log($"Finish World: {root.childCount} places built.", root);
        }

        static Vector3 World(float px, float py) => centre + new Vector3(
            (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

        // ---------- cities ----------

        static void City(string id, string file)
        {
            var site = WorldSites.All.First(s => s.Id == id);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TownKit.OutDir + file + ".prefab");
            if (prefab == null) { missing.Add(file); return; }
            var town = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            town.name = site.Name;
            town.transform.position = OnGround(World(site.X, site.Y));
            town.transform.localScale = Vector3.one * 0.8f;
            var ground = town.transform.Find("Ground");
            if (ground != null) ground.gameObject.SetActive(false);

            var renderers = town.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float reach = Mathf.Max(b.extents.x, b.extents.z);
            if (Unevenness(town.transform.position, reach * 0.7f) > 1.5f)
                Debug.LogWarning("Finish World: the ground under " + site.Name + " is uneven. Check it, or move the town by hand.", town);
            ClearGrowth(b.center, reach + 2f);
        }

        // ---------- places ----------

        static void Site(string name, float px, float py, float radius, int seed, System.Action<TownKit> layout)
        {
            if (!FindFlat(World(px, py), radius, out var at))
            {
                Debug.LogWarning("Finish World: no level ground for " + name + ", so it was left out.");
                return;
            }
            var kit = new TownKit(seed);
            kit.Root.name = name;
            layout(kit);
            missing.AddRange(kit.Missing);
            kit.Root.transform.SetParent(root, false);
            // Turn the front (-Z) toward the nearest road.
            var road = NearestRoad(at);
            var to = road - at;
            to.y = 0f;
            float yaw = to.sqrMagnitude > 1f ? Mathf.Atan2(-to.x, -to.z) * Mathf.Rad2Deg : 0f;
            kit.Root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var tr = kit.Root.GetComponent<TownRoot>();
            tr.townName = name;
            tr.size = Vector2.one * radius * 2f;
            ClearGrowth(at, radius);
        }

        static void Homestead(TownKit k)
        {
            k.Bld("House", TownBuildingKind.House, -6, 5, 4, 3, 0, new BOpt { large = true });
            k.Bld("Barn", TownBuildingKind.Barn, 8, 6, 4, 4, 0, new BOpt { dbl = true, large = true, windows = 0.1f });
            k.DirtPatch(0, -6, 18, 10);
            k.WallRun(TownKit.V(-13, -13), TownKit.V(13, -13), "Wall_Half_01", new[] { 13f }, 2.5f, false, true);
            k.WallRun(TownKit.V(-13, -13), TownKit.V(-13, 0), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(TownKit.V(13, -13), TownKit.V(13, 0), "Wall_Half_01", null, 0f, false, true);
            k.Prop("Sack_Stack_01", 6, 0, 20, 1f);
            k.Prop("Barrel_Wood_01", -2, 1, 0, 1f);
            k.Prop("Crate_01", -10, 1, 35, 1f);
        }

        static void Cabin(TownKit k)
        {
            k.Bld("Cabin", TownBuildingKind.Hut, 0, 3, 3, 2, 0, new BOpt { windows = 0.35f });
            k.DirtPatch(0, -3, 8, 6);
            k.Prop("Barrel_Wood_02", 5, 2, 0, 1f);
            k.Prop("Table_01", -4, -3, 15, 1f);
            k.Prop("Chair_01", -4, -4.2f, 0, 1f);
            k.Scatter(new[] { "Tree_Pine_01", "Tree_Pine_02" }, 10, 11, 11, 8f, 1f, 0.8f, 1.2f);
        }

        static void BarrowGate(TownKit k)
        {
            var s = k.Group(k.Root.transform, "Gate", Vector3.zero, 0f);
            k.Put(s, k.EnvPf("Cliff_Arch_01"), TownKit.V(0, 4), 0f);
            k.Put(s, k.EnvPf("Rock_01"), TownKit.V(0, 5), 40f, Vector3.one * 2.5f);   // the seal
            foreach (var x in new[] { -5f, 5f })
                for (int i = 0; i < 3; i++)
                    k.Put(s, k.PropPf("Statue_02"), TownKit.V(x, -2f - i * 4f), x < 0 ? 90f : 270f, Vector3.one);
            k.DirtPatch(0, -5, 7, 14);
            k.Scatter(new[] { "Tree_Dead_01", "Tree_Dead_02", "Rock_02", "Rock_03" }, 16, 14, 14, 10f, 1f, 0.9f, 1.5f);
            k.Anchor("barrow_gate", TownAnchorRole.Generic, TownKit.V(0, 0), "The sealed gate");
        }

        static void Hideout(TownKit k)
        {
            k.DirtPatch(0, 0, 22, 22);
            k.WallRun(TownKit.V(-12, -12), TownKit.V(12, -12), "Wall_01", new[] { 12f }, 2.5f, true, true);
            k.WallRun(TownKit.V(-12, 12), TownKit.V(12, 12), "Wall_01", null, 0f, true, true);
            k.WallRun(TownKit.V(-12, -12), TownKit.V(-12, 12), "Wall_01", null, 0f, true, true);
            k.WallRun(TownKit.V(12, -12), TownKit.V(12, 12), "Wall_01", null, 0f, true, true);
            k.Bld("LongHouse", TownBuildingKind.Barracks, 0, 6, 5, 3, 0, new BOpt { large = true, windows = 0.2f });
            k.Stall("LootStall", -7, -3, 90);
            k.Prop("Chest_01", 7, 0, 270, 1f);
            k.Prop("Crate_02", 8, -3, 10, 1f);
            k.Prop("Barrel_Wood_03", 7, -5, 0, 1f);
        }

        // ---------- countryside ----------

        static void Countryside()
        {
            taken = new List<Bounds>();
            var skip = new HashSet<string> { "OpenWorldGen", "WorldSites", "RoomCenter", "MapArea" };
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (skip.Contains(go.name)) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) Take(r.bounds);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Take(c.bounds);
            }

            var rng = new System.Random(77);
            var spots = new List<Vector3>();
            for (float py = 60; py < 1000; py += 50)
                for (float px = 30; px < 1000; px += 50)
                {
                    float x = px + rng.Next(-15, 16), y = py + rng.Next(-15, 16);
                    var p = World(x, y);
                    if (Off(x, y) || !Dry(p, 12f) || (NearestRoad(p) - p).magnitude < 14f) continue;
                    if (WorldSites.All.Any(s => (World(s.X, s.Y) - p).magnitude < (s.Kind == WorldSites.SiteKind.City ? 45f : 22f))) continue;
                    if (taken.Any(b => b.SqrDistance(new Vector3(p.x, b.center.y, p.z)) < 16f * 16f)) continue;
                    if (spots.Any(s => (s - p).magnitude < 36f)) continue;
                    spots.Add(p);
                }

            for (int i = 0; i < spots.Count; i++)
            {
                var p = spots[i];
                var px = (p.x - centre.x) / size.x * WorldSites.MapPixels + WorldSites.MapPixels / 2f;
                var py = WorldSites.MapPixels / 2f - (p.z - centre.z) / size.y * WorldSites.MapPixels;
                switch (i % 4)
                {
                    case 0: Site("Farm " + (i + 1), px, py, 10f, 200 + i, Farm); break;
                    case 1: Site("Ruin " + (i + 1), px, py, 9f, 200 + i, Ruin); break;
                    case 2: Site("Camp " + (i + 1), px, py, 7f, 200 + i, Camp); break;
                    default: Site("Standing Stones " + (i + 1), px, py, 8f, 200 + i, Stones); break;
                }
            }
        }

        static void Take(Bounds b)
        {
            if (Mathf.Max(b.extents.x, b.extents.z) < 150f) taken.Add(b);   // skip map-sized planes
        }

        static void Farm(TownKit k)
        {
            k.Bld("Farmhouse", TownBuildingKind.House, -3, 3, k.Rng.Next(3, 5), 2, 0, new BOpt());
            k.DirtPatch(3, -3, 9, 7);
            k.WallRun(TownKit.V(-2, -7), TownKit.V(8, -7), "Wall_Half_01", null, 0f, false, true);
            k.Prop("Sack_01", 4, 2, 0, 1f);
            k.Prop("Barrel_Wood_01", 3, 4, 0, 1f);
        }

        static void Ruin(TownKit k)
        {
            k.Bld("Ruin", TownBuildingKind.Ruin, 0, 0, k.Rng.Next(3, 6), 3, k.Rng.Next(360), new BOpt { ruined = true });
            k.Scatter(new[] { "Rock_02", "Rock_03", "Tree_Dead_01", "Log_01" }, 8, 9, 9, 6f, 0.8f, 0.7f, 1.3f);
        }

        static void Camp(TownKit k)
        {
            k.DirtPatch(0, 0, 8, 8);
            for (int i = 0; i < 3; i++) k.Prop(i == 1 ? "Barrel_Wood_02" : "Crate_01", -3 + i * 3, 3, k.Rng.Next(360), 1f);
            k.Prop("Sack_Stack_02", -3, -1, 30, 1f);
            k.Scatter(new[] { "Log_01", "Log_02", "Stump_01" }, 4, 4, 4, 1.5f, 0.6f, 0.9f, 1.1f);
        }

        static void Stones(TownKit k)
        {
            var g = k.Group(k.Root.transform, "Stones", Vector3.zero, 0f);
            for (int i = 0; i < 7; i++)
            {
                var at = Quaternion.Euler(0f, i * 360f / 7f, 0f) * Vector3.forward * 5f;
                k.Put(g, k.EnvPf("Rock_0" + (1 + k.Rng.Next(3))), at, k.Rng.Next(360), new Vector3(0.7f, 2.2f, 0.7f));
            }
        }

        // ---------- land ----------

        static bool Off(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = OffMap.Length - 1; i < OffMap.Length; j = i++)
                if ((OffMap[i].y > y) != (OffMap[j].y > y) &&
                    x < (OffMap[j].x - OffMap[i].x) * (y - OffMap[i].y) / (OffMap[j].y - OffMap[i].y) + OffMap[i].x) inside = !inside;
            return inside;
        }

        static bool Dry(Vector3 p, float radius)
        {
            foreach (var d in new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var q = p + d * radius;
                var m = mask.GetPixelBilinear((q.x - centre.x) / size.x + 0.5f, (q.z - centre.z) / size.y + 0.5f);
                if (m.r < 0.9f || m.g > 0.25f) return false;
            }
            return true;
        }

        static Vector3 NearestRoad(Vector3 p)
        {
            var best = p + Vector3.one * 1000f;
            foreach (var road in WorldSites.Roads)
                for (int i = 0; i + 3 < road.Length; i += 2)
                {
                    Vector3 a = World(road[i], road[i + 1]), b = World(road[i + 2], road[i + 3]);
                    var q = a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
                    if ((q - p).sqrMagnitude < (best - p).sqrMagnitude) best = q;
                }
            return best;
        }

        static float Ground(Vector3 p) => terrain.SampleHeight(p) + terrain.transform.position.y;

        // Flat land sits 5 cm under y = 0, so things placed on it go 5 cm above the ground.
        static Vector3 OnGround(Vector3 p) => new Vector3(p.x, Ground(p) + 0.05f, p.z);

        /// <summary>Difference between the highest and lowest ground in a circle, in metres.</summary>
        static float Unevenness(Vector3 at, float radius)
        {
            float min = Ground(at), max = min;
            for (float x = -radius; x <= radius; x += 2f)
                for (float z = -radius; z <= radius; z += 2f)
                {
                    if (x * x + z * z > radius * radius) continue;
                    float h = Ground(at + new Vector3(x, 0f, z));
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
            return max - min;
        }

        /// <summary>The level, dry spot closest to 'near' (within 24 m). Nothing is moved to make one.</summary>
        static bool FindFlat(Vector3 near, float radius, out Vector3 at)
        {
            for (float away = 0f; away <= 24f; away += 4f)
                for (int turn = 0; turn < 360; turn += 30)
                {
                    var p = near + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * away;
                    if (Ground(p) > -0.5f && Unevenness(p, radius * 0.8f) < 1f) { at = OnGround(p); return true; }
                }
            at = near;
            return false;
        }

        /// <summary>Removes terrain trees and scattered rocks in a circle. The terrain's shape is left alone.</summary>
        static void ClearGrowth(Vector3 at, float radius)
        {
            var data = terrain.terrainData;
            var origin = terrain.transform.position;
            data.treeInstances = data.treeInstances.Where(t =>
            {
                var w = Vector3.Scale(t.position, data.size) + origin;
                return new Vector2(w.x - at.x, w.z - at.z).magnitude > radius;
            }).ToArray();

            var gen = GameObject.Find("OpenWorldGen").transform;
            foreach (var r in gen.GetComponentsInChildren<MeshRenderer>())
            {
                var b = r.bounds;
                if (Mathf.Max(b.extents.x, b.extents.z) < 6f && new Vector2(b.center.x - at.x, b.center.z - at.z).magnitude < radius)
                    r.gameObject.SetActive(false);
            }
        }
    }
}
