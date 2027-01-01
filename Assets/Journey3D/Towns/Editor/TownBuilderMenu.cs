using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    /// <summary>
    /// Journey3D > Towns menu. Builds the twelve town prefabs into Assets/Journey3D/Towns/Prefabs
    /// and can lay all of them out in a preview scene.
    /// Rebuilding overwrites the prefabs, so make your own copy (or a prefab variant) before editing one by hand.
    /// </summary>
    public static class TownBuilderMenu
    {
        // [MenuItem("Journey3D/Towns/Build All 12 Towns")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(TownKit.OutDir);
            AssetDatabase.Refresh();
            var missing = new HashSet<string>();
            int ok = 0;
            foreach (var def in TownLayouts.All)
            {
                if (BuildOne(def, missing)) ok++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Towns] Built " + ok + "/" + TownLayouts.All.Length + " towns into " + TownKit.OutDir);
            if (missing.Count > 0)
                Debug.LogWarning("[Towns] These Synty prefabs were not found and were skipped:\n" + string.Join("\n", new List<string>(missing)));
        }

        internal static bool BuildOne(TownLayouts.Def def, HashSet<string> missing)
        {
            try
            {
                var kit = new TownKit(def.seed);
                def.build(kit);
                AutoAnchors(kit);
                foreach (var m in kit.Missing) missing.Add(m);
                kit.Save(def.file, def.name, def.description, def.size);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Towns] " + def.name + " failed: " + e);
                return false;
            }
        }

        /// <summary>Gives every building a "Door_xxx" anchor on its doorstep so every house is a ready-made quest location.</summary>
        static void AutoAnchors(TownKit kit)
        {
            var have = new HashSet<string>();
            foreach (var a in kit.Root.GetComponentsInChildren<TownAnchor>(true)) have.Add(a.anchorId);
            foreach (var b in kit.Root.GetComponentsInChildren<TownBuilding>(true))
            {
                string id = "Door_" + b.buildingId;
                if (have.Contains(id) || b.doorPoint == null) continue;
                TownAnchorRole role = TownAnchorRole.Home;
                switch (b.kind)
                {
                    case TownBuildingKind.Inn: role = TownAnchorRole.Inn; break;
                    case TownBuildingKind.Shop: case TownBuildingKind.Stall: role = TownAnchorRole.Market; break;
                    case TownBuildingKind.Smithy: role = TownAnchorRole.Smith; break;
                    case TownBuildingKind.Barn: role = TownAnchorRole.Farm; break;
                    case TownBuildingKind.Cathedral: role = TownAnchorRole.Church; break;
                    case TownBuildingKind.Keep: role = TownAnchorRole.Keep; break;
                    case TownBuildingKind.Barracks: role = TownAnchorRole.Barracks; break;
                    case TownBuildingKind.Ruin: role = TownAnchorRole.Ruin; break;
                    case TownBuildingKind.Tower: case TownBuildingKind.Gatehouse: role = TownAnchorRole.Guard; break;
                    case TownBuildingKind.Mineworks: role = TownAnchorRole.Mine; break;
                }
                kit.AnchorAtDoor(id, role, b.transform, "Auto: doorstep of " + b.buildingId);
            }
        }

        // [MenuItem("Journey3D/Towns/Create Preview Scene (all towns)")]
        public static void PreviewScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            int i = 0;
            foreach (var def in TownLayouts.All)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(TownKit.OutDir + def.file + ".prefab");
                if (pf == null) { Debug.LogWarning("[Towns] Missing " + def.file + " - run Build All first."); continue; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                go.transform.position = new Vector3((i % 4) * 140f, 0f, (i / 4) * 140f);
                i++;
            }
            string path = "Assets/Journey3D/Towns/TownPreview.unity";
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[Towns] Preview scene saved to " + path);
        }
    }
}
