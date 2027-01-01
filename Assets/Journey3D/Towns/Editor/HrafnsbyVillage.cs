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
    /// Hrafnsby Village. Tools > Journey3D > Build Hrafnsby Village builds the prefab
    /// and places it in OpenWorld on its WorldSites point. Safe to run again.
    /// Local layout: gate at -Z. It is turned 180 degrees in the world so the gate meets the road from the north.
    /// </summary>
    public static class HrafnsbyVillage
    {
        const string FileName = "Village_Hrafnsby";
        const string ScenePath = "Assets/Scenes/OpenWorld.unity";

        static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        // [MenuItem("Tools/Journey3D/Build Hrafnsby Village")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Place(SavePrefab());
        }

        /// <summary>Rebuilds the prefab only. The village already in the scene updates where it stands.</summary>
        public static string SavePrefab()
        {
            Directory.CreateDirectory(TownKit.OutDir);
            AssetDatabase.Refresh();
            var kit = new TownKit(1313);
            Layout(kit);
            var missing = new List<string>(kit.Missing);
            string path = kit.Save(FileName, "Hrafnsby", "The village Christian liberates.", new Vector2(80, 80));
            if (missing.Count > 0) Debug.LogWarning("[Hrafnsby] Missing Synty prefabs:\n" + string.Join("\n", missing));
            return path;
        }

        static void Place(string prefabPath)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
            if (area == null) { Debug.LogError("[Hrafnsby] OpenWorld has no MapAreaAuthoring."); return; }

            WorldSites.Site site = null;
            foreach (var s in WorldSites.All)
                if (s.Id == BouncingBobbiModel.Location.HrafsnbyVillage.Value) site = s;
            if (site == null) { Debug.LogError("[Hrafnsby] No WorldSites entry."); return; }

            var so = new SerializedObject(area);
            Vector2 size = so.FindProperty("size").vector2Value;
            Vector2 offset = so.FindProperty("centreOffset").vector2Value;
            Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

            var old = GameObject.Find(FileName);
            if (old != null) Object.DestroyImmediate(old);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
            go.transform.position = centre + new Vector3(
                (site.X / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - site.Y / WorldSites.MapPixels) * size.y);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = go;
            Debug.Log("[Hrafnsby] Village placed in OpenWorld.", go);
        }

        static void Layout(TownKit k)
        {
            k.Ground("Grass", 40, 40);
            k.DirtPatch(0, 22, 26, 22);
            k.Road(V(0, -36), V(0, 7));
            k.Road(V(-30, -10), V(30, -10));

            // Landmarks first, so the house rows fill in around them.
            k.Bld("Tavern", TownBuildingKind.Inn, 14, 0, 5, 3, 0, new BOpt { stories = 2, large = true });
            k.Bld("TownHall", TownBuildingKind.House, -14, 0, 5, 3, 0, new BOpt { stories = 2, large = true, dbl = true });
            k.Stall("Stall_A", -10, -18, 180);
            k.Stall("Stall_B", -17, -18, 180);

            // Walled store yard for the trespass route. Its only gap is on the north side.
            k.Bld("Storehouse", TownBuildingKind.Barn, 21, -27, 3, 2, 180, new BOpt { windows = 0.05f });
            k.WallRun(V(14, -31), V(28, -31), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(14, -18), V(28, -18), "Wall_Half_01", new[] { 7f }, 2f, false, true);
            k.WallRun(V(14, -31), V(14, -18), "Wall_Half_01", null, 0f, false, false);
            k.WallRun(V(28, -31), V(28, -18), "Wall_Half_01", null, 0f, false, false);

            k.Row("LaneN", V(-32, -10), V(32, -10), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0.3f);
            k.Row("LaneS", V(-32, -10), V(32, -10), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.3f);
            k.Row("MainE", V(0, -36), V(0, -14), 3.5f, 1, 2, 3, 2, 2, 1.5f, 0.2f);
            k.Row("MainW", V(0, -36), V(0, -14), 3.5f, -1, 2, 3, 2, 2, 1.5f, 0.2f);

            k.Gate("Main", TownGateKind.Both, V(0, -37), V(0, -1), 6f, true);

            var trees = new[] { "Tree_01", "Tree_02", "Tree_Pine_01", "Bush_01" };
            k.Scatter(trees, 60, 40, 40, 28f, 2.5f, 0.8f, 1.3f);
        }
    }
}
