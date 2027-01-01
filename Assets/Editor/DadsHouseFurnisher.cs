using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey To The End > Furnish Dad's House
///   1. Furnishes the three floors of DadsHouse with props from PolygonDarkFantasy / PolygonGeneric.
///   2. Replaces the visible primitives in Journey3D (stove, list, map, potatoes, boundary walls, exits) with real models.
/// Gameplay objects keep their names, ids, components and colliders; only what you see changes.
/// Safe to run again: it removes what it made last time first. Nothing is saved until you press Ctrl+S.
/// </summary>
public static class DadsHouseFurnisher
{
    const string ScenePath = "Assets/Scenes/Journey3D.unity";
    const string HouseName = "DadsHouse";
    const string FurnitureName = "Furniture";
    const string VisualName = "Visual";

    const string Dark = "Assets/PolygonDarkFantasy/Prefabs/Props/SM_Prop_";
    const string Gen = "Assets/Synty/PolygonGeneric/Prefabs/";

    // floor heights (world y)
    const float Ground = 0f, First = 3.36f, Top = 7.47f;

    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    static readonly List<string> missing = new List<string>();

    // [MenuItem("Tools/Journey To The End/Furnish Dad's House")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Furnish Dad's House", "Leave Play mode first.", "OK");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
        var house = all.FirstOrDefault(t => t.name == HouseName);
        if (house == null)
        {
            EditorUtility.DisplayDialog("Furnish Dad's House", "No '" + HouseName + "' in " + ScenePath + ".", "OK");
            return;
        }

        cache.Clear();
        missing.Clear();
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Furnish Dad's House");

        var old = house.Find(FurnitureName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var root = NewChild(FurnitureName, house);

        GroundFloor(NewChild("GroundFloor", root));
        FirstFloor(NewChild("FirstFloor", root));
        TopFloor(NewChild("Bedrooms", root));
        int swapped = SwapPrimitives(all.Where(t => t != null).ToList());

        EditorSceneManager.MarkSceneDirty(scene);

        string report = "Furnished DadsHouse and replaced " + swapped + " primitives.\nCheck it, then save the scene (Ctrl+S).";
        if (missing.Count > 0) report += "\n\nPrefabs not found (skipped):\n" + string.Join("\n", missing.Distinct());
        Debug.Log(report);
        EditorUtility.DisplayDialog("Furnish Dad's House", report, "OK");
    }

    // ------------------------------------------------------------------ rooms
    // Place(parent, prefab, x, floorY, z, yaw, width)
    //   x/z   = centre of the object, floorY = what it stands on
    //   yaw   = which way its front faces: 0 = +Z, 90 = +X, 180 = -Z, 270 = -X
    //   width = optional: scale uniformly so its longest horizontal side is this many metres

