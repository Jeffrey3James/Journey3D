using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Plan = CastleDungeonLayout;

/// <summary>
/// Tools > Journey To The End > Dress Castle Dungeon
/// Puts Polygon Dark Fantasy prefabs on the greybox castle, under CastleDungeon/Dressing. The greybox cubes keep their
/// colliders and only stop drawing, and nothing placed here has a collider, so the path plays as before.
/// Safe to run again. Build Castle Dungeon runs it too.
/// </summary>
public static partial class ChapterSceneBuilder
{
    const string Pack = "Assets/PolygonDarkFantasy/Prefabs";
    static Dictionary<string, GameObject> pack;

    // [MenuItem("Tools/Journey To The End/Dress Castle Dungeon")]
    static void DressCastleDungeon()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenesDir + "BanyorpCastle.unity", OpenSceneMode.Single);
        foreach (var top in scene.GetRootGameObjects())
            if (top.name == DungeonRoot)
            {
                Dress(top.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                return;
            }
        Debug.LogError("Dress Castle Dungeon: no CastleDungeon root. Run Build Castle Dungeon first.");
    }

    static void Dress(Transform root)
    {
        pack = new Dictionary<string, GameObject>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { Pack }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            pack[prefab.name] = prefab;
        }

        var old = root.Find("Dressing");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var d = new GameObject("Dressing").transform;
        d.SetParent(root, false);

        // Walls and floors over the greybox.
        var walls = new List<Transform>();
        var floors = new List<Transform>();
        foreach (Transform child in root)
        {
            if (child.name == "Wall") walls.Add(child);
            else if (child.name.StartsWith("Floor_")) floors.Add(child);
        }
        foreach (var w in walls) CoverWall(d, w);
        for (int i = 0; i < floors.Count; i++) CoverFloor(d, floors[i], i * 0.001f);

        // Every hall: pillars in the corners, a brazier by two of them.
        foreach (var room in new[] { Plan.Hub, Plan.Grotto, Plan.WestSpan, Plan.Court, Plan.Forge, Plan.EastSpan, Plan.Chamber, Plan.BossRoom })
        {
            float x0 = room.X0 + 0.8f, x1 = room.X1 - 0.8f, z0 = room.Z0 + 0.8f, z1 = room.Z1 - 0.8f;
            Put(d, "SM_Bld_Pillar_01", x0, z0, 0f);
            Put(d, "SM_Bld_Pillar_01", x1, z0, 0f);
            Put(d, "SM_Bld_Pillar_01", x0, z1, 0f);
            Put(d, "SM_Bld_Pillar_01", x1, z1, 0f);
            if (room.Name == Plan.Grotto.Name) continue;   // its braziers are the puzzle
            Fire(d, x0 + 1.4f, z1 - 1.4f);
            Fire(d, x1 - 1.4f, z1 - 1.4f);
        }

        // What each hall is for: name, offset east and north from its centre, facing.
        Set(d, Plan.Hub, ("SM_Prop_Gargoyle_Statue_01", -9f, -6f, 45f), ("SM_Prop_Gargoyle_Statue_01", 9f, -6f, -45f),
            ("SM_Prop_Flag_Dark_01", -6f, 8.3f, 180f), ("SM_Prop_Flag_Dark_01", 6f, 8.3f, 180f));
        Set(d, Plan.Grotto, ("SM_Prop_Bone_Pile_01", -8f, -6f, 20f), ("SM_Prop_Skull_Pile_02", 8f, -6f, 0f),
            ("SM_Prop_Rubble_Pile_Burnt_01", -8f, 2f, 0f), ("SM_Env_Basalt_02", 9f, 2f, 60f));
        Set(d, Plan.WestSpan, ("SM_Prop_Cage_Large_01", -8f, 0f, 90f), ("SM_Prop_Chain_01", -9f, 4f, 0f),
            ("SM_Prop_Body_Skeleton_01", 8f, -5f, 30f), ("SM_Prop_Skull_Pile_01", 8f, 5f, 0f));
        Set(d, Plan.Court, ("SM_Env_Basalt_01", -8f, 6f, 0f), ("SM_Env_Basalt_03", 8f, 6f, 120f),
            ("SM_Prop_Rubble_Pile_Burnt_02", -8f, -6f, 0f), ("SM_Prop_Pyre_01", 8f, -6f, 0f));
        Set(d, Plan.Forge, ("SM_Prop_Rack_Weapon_01", -9f, 3f, 90f), ("SM_Prop_Rack_Weapon_01", 9f, 3f, -90f),
            ("SM_Prop_Barrel_01", -8f, -6f, 0f), ("SM_Prop_Crate_01", -6.8f, -6.5f, 15f), ("SM_Prop_Table_01", 7f, -6f, 0f),
            ("SM_Prop_Flag_Dark_02", 0f, 8.3f, 180f));
        Set(d, Plan.EastSpan, ("SM_Env_Rock_01", -8f, 5f, 0f), ("SM_Env_Rock_02", 8f, -5f, 90f),
            ("SM_Prop_Bone_Pile_02", 8f, 5f, 0f), ("SM_Prop_Chain_02", -9f, -4f, 0f));
        Set(d, Plan.Chamber, ("SM_Prop_Candelabra_01", -8f, -6f, 0f), ("SM_Prop_Candelabra_01", 8f, -6f, 0f),
            ("SM_Prop_Statue_01", -8f, 4f, 90f), ("SM_Prop_Statue_01", 8f, 4f, -90f), ("SM_Prop_Rug_01", 0f, -2f, 0f),
            ("SM_Prop_Chest_01", 8.5f, 0f, -90f));
        // The boss room's side walls stay bare between the fire mouths, and the floor stays clear for the vents.
        Set(d, Plan.BossRoom, ("SM_Prop_Gargoyle_Statue_Alt_01", -9f, -9f, 45f), ("SM_Prop_Gargoyle_Statue_Alt_01", 9f, -9f, -45f),
            ("SM_Prop_Skull_Pile_03", -9.5f, 8.5f, 0f), ("SM_Prop_Skull_Pile_03", 9.5f, 8.5f, 0f),
            ("SM_Prop_Flag_Dark_Damaged_01", -5f, 11.3f, 180f), ("SM_Prop_Flag_Dark_Damaged_01", 5f, 11.3f, 180f),
            ("SM_Prop_Rug_02", 0f, -9f, 0f));
        // The Keep Larder, around the pantry table on the porch.
        Set(d, Plan.Porch, ("SM_Prop_Barrel_01", -3f, -1f, 0f), ("SM_Prop_Keg_01", -3f, 0.4f, 90f), ("SM_Prop_Sack_01", 3f, -1f, 0f),
            ("SM_Prop_Sack_02", 3f, 0f, 40f), ("SM_Prop_Crate_02", 2.9f, 1.3f, 10f), ("SM_Prop_Torch_01", -3.2f, 3f, 0f),
            ("SM_Prop_Torch_01", 3.2f, 3f, 0f));

        foreach (var t in d.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        Debug.Log("Castle dungeon dressed: " + d.childCount + " pieces.");
    }

    static void Set(Transform d, Plan.Rect room, params (string name, float x, float z, float yaw)[] props)
    {
        foreach (var p in props) Put(d, p.name, room.X + p.x, room.Z + p.z, p.yaw);
    }

    static void Fire(Transform d, float x, float z)
    {
        var brazier = Put(d, "SM_Prop_Brazier_01", x, z, 0f);
        if (brazier == null) return;
        var light = new GameObject("Glow").AddComponent<Light>();
        light.transform.SetParent(brazier.transform, false);
        light.transform.position = new Vector3(x, 1.8f, z);
        light.color = new Color(1f, 0.5f, 0.2f);
        light.range = 9f;
        light.intensity = 3f;
    }

    static GameObject Spawn(Transform d, string name)
    {
        GameObject prefab;
        if (!pack.TryGetValue(name, out prefab))
        {
            Debug.LogWarning("Dress Castle Dungeon: no prefab called " + name + " in " + Pack);
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, d);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }

    static Bounds Measure(GameObject go)
    {
        var all = go.GetComponentsInChildren<Renderer>();
        var b = all.Length > 0 ? all[0].bounds : new Bounds(go.transform.position, Vector3.one);
        foreach (var r in all) b.Encapsulate(r.bounds);
        return b;
    }

    // Stands a prop on the floor, centred on (x, z) whatever its pivot is.
    static GameObject Put(Transform d, string name, float x, float z, float yaw)
    {
        var go = Spawn(d, name);
        if (go == null) return null;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var b = Measure(go);
        go.transform.position += new Vector3(x - b.center.x, -b.min.y, z - b.center.z);
        return go;
    }

    // Stretches one piece so it fills the box exactly. quarterTurn lays its width along north-south.
    static bool Fill(Transform d, string name, Vector3 centre, Vector3 size, bool quarterTurn)
    {
        var go = Spawn(d, name);
        if (go == null) return false;
        var native = Measure(go).size;
        bool widthIsZ = native.z > native.x;                 // which way the model was built
        bool flat = size.y < 0.5f;
        float yaw = !flat && widthIsZ != quarterTurn ? 90f : 0f;

        float wantX = size.x, wantZ = size.z;
        if (yaw != 0f) { wantX = size.z; wantZ = size.x; }   // scale is in the piece's own axes
        var s = go.transform.localScale;
        go.transform.localScale = new Vector3(s.x * wantX / Mathf.Max(0.05f, native.x),
                                              flat ? s.y : s.y * size.y / Mathf.Max(0.05f, native.y),
                                              s.z * wantZ / Mathf.Max(0.05f, native.z));
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var b = Measure(go);
        var move = centre - b.center;
        if (flat) move.y = centre.y - b.max.y;               // floors line up by their top face
        go.transform.position += move;
        return true;
    }

    static void CoverWall(Transform d, Transform cube)
    {
        var size = cube.localScale;
        bool northSouth = size.z > size.x;
        float length = northSouth ? size.z : size.x;
        int count = Mathf.Max(1, Mathf.RoundToInt(length / 5f));
        float step = length / count;
        bool covered = true;
        for (int i = 0; i < count; i++)
        {
            float along = -length / 2f + step * (i + 0.5f);
            var centre = cube.position + (northSouth ? new Vector3(0f, 0f, along) : new Vector3(along, 0f, 0f));
            var box = northSouth ? new Vector3(1f, size.y, step) : new Vector3(step, size.y, 1f);
            covered &= Fill(d, "SM_Bld_Base_Wall_01", centre, box, northSouth);
        }
        cube.GetComponent<Renderer>().enabled = !covered;
    }

    static void CoverFloor(Transform d, Transform cube, float lift)
    {
        var size = cube.localScale;
        int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / 5f)), nz = Mathf.Max(1, Mathf.RoundToInt(size.z / 5f));
        float sx = size.x / nx, sz = size.z / nz;
        bool covered = true;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                var centre = new Vector3(cube.position.x - size.x / 2f + sx * (i + 0.5f), lift,
                                         cube.position.z - size.z / 2f + sz * (j + 0.5f));
                covered &= Fill(d, "SM_Bld_Base_Floor_01", centre, new Vector3(sx, 0.1f, sz), false);
            }
        cube.GetComponent<Renderer>().enabled = !covered;
    }
}
