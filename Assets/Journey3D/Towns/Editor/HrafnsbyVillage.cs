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
    /// Hrafnsby, the Bouncing Bobbi village. Tools > Journey3D > Build Hrafnsby Village builds the prefab
    /// and places it in OpenWorld on its WorldSites point. Safe to run again.
    /// Local layout: gate at -Z, jail at +Z. It is turned 180 degrees in the world so the gate meets the road from the north.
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

            Directory.CreateDirectory(TownKit.OutDir);
            AssetDatabase.Refresh();
            var kit = new TownKit(1313);
            Layout(kit);
            var missing = new List<string>(kit.Missing);
            string path = kit.Save(FileName, "Hrafnsby", "Prison village for Bouncing Bobbi.", new Vector2(80, 80));
            if (missing.Count > 0) Debug.LogWarning("[Hrafnsby] Missing Synty prefabs:\n" + string.Join("\n", missing));

            Place(path);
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

            Jail(k);

            // Landmarks first, so the house rows fill in around them.
            var tavern = k.Bld("Tavern", TownBuildingKind.Inn, 14, 0, 5, 3, 0, new BOpt { stories = 2, large = true });
            var hall = k.Bld("TownHall", TownBuildingKind.House, -14, 0, 5, 3, 0, new BOpt { stories = 2, large = true, dbl = true });
            k.Stall("Stall_A", -10, -18, 180);
            k.Stall("Stall_B", -17, -18, 180);

            // Walled store yard for the trespass route. Its only gap is on the north side.
            var store = k.Bld("Storehouse", TownBuildingKind.Barn, 21, -27, 3, 2, 180, new BOpt { windows = 0.05f });
            k.WallRun(V(14, -31), V(28, -31), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(14, -18), V(28, -18), "Wall_Half_01", new[] { 7f }, 2f, false, true);
            k.WallRun(V(14, -31), V(14, -18), "Wall_Half_01", null, 0f, false, false);
            k.WallRun(V(28, -31), V(28, -18), "Wall_Half_01", null, 0f, false, false);

            k.Row("LaneN", V(-32, -10), V(32, -10), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0.3f);
            k.Row("LaneS", V(-32, -10), V(32, -10), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.3f);
            k.Row("MainE", V(0, -36), V(0, -14), 3.5f, 1, 2, 3, 2, 2, 1.5f, 0.2f);
            k.Row("MainW", V(0, -36), V(0, -14), 3.5f, -1, 2, 3, 2, 2, 1.5f, 0.2f);

            k.Gate("Main", TownGateKind.Both, V(0, -37), V(0, -1), 6f, true);

            // Quest spots
            k.Anchor("DropOff", TownAnchorRole.Spawn, V(1, -34), "Jedburg drops the player off here");
            k.Anchor("Arrest_Trespass", TownAnchorRole.QuestTarget, V(21, -22), "Inside the walled store yard");
            k.AnchorAtDoor("Arrest_Pickpocket", TownAnchorRole.QuestTarget, k.Root.transform.Find("Buildings/Stall_A"), "Mark standing at the stalls");
            k.AnchorAtDoor("Arrest_Official", TownAnchorRole.QuestTarget, hall, "Official on the town hall step");
            k.AnchorAtDoor("Arrest_Tavern", TownAnchorRole.Inn, tavern, "Tavern brawl cutscene");
            k.AnchorAtDoor("Storehouse", TownAnchorRole.Storage, store, "Storehouse door");

            var trees = new[] { "Tree_01", "Tree_02", "Tree_Pine_01", "Bush_01" };
            k.Scatter(trees, 60, 40, 40, 28f, 2.5f, 0.8f, 1.3f);
        }

        // Roofless 20 x 15 m block so the camera can see in: three cells along the back, a corridor in front.
        static void Jail(TownKit k)
        {
            var jail = k.Bld("Jail", TownBuildingKind.Barracks, 0, 22, 8, 6, 0, new BOpt { roof = RoofKind.None, large = true, windows = 0.1f });

            // Cell fronts, with a doorway into each.
            k.WallRun(V(-10, 24), V(10, 24), "Wall_01", new[] { 3.75f, 11.25f, 16.25f }, 1.2f, false, false);
            k.WallRun(V(-3.75f, 24), V(-3.75f, 29.5f), "Wall_01", null, 0f, false, true);
            k.WallRun(V(3.75f, 24), V(3.75f, 29.5f), "Wall_01", null, 0f, false, true);

            k.Anchor("Cell_Player", TownAnchorRole.Spawn, V(-7, 27), "Where the player wakes after the arrest");
            var bobbi = k.Anchor("Cell_Bobbi", TownAnchorRole.QuestGiver, V(0, 27), "Bobby");
            bobbi.gameObject.AddComponent<InteractableMarker>().id = BouncingBobbiModel.Who.Bobbi.Value;
            k.Anchor("Riot_Bribe", TownAnchorRole.QuestTarget, V(-6, 19), "Guard who takes a bribe");
            k.Anchor("Riot_Self", TownAnchorRole.QuestTarget, V(0, 19), "Start it yourself");
            k.Anchor("Riot_Frame", TownAnchorRole.QuestTarget, V(7, 27), "Prisoner to frame");

            for (int i = 0; i < BouncingBobbiModel.PrisonGuardCount; i++)
                k.Anchor("Guard_" + (i + 1), TownAnchorRole.Guard, V(-7.5f + i * 5f, 21.5f), "Spawn key " + BouncingBobbiModel.EnemyKeys.PrisonGuard);

            k.Prop("Crate_01", -8.5f, 16.5f, 15, 1f);
            k.Prop("Barrel_Wood_01", -7, 16, 0, 1f);
            k.Anchor("Hide_Body", TownAnchorRole.Storage, V(-7.5f, 17.5f), "Behind the crates");

            // "Walk Out the Front Door" completes on this trigger.
            var exit = k.AnchorAtDoor("FrontDoor", TownAnchorRole.QuestTarget, jail, "Prison front door");
            var box = exit.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(4f, 3f, 2f);
            var emit = exit.gameObject.AddComponent<QuestEventEmitter>();
            emit.eventType = ConditionTypes.Reach;
            emit.eventKey = BouncingBobbiModel.Location.PrisonFrontDoor.Value;
            emit.emitOnTrigger = true;
            emit.onlyForTag = "Player";
            emit.once = false;
        }
    }
}