    static void GroundFloor(Transform p)
    {
        // dining, around the table that is already there
        Place(p, Dark + "Chair_01", 0.7f, Ground, 54.3f, 0);
        Place(p, Dark + "Chair_01", 2.8f, Ground, 54.3f, 0);
        Place(p, Dark + "Chair_01", -0.45f, Ground, 55.6f, 90);
        Place(p, Dark + "Chair_01", 3.95f, Ground, 55.6f, 270);
        const float table = 0.74f;
        Place(p, Gen + "Props/SM_Gen_Prop_Food_Bread_01", 1.45f, table, 55.95f, 70);
        Place(p, Dark + "Plate_01", 0.55f, table, 55.85f, 0);
        Place(p, Dark + "Plate_01", 2.75f, table, 55.85f, 0);
        Place(p, Dark + "Mug_Beer_01", 0.2f, table, 56.15f, 40);
        Place(p, Dark + "Mug_Beer_01", 3.1f, table, 55.3f, 300);
        Place(p, Dark + "Bottle_01", 2.25f, table, 56.2f, 0);
        Place(p, Dark + "Candle_01", 1.85f, table, 56.15f, 0);
        Hang(p, Dark + "Lamp_Hanging_01", 1.7f, 3.0f, 55.4f);

        // kitchen stores, north-east corner
        Place(p, Dark + "Shelf_01", 8.7f, Ground, 55.4f, 270);
        Place(p, Dark + "Shelf_01_Insert_01", 8.7f, Ground, 55.4f, 270, pivotOfPrevious: true);
        Place(p, Dark + "Barrel_01", 8.75f, Ground, 53.6f, 0);
        Place(p, Dark + "Barrel_01", 8.75f, Ground, 52.8f, 40);
        Place(p, Dark + "Sack_01", 7.45f, Ground, 56.35f, 20);
        Place(p, Dark + "Sack_04", 6.7f, Ground, 56.4f, 250);
        Place(p, Dark + "Crate_02", 8.6f, Ground, 51.55f, 10);

        // hearth and seats, west side
        Place(p, Dark + "Rug_01", -3.5f, Ground + 0.005f, 51.6f, 90, 3.6f);
        Place(p, Dark + "Fire_Pit_01", -4.75f, Ground, 51.6f, 90, 1.8f);
        Place(p, Gen + "Props/SM_Gen_Prop_Pot_03", -4.75f, Ground + 0.2f, 51.6f, 0, 0.5f);
        Place(p, Dark + "Chair_02", -2.55f, Ground, 51.6f, 270);
        Place(p, Dark + "Chair_02", -4.2f, Ground, 53.45f, 180);
        Place(p, Dark + "Bookshelf_01", -5.05f, Ground, 55.5f, 90);
        Place(p, Dark + "Bookshelf_01_Insert_01", -5.05f, Ground, 55.5f, 90, pivotOfPrevious: true);

        // by the south wall
        Place(p, Dark + "Chest_01", -4.9f, Ground, 47.65f, 0);
        Place(p, Dark + "Barrel_01", -3.6f, Ground, 47.55f, 0);
        Place(p, Dark + "Table_Small_01", -0.3f, Ground, 47.65f, 0);
        Place(p, Dark + "Candle_02", -0.3f, Ground + 0.86f, 47.65f, 0);
    }

    static void FirstFloor(Transform p)
    {
        // reading table in the middle
        Place(p, Dark + "Rug_01", 1.5f, First + 0.005f, 52f, 90, 4.6f);
        Place(p, Dark + "Table_01", 1.5f, First, 52f, 0);
        Place(p, Dark + "Chair_01", 1f, First, 50.9f, 0);
        Place(p, Dark + "Chair_01", 2f, First, 53.1f, 180);
        Place(p, Dark + "Book_01_Open_01", 1.1f, First + 0.79f, 51.8f, 0);
        Place(p, Dark + "Papers_01", 2.1f, First + 0.79f, 52.1f, 20, 0.6f);
        Place(p, Dark + "Candle_01", 0.45f, First + 0.79f, 52.25f, 0);
        Place(p, Dark + "Book_02", 2.55f, First + 0.79f, 51.75f, 35);

        // books along the north wall
        foreach (float x in new[] { 0.4f, 1.75f, 3.1f })
        {
            Place(p, Dark + "Bookshelf_01", x, First, 56.3f, 180);
            Place(p, Dark + "Bookshelf_01_Insert_01", x, First, 56.3f, 180, pivotOfPrevious: true);
        }

        // east wall
        Place(p, Dark + "Shelf_01", 8.7f, First, 55.2f, 270);
        Place(p, Dark + "Shelf_01_Insert_01", 8.7f, First, 55.2f, 270, pivotOfPrevious: true);
        Place(p, Dark + "Chest_01", 8.65f, First, 52.9f, 270);
        Place(p, Dark + "Chair_02", 6.7f, First, 54.2f, 230);

        // storage, south-west
        Place(p, Dark + "Crate_02", -4.75f, First, 47.8f, 5);
        Place(p, Dark + "Crate_01", -4.75f, First + 0.5f, 47.8f, 25);
        Place(p, Dark + "Barrel_01", -3.7f, First, 47.6f, 0);
        Place(p, Dark + "Sack_02", -4.9f, First, 49f, 100);
    }

