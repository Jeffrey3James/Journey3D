using System.Linq;
using GameModel;
using GameUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    /// <summary>
    /// Bouncing Bobbi's jail and quest spots, in Wolfmoor. Tools > Journey3D > Move Prison To Wolfmoor. Safe to run again.
    /// Local space is Wolfmoor's town space: the jail stands north of the Hunt Hall with its door facing the town.
    /// </summary>
    public static class WolfmoorPrison
    {
        const string FileName = "Prison_Wolfmoor";
        const string ScenePath = "Assets/Scenes/OpenWorld.unity";
        const float JailZ = 55f;

        static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        [MenuItem("Tools/Journey3D/Move Prison To Wolfmoor")]
        public static void Move()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();

            var city = all.FirstOrDefault(t => t.name == "City_Wolfmoor" && t.parent != null && t.parent.name == "Towns");
            var site = all.FirstOrDefault(t => t.name == "Wolfmoor" && t.parent != null && t.parent.name == "Towns");
            if (city == null || site == null) { Debug.LogError("[Prison] OpenWorld needs Towns/City_Wolfmoor and Towns/Wolfmoor. Nothing changed."); return; }

            HrafnsbyVillage.SavePrefab();   // the village without its jail

            var kit = new TownKit(2121);
            Layout(kit);
            if (kit.Missing.Count > 0) Debug.LogWarning("[Prison] Missing Synty prefabs:\n" + string.Join("\n", kit.Missing));
            string path = kit.Save(FileName, "Wolfmoor Prison", "Bouncing Bobbi's jail.", new Vector2(30, 30));

            // The Wolfmoor town model was left at 0,0. Put it on its map point.
            city.position = site.position;

            var old = city.Find(FileName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var prison = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
            prison.transform.SetParent(city, false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = prison;
            Debug.Log("[Prison] Jail moved to Wolfmoor.", prison);
        }

        static void Layout(TownKit k)
        {
            k.DirtPatch(0, JailZ, 26, 22);
            // path from town, going round the Hunt Hall
            k.Road(V(11, 0), V(11, 40));
            k.Road(V(0, 40), V(11, 40));
            k.Road(V(0, 40), V(0, JailZ - 15));

            Jail(k);
            k.Root.AddComponent<PrisonBreak>();   // the gameplay

            // Arrest routes, out in the town
            k.Anchor("DropOff", TownAnchorRole.Spawn, V(30, 0), "Jedburg drops the player off here");
            k.Anchor("Arrest_Trespass", TownAnchorRole.QuestTarget, V(-18, -18), "Inside the wolf pen");
            k.Anchor("Arrest_Pickpocket", TownAnchorRole.QuestTarget, V(3, 7), "Mark standing at the muster fire");
            k.Anchor("Arrest_Official", TownAnchorRole.QuestTarget, V(0, 13), "Official outside the Hunt Hall");
            k.Anchor("Arrest_Tavern", TownAnchorRole.Inn, V(14, -7), "Tavern brawl cutscene, outside the Moor Inn");
        }

        // Roofless 20 x 15 m block so the camera can see in: three cells along the back, a corridor in front.
        static void Jail(TownKit k)
        {
            var jail = k.Bld("Jail", TownBuildingKind.Barracks, 0, JailZ, 8, 6, 0, new BOpt { roof = RoofKind.None, large = true, windows = 0.1f });

            // Cell fronts, with a doorway into each.
            k.WallRun(V(-10, JailZ + 2), V(10, JailZ + 2), "Wall_01", new[] { 3.75f, 11.25f, 16.25f }, 1.2f, false, false);
            k.WallRun(V(-3.75f, JailZ + 2), V(-3.75f, JailZ + 7.5f), "Wall_01", null, 0f, false, true);
            k.WallRun(V(3.75f, JailZ + 2), V(3.75f, JailZ + 7.5f), "Wall_01", null, 0f, false, true);

            k.Anchor("Cell_Player", TownAnchorRole.Spawn, V(-7, JailZ + 5), "Where the player wakes after the arrest");
            k.Anchor("Cell_Bobbi", TownAnchorRole.QuestGiver, V(0, JailZ + 5), "Bobby");
            k.Anchor("Riot_Bribe", TownAnchorRole.QuestTarget, V(-6, JailZ - 3), "Guard who takes a bribe");
            k.Anchor("Riot_Self", TownAnchorRole.QuestTarget, V(0, JailZ - 3), "Start it yourself");
            k.Anchor("Riot_Frame", TownAnchorRole.QuestTarget, V(7, JailZ + 5), "Prisoner to frame");

            for (int i = 0; i < BouncingBobbiModel.PrisonGuardCount; i++)
                k.Anchor("Guard_" + (i + 1), TownAnchorRole.Guard, V(-7.5f + i * 5f, JailZ - 0.5f), "Spawn key " + BouncingBobbiModel.EnemyKeys.PrisonGuard);

            k.Prop("Crate_01", -8.5f, JailZ - 5.5f, 15, 1f);
            k.Prop("Barrel_Wood_01", -7, JailZ - 6, 0, 1f);
            k.Anchor("Hide_Body", TownAnchorRole.Storage, V(-7.5f, JailZ - 4.5f), "Behind the crates");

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
