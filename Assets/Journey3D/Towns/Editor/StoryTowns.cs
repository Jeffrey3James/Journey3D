using System.Collections.Generic;
using System.IO;
using GameModel;
using GameUnity;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    /// <summary>
    /// Wolfmoor and Ironfjord, the two war outposts on the OpenWorld map. Kept apart from the twelve
    /// generic towns so that building these never overwrites those prefabs.
    /// Metres, town centre at (0,0), +Z is north.
    /// </summary>
    public static class StoryTowns
    {
        static readonly TownLayouts.Def[] All =
        {
            new TownLayouts.Def { file = "Town_Wolfmoor", name = "Wolfmoor", seed = 1301, size = new Vector2(64, 64), build = Wolfmoor,
                description = "Moorland hunting outpost in boulder country. Palisade, hunt hall, wolf pen, war camp; road east, moor trail west." },
            new TownLayouts.Def { file = "Town_Ironfjord", name = "Ironfjord", seed = 1302, size = new Vector2(68, 68), build = Ironfjord,
                description = "Iron outpost at a three-road junction. Longhall, forge, fjord water to the southwest, deep mine under the north ridge." },
        };

        static readonly string[] Rocks = { "Rock_01", "Rock_02", "Rock_03", "Rock_04", "Rock_05" };
        static readonly string[] Moor = { "Rock_01", "Rock_03", "Rock_06", "Rock_08", "Tree_Dead_01", "Tree_Dead_02", "Bush_01" };
        static readonly string[] Pines = { "Tree_Pine_01", "Tree_Pine_02", "Tree_Pine_03" };

        static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        static Transform House(TownKit k, string id, TownBuildingKind kind, float x, float z, int cx, int cz, float faceX, float faceZ, BOpt o = null)
        {
            return k.Bld(id, kind, x, z, cx, cz, TownKit.Face(x, z, faceX, faceZ), o ?? new BOpt());
        }

        static void Tower(TownKit k, string id, float x, float z)
        {
            House(k, id, TownBuildingKind.Tower, x, z, 2, 2, 0, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, windows = 0.25f });
        }

        // ---------------------------------------------------------------- Wolfmoor

        static void Wolfmoor(TownKit k)
        {
            k.Ground("Dirt", 34, 34);
            k.Road(V(0, 0), V(32, 0));    // to Ironfjord
            k.Road(V(-32, 0), V(0, 0));   // out to the moor

            var hall = House(k, "HuntHall", TownBuildingKind.Keep, 0, 18, 7, 3, 0, 0, new BOpt { large = true, dbl = true, windows = 0.3f });
            var barracks = House(k, "Barracks", TownBuildingKind.Barracks, -16, 14, 4, 2, -16, 0);
            var smith = House(k, "Fletcher", TownBuildingKind.Smithy, 16, 14, 3, 2, 16, 0);
            var inn = House(k, "MoorInn", TownBuildingKind.Inn, 14, -12, 4, 3, 14, 0, new BOpt { stories = 2 });
            House(k, "Hut1", TownBuildingKind.Hut, -5, -10, 2, 2, -5, 0);
            House(k, "Hut2", TownBuildingKind.Hut, 3, -13, 2, 2, 3, 0);
            House(k, "Hut3", TownBuildingKind.Hut, 22, -22, 3, 2, 22, 0);
            var tanner = House(k, "Tannery", TownBuildingKind.Shop, -4, -23, 3, 2, -4, 0);

            // wolf pen, open on the north side
            k.WallRun(V(-25, -24), V(-11, -24), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(-25, -12), V(-11, -12), "Wall_Half_01", new[] { 7f }, 2f, false, true);
            k.WallRun(V(-25, -24), V(-25, -12), "Wall_Half_01", null, 0f, false, false);
            k.WallRun(V(-11, -24), V(-11, -12), "Wall_Half_01", null, 0f, false, false);
            k.Reserve(new Rect(-25, -24, 14, 12));
            k.Prop("Skull_01", -22, -21, 40, 1f); k.Prop("Skull_01", -15, -18, 200, 1f);
            k.Prop("Food_Meat_01", -19, -16, 0, 1.5f);

            // muster fire and Jedburg's war camp by the east road
            k.Prop("Pot_01", 0, 8, 0, 1.6f);
            k.Prop("Crate_01", 21, 6, 15, 1f); k.Prop("Barrel_Wood_01", 23, 7, 0, 1f); k.Prop("Sack_Stack_01", 25, 5.5f, 0, 1f);
            k.Prop("Table_01", 19, 7, 0, 1f);

            Tower(k, "TowerNW", -25, 25); Tower(k, "TowerNE", 25, 25);
            Tower(k, "TowerSW", -26, -28); Tower(k, "TowerSE", 26, -28);

            // palisade
            k.WallRun(V(-32, 31), V(32, 31), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(-32, -32), V(32, -32), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(-32, -32), V(-32, 31), "Wall_Half_01", new[] { 32f }, 3.5f, false, true);
            k.WallRun(V(32, -32), V(32, 31), "Wall_Half_01", new[] { 32f }, 3.5f, false, true);

            k.Gate("EastRoad", TownGateKind.Both, V(32, 0), V(1, 0), 6f, true);
            k.Gate("MoorTrail", TownGateKind.Both, V(-32, 0), V(-1, 0), 5f, false);

            k.AnchorAtDoor("HuntHall", TownAnchorRole.Elder, hall, "Hunt master's door");
            k.AnchorAtDoor("Barracks", TownAnchorRole.Barracks, barracks, "Barracks");
            k.AnchorAtDoor("Fletcher", TownAnchorRole.Smith, smith, "Fletcher and blades");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "Moor inn");
            k.AnchorAtDoor("Tannery", TownAnchorRole.Market, tanner, "Pelt trader");
            k.Anchor("Jedburg", TownAnchorRole.QuestGiver, V(21, 3.5f), "War camp by the east road");
            k.Anchor("MusterFire", TownAnchorRole.Plaza, V(3, 8), "Yard in front of the hunt hall");
            k.Anchor("WolfPen", TownAnchorRole.Spawn, V(-18, -18), "Spawn point for the wolf variants");

            k.Scatter(Moor, 110, 42, 42, 34f, 2f, 0.9f, 2f);
        }

        // ---------------------------------------------------------------- Ironfjord

        static void Ironfjord(TownKit k)
        {
            k.Ground("Grass", 36, 36);
            k.DirtPatch(0, 8, 30, 24);
            k.Road(V(0, 0), V(34, 0));    // to the Ravnholm road
            k.Road(V(-34, 0), V(0, 0));   // to Wolfmoor
            k.Road(V(0, -34), V(0, 0));   // to Hrafnsby
            k.Road(V(0, 0), V(0, 22));    // to the mine

            // fjord inlet, southwest, with a plank jetty
            Fit(k, "Water_Plane_01", -23, -23, 22, 20, 0.14f);
            k.Reserve(new Rect(-34, -33, 22, 20));
            for (int i = 0; i < 7; i++)
                Put(k, k.PropPf("Plank_01"), new Vector3(-11.5f - i * 1.1f, 0.25f, -21f), 90f, new Vector3(1.6f, 1f, 4f));
            for (int i = 0; i < 9; i++)
            {
                if (i != 3 && i != 4) Fit(k, Rocks[i % 5], -34 + i * 2.6f, -12.5f, 2.4f, 2f, 0.9f);
                if (i != 5) Fit(k, Rocks[(i + 2) % 5], -11, -33 + i * 2.4f, 2f, 2.2f, 0.9f);   // gap for the jetty
            }

            var hall = House(k, "Longhall", TownBuildingKind.Keep, -15, 12, 6, 3, -15, 0, new BOpt { large = true, dbl = true, windows = 0.3f });
            var forge = House(k, "Forge", TownBuildingKind.Smithy, 12, 11, 3, 3, 0, 11, new BOpt { windows = 0.1f });
            var barracks = House(k, "Barracks", TownBuildingKind.Barracks, 15, 23, 5, 2, 15, 0);
            var bunk = House(k, "MinersBunk", TownBuildingKind.Barracks, -13, 22, 5, 2, -13, 0);
            var inn = House(k, "FjordInn", TownBuildingKind.Inn, 14, -12, 4, 3, 14, 0, new BOpt { stories = 2, large = true });
            var store = House(k, "OreStore", TownBuildingKind.Barn, 26, -12, 3, 3, 26, 0, new BOpt { windows = 0.05f });
            House(k, "House1", TownBuildingKind.House, 9, -26, 3, 2, 0, -26);
            House(k, "House2", TownBuildingKind.House, 22, -26, 3, 2, 22, 0);
            var sinessa = House(k, "SinessaHouse", TownBuildingKind.House, -25, -8, 2, 2, -25, -20);
            Tower(k, "Watchtower", -27, 23);

            // forge yard
            for (int i = 0; i < 4; i++) k.Prop(i % 2 == 0 ? "Barrel_Metal_01" : "Crate_01", 19 + i * 2f, 8f, i * 30f, 1f);

            // deep mine under the north ridge: the trigger completes the quest step "Go Deep Into the Mine"
            var mine = k.Gate("DeepMine", TownGateKind.ExitOnly, V(0, 26), V(0, 1), 6f, true);
            var emit = mine.gameObject.AddComponent<QuestEventEmitter>();
            emit.eventType = ConditionTypes.Reach;
            emit.eventKey = "ironfjord_deep_mine";
            emit.emitOnTrigger = true;
            emit.onlyForTag = "Player";
            emit.once = false;
            for (int i = 0; i < 4; i++)
            {
                Fit(k, Rocks[i], -6 - i * 1.5f, 28 + i * 1.5f, 5f, 5f, 5f - i * 0.5f);
                Fit(k, Rocks[4 - i], 6 + i * 1.5f, 28 + i * 1.5f, 5f, 5f, 5f - i * 0.5f);
            }
            for (int i = 0; i < 12; i++)
                Fit(k, Rocks[i % 5], -33 + i * 6f, 34, 7f, 5f, 4f + (i % 3));

            // outpost walls: the ridge guards the north and the water guards the southwest
            k.WallRun(V(34, -34), V(34, 30), "Wall_01", new[] { 34f }, 3.5f, false, true);
            k.WallRun(V(-34, -11), V(-34, 30), "Wall_01", new[] { 11f }, 3.5f, false, true);
            k.WallRun(V(-9, -34), V(34, -34), "Wall_01", new[] { 9f }, 3.5f, false, true);

            k.Gate("EastGate", TownGateKind.Both, V(34, 0), V(1, 0), 6f, true);
            k.Gate("WestGate", TownGateKind.Both, V(-34, 0), V(-1, 0), 6f, true);
            k.Gate("SouthGate", TownGateKind.Both, V(0, -34), V(0, -1), 6f, true);

            k.AnchorAtDoor("Longhall", TownAnchorRole.Mayor, hall, "Longhall door");
            k.AnchorAtDoor("Forge", TownAnchorRole.Smith, forge, "Forge");
            k.AnchorAtDoor("Barracks", TownAnchorRole.Barracks, barracks, "Barracks");
            k.AnchorAtDoor("MinersBunk", TownAnchorRole.Home, bunk, "Miners' bunkhouse");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "Fjord inn");
            k.AnchorAtDoor("OreStore", TownAnchorRole.Storage, store, "Ore store");
            k.AnchorAtDoor("Sinessa", TownAnchorRole.QuestGiver, sinessa, "Sinessa's house by the water");
            k.Anchor("Christian", TownAnchorRole.Camp, V(6, -6), "Where Christian's men hold the junction");
            k.Anchor("HelgaArena", TownAnchorRole.QuestTarget, V(0, 0), "Open junction: room for a slow, heavy boss");
            k.Anchor("MineEntrance", TownAnchorRole.Mine, V(0, 22), "Just outside the mine mouth");

            k.Scatter(Pines, 60, 40, 40, 36f, 2.2f, 0.8f, 1.3f);
        }

        // ---------------------------------------------------------------- helpers

        static GameObject Put(TownKit k, GameObject prefab, Vector3 pos, float yaw, Vector3 scale)
        {
            return k.Put(k.Root.transform.Find("Scenery"), prefab, pos, yaw, scale);
        }

        /// <summary>Places an environment piece sized to w x d with its top at the given height, whatever its pivot is.</summary>
        static void Fit(TownKit k, string env, float x, float z, float w, float d, float top)
        {
            var go = Put(k, k.EnvPf(env), Vector3.zero, 0f, Vector3.one);
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            float sx = w / Mathf.Max(0.01f, b.size.x), sz = d / Mathf.Max(0.01f, b.size.z);
            float sy = Mathf.Min(sx, sz);
            go.transform.localScale = new Vector3(sx, sy, sz);
            go.transform.localPosition = new Vector3(x - b.center.x * sx, top - b.max.y * sy, z - b.center.z * sz);
        }

        // ---------------------------------------------------------------- menus

        // [MenuItem("Journey3D/Towns/Build Wolfmoor and Ironfjord")]
        public static void Build()
        {
            Directory.CreateDirectory(TownKit.OutDir);
            AssetDatabase.Refresh();
            var missing = new HashSet<string>();
            foreach (var def in All) TownBuilderMenu.BuildOne(def, missing);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (missing.Count > 0) Debug.LogWarning("[Towns] Skipped, not found:\n" + string.Join("\n", missing));
            else Debug.Log("[Towns] Built Wolfmoor and Ironfjord into " + TownKit.OutDir);
        }

        // [MenuItem("Journey3D/Towns/Place Wolfmoor and Ironfjord in OpenWorld")]
        public static void Place()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/OpenWorld.unity", OpenSceneMode.Single);
            var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
            if (area == null) { Debug.LogError("[Towns] OpenWorld has no MapAreaAuthoring."); return; }
            var so = new SerializedObject(area);
            Vector2 size = so.FindProperty("size").vector2Value;
            Vector2 offset = so.FindProperty("centreOffset").vector2Value;
            Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

            foreach (var def in All)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TownKit.OutDir + def.file + ".prefab");
                var site = System.Array.Find(WorldSites.All, s => s.Name == def.name);
                if (prefab == null || site == null) { Debug.LogWarning("[Towns] Build first: " + def.name); continue; }
                var old = GameObject.Find(def.file);
                if (old != null) Object.DestroyImmediate(old);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                go.transform.position = centre + new Vector3(
                    (site.X / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - site.Y / WorldSites.MapPixels) * size.y);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