    static void TopFloor(Transform p)
    {
        // west bedroom (Dad's)
        Place(p, Dark + "Bed_01", -4.2f, Top, 50f, 90);
        Place(p, Dark + "Table_Small_01", -5f, Top, 48.45f, 90);
        Place(p, Dark + "Candle_01", -5f, Top + 0.87f, 48.45f, 0);
        Place(p, Dark + "Chest_01", -2.5f, Top, 50f, 90);
        Place(p, Dark + "Rug_01", -2.7f, Top + 0.005f, 51.8f, 0, 2f);
        Place(p, Dark + "Bookshelf_01", 1.45f, Top, 50.6f, 270);
        Place(p, Dark + "Bookshelf_01_Insert_01", 1.45f, Top, 50.6f, 270, pivotOfPrevious: true);
        Place(p, Dark + "Table_Small_01", -0.7f, Top, 47.65f, 0);
        Place(p, Dark + "Scroll_01", -0.7f, Top + 0.87f, 47.65f, 60);
        Place(p, Dark + "Chair_01", -0.7f, Top, 48.6f, 180);

        // east bedroom
        Place(p, Dark + "Bed_01", 6.3f, Top, 55.5f, 180);
        Place(p, Dark + "Table_Small_01", 4.85f, Top, 56.3f, 180);
        Place(p, Dark + "Candle_02", 4.85f, Top + 0.87f, 56.3f, 0);
        Place(p, Dark + "Chest_01", 6.3f, Top, 53.75f, 180);
        Place(p, Dark + "Rug_01", 4.6f, Top + 0.005f, 54.1f, 0, 1.8f);
        Place(p, Dark + "Sack_02", 3.05f, Top, 56.35f, 0);
    }

    // ------------------------------------------------------------------ primitive swaps

    static int SwapPrimitives(List<Transform> all)
    {
        int count = 0;
        foreach (var t in all)
        {
            if (t == null || t.name == VisualName) continue;
            var parent = t.parent != null ? t.parent.name : "";

            bool potato = t.name == "Capsule" && parent.StartsWith("Potato_");
            bool wall = t.name.StartsWith("Cube") && parent == "PropertyGate";
            bool exit = t.name == "Sphere" && parent == "ToOpenWorld";
            bool named = t.name == "Stove" || t.name == "Map" || t.name == "DadsList" || t.name == "ToDireWolf";
            if (!(potato || wall || exit || named)) continue;

            // already swapped on an earlier run: the mesh is gone but the Visual child is there
            var previous = t.Find(VisualName);
            var mesh = t.GetComponent<MeshFilter>();
            if (mesh == null && previous == null) continue;

            // measure before removing anything
            float length = Mathf.Abs(t.lossyScale.z);
            Vector3 centre = t.position;
            float yaw = t.eulerAngles.y;

            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
            var visual = NewChild(VisualName, t);
            var s = t.lossyScale;
            visual.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);   // so the models are not stretched

            if (potato)
                Place(visual, Gen + "Environment/SM_Gen_Env_Fern_03", centre.x, 0f, centre.z, (count * 67) % 360, 0.65f);
            else if (wall)
                Fence(visual, centre, yaw, length);
            else if (exit)
                Gateway(visual, centre.x, centre.z, 90f, 3.2f);
            else if (t.name == "Stove")
            {
                Place(visual, Dark + "Fire_Pit_01", centre.x, 0f, centre.z, 0, 2f);
                Place(visual, Gen + "Props/SM_Gen_Prop_Pot_03", centre.x, 0.25f, centre.z, 0, 0.6f);
            }
            else if (t.name == "Map")
                Place(visual, Dark + "Scroll_01", centre.x, 0.745f, centre.z, 75, 0.6f);
            else if (t.name == "DadsList")
                Place(visual, Dark + "Papers_01", centre.x, 0.745f, centre.z, 8, 0.45f);
            else
                Place(visual, Gen + "Environment/SM_Gen_Env_Cliff_Arch_01", centre.x, -0.6f, centre.z, yaw, 10f);

            // the original collider (if any) keeps doing the gameplay; the art must not add to it
            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) c.enabled = false;

            var renderer = t.GetComponent<MeshRenderer>();
            if (renderer != null) Undo.DestroyObjectImmediate(renderer);
            if (mesh != null) Undo.DestroyObjectImmediate(mesh);
            count++;
        }
        return count;
    }

    // a wooden post-and-rail fence along a boundary wall (the wall's box collider still blocks the player)
    static void Fence(Transform parent, Vector3 centre, float yaw, float length)
    {
        var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        int bays = Mathf.Max(1, Mathf.RoundToInt(length / 2.5f));
        float bay = length / bays;
        var start = new Vector3(centre.x, 0f, centre.z) - dir * (length * 0.5f);

        for (int i = 0; i <= bays; i++)
            Plank(parent, start + dir * (bay * i) + Vector3.up * 0.65f, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, 90f), Vector3.up, 1.3f);

        for (int i = 0; i < bays; i++)
        {
            var mid = start + dir * (bay * (i + 0.5f));
            Plank(parent, mid + Vector3.up * 0.55f, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)), dir, bay);
            Plank(parent, mid + Vector3.up * 1.05f, Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up)), dir, bay);
        }
    }

    // two posts and a beam: marks the way out
    static void Gateway(Transform parent, float x, float z, float yaw, float width)
    {
        var side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        var centre = new Vector3(x, 0f, z);
        var upright = Quaternion.LookRotation(Vector3.Cross(side, Vector3.up)) * Quaternion.Euler(0f, 0f, 90f);
        Plank(parent, centre - side * (width * 0.5f) + Vector3.up * 1.5f, upright, Vector3.up, 3f);
        Plank(parent, centre + side * (width * 0.5f) + Vector3.up * 1.5f, upright, Vector3.up, 3f);
        Plank(parent, centre + Vector3.up * 3f, Quaternion.LookRotation(Vector3.Cross(side, Vector3.up)), side, width + 0.5f);
    }

    // SM_Gen_Prop_Plank_01 is long on its local X; stretch X to the wanted length and centre it on 'centre'
    static void Plank(Transform parent, Vector3 centre, Quaternion rotation, Vector3 along, float length)
    {
        var go = Spawn(Gen + "Props/SM_Gen_Prop_Plank_01", parent);
        if (go == null) return;
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var size = BoundsOf(go).size;
        var scale = go.transform.localScale;
        scale.x *= length / Mathf.Max(0.01f, size.x);
        go.transform.localScale = scale;
        go.transform.rotation = rotation;
        go.transform.position += centre - BoundsOf(go).center;
    }

    // ------------------------------------------------------------------ placing

    static Transform lastPlaced;

    static void Place(Transform parent, string prefab, float x, float floorY, float z, float yaw, float width = 0f, bool pivotOfPrevious = false)
    {
        var go = Spawn(prefab, parent);
        if (go == null) return;
        var t = go.transform;

        if (pivotOfPrevious && lastPlaced != null)   // shelf contents share their shelf's pivot
        {
            t.SetPositionAndRotation(lastPlaced.position, lastPlaced.rotation);
            return;
        }

        var baseRotation = t.rotation;
        t.SetPositionAndRotation(Vector3.zero, baseRotation);
        if (width > 0f)
        {
            var size = BoundsOf(go).size;
            t.localScale *= width / Mathf.Max(0.01f, Mathf.Max(size.x, size.z));
        }
        t.rotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
        var b = BoundsOf(go);
        t.position += new Vector3(x - b.center.x, floorY - b.min.y, z - b.center.z);
        lastPlaced = t;
    }

    static void Hang(Transform parent, string prefab, float x, float ceilingY, float z)
    {
        var go = Spawn(prefab, parent);
        if (go == null) return;
        var b = BoundsOf(go);
        go.transform.position += new Vector3(x - b.center.x, ceilingY - b.max.y, z - b.center.z);
    }

    static GameObject Spawn(string path, Transform parent)
    {
        if (!path.EndsWith(".prefab")) path += ".prefab";
        if (!cache.TryGetValue(path, out var asset))
            cache[path] = asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { missing.Add(path); return null; }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        Undo.RegisterCreatedObjectUndo(go, "Furnish Dad's House");
        return go;
    }

    static Transform NewChild(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Furnish Dad's House");
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }
}
