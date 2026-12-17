using System.IO;
using GameUnity;
using GameUnity.Ui;
using MapsUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Tools > Journey To The End > Minimap
///   Map This Scene                 open a level, run this: top-down pictures of the level and of every MapInterior in it.
///   Add Interior Around Selection  select a building first; adds the box that makes the map switch to its inside.
/// Safe to run again: it reuses what is already there and retakes the pictures.
/// </summary>
public static class MinimapSetup
{
    const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    const string ArtFolder = "Assets/JadedBelles/Maps/Art/";
    const int PictureSize = 1024;
    const string Menu = "Tools/Journey To The End/Minimap/";

    [MenuItem(Menu + "Map This Scene")]
    public static void MapThisScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Minimap] Stop Play mode first."); return; }
        string path = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(path) || path == BootstrapPath) { Debug.LogError("[Minimap] Open a level scene (not Bootstrap) and run this again."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        SceneId id;
        bool ready = SetUpBootstrap(Path.GetFileNameWithoutExtension(path), out id);
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);   // back on your level, with nothing from Bootstrap in the pictures
        if (ready && SetUpZone(SceneManager.GetActiveScene(), id))
            Debug.Log("[Minimap] Mapped " + path + ". Press Play from Bootstrap; the minimap appears once you have the map item.");
    }

    [MenuItem(Menu + "Add Interior Around Selection")]
    public static void AddInterior()
    {
        var building = Selection.activeGameObject;
        var renderers = building != null ? building.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (renderers.Length == 0 || !building.scene.IsValid()) { Debug.LogError("[Minimap] Select a building in the Hierarchy first."); return; }

        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);

        float floor = b.min.y - 0.25f;
        float cut = Mathf.Min(b.max.y, b.min.y + 2.4f);   // below most ceilings

        var go = new GameObject("MapInterior - " + building.name);
        SceneManager.MoveGameObjectToScene(go, building.scene);
        go.transform.position = new Vector3(b.center.x, (floor + cut) * 0.5f, b.center.z);
        var so = new SerializedObject(go.AddComponent<MapInterior>());
        so.FindProperty("title").stringValue = building.name;
        so.FindProperty("size").vector3Value = new Vector3(b.size.x, cut - floor, b.size.z);
        so.ApplyModifiedProperties();

        Undo.RegisterCreatedObjectUndo(go, "Add map interior");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(building.scene);
        Debug.Log("[Minimap] Added. Check the orange box, then run Map This Scene to take its picture.");
    }

    static bool SetUpZone(Scene scene, SceneId zone)
    {
        var area = Find<MapAreaAuthoring>(scene);
        if (area == null)
        {
            Bounds b;
            if (!LevelBounds(scene, out b)) { Debug.LogError("[Minimap] Nothing to map in " + scene.name + "."); return false; }
            var go = new GameObject("MapArea");
            go.transform.position = new Vector3(b.center.x, 0f, b.center.z);
            area = go.AddComponent<MapAreaAuthoring>();
            var so = new SerializedObject(area);
            SetEnum(so, "scene", zone);
            so.FindProperty("size").vector2Value = new Vector2(b.size.x, b.size.z);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Minimap] MapArea is " + b.size.x + " x " + b.size.z + " m. If that is wrong, change its Size and run this again.");
        }

        Bounds everything;
        float top = LevelBounds(scene, out everything) ? everything.max.y : 100f;

        var serialized = new SerializedObject(area);
        Vector2 size = serialized.FindProperty("size").vector2Value;
        Vector2 offset = serialized.FindProperty("centreOffset").vector2Value;
        Vector3 centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);
        var from = new Vector3(centre.x, top + 50f, centre.z);
        serialized.FindProperty("art").objectReferenceValue = TakePicture(scene, from, size, top + 1000f, false, scene.name + "_map");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        var used = new System.Collections.Generic.HashSet<int>();
        foreach (var room in FindAll<MapInterior>(scene))
        {
            var so = new SerializedObject(room);
            var idProperty = so.FindProperty("areaId");
            while (idProperty.intValue == 0 || !used.Add(idProperty.intValue))   // a duplicated box copies the id
                idProperty.intValue = Random.Range(1000, int.MaxValue);

            Bounds box = room.Box;
            var eye = new Vector3(box.center.x, box.max.y, box.center.z);   // everything above the box (roof, upper floors) is cut off
            so.FindProperty("art").objectReferenceValue = TakePicture(scene, eye, new Vector2(box.size.x, box.size.z),
                box.size.y + 0.5f, true, scene.name + "_interior_" + idProperty.intValue);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        foreach (var npc in FindAll<TalkAuthoring>(scene)) Track(npc.gameObject, BuiltInMarker.Npc);
        foreach (var gate in FindAll<SceneTransitionTrigger>(scene)) Track(gate.gameObject, BuiltInMarker.Gate);
        foreach (var gate in FindAll<OpeningSceneTransition>(scene)) Track(gate.gameObject, BuiltInMarker.Gate);

        EditorSceneManager.MarkSceneDirty(scene);
        return EditorSceneManager.SaveScene(scene);
    }

    static bool LevelBounds(Scene scene, out Bounds bounds)
    {
        bool any = false;
        var total = new Bounds();
        System.Action<Bounds> add = b => { if (any) total.Encapsulate(b); else { total = b; any = true; } };

        foreach (var terrain in FindAll<Terrain>(scene))
            if (terrain.terrainData != null) add(new Bounds(terrain.transform.position + terrain.terrainData.size * 0.5f, terrain.terrainData.size));
        foreach (var r in FindAll<Renderer>(scene))
        {
            if (r is ParticleSystemRenderer || r.name.ToLowerInvariant().Contains("sky")) continue;
            add(r.bounds);
        }
        bounds = total;
        return any;
    }

    // Adds what the minimap needs to Bootstrap, and looks up which SceneId the level has in UnitySceneLoader.
    static bool SetUpBootstrap(string sceneName, out SceneId id)
    {
        id = SceneId.None;
        var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);

        var loader = Find<UnitySceneLoader>(scene);
        if (loader != null)
        {
            var entries = new SerializedObject(loader).FindProperty("scenes");
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("sceneName").stringValue == sceneName) id = (SceneId)entry.FindPropertyRelative("id").intValue;
            }
        }
        if (id == SceneId.None) { Debug.LogError("[Minimap] Add " + sceneName + " to UnitySceneLoader's Scenes list in Bootstrap first."); return false; }

        var player = Find<PlayerController3D>(scene);
        var ui = Find<UiBootstrap>(scene);
        var camera = Find<ThirdPersonCamera>(scene);
        if (player == null || ui == null || ui.GetComponent<UIDocument>() == null)
        {
            Debug.LogError("[Minimap] Bootstrap needs a PlayerController3D, and a UiBootstrap on an object with a UIDocument.");
            return false;
        }

        if (Find<MapHost>(scene) == null)
        {
            var host = new GameObject("MapSystem").AddComponent<MapHost>();
            var so = new SerializedObject(host);
            SetEnum(so, "startArea", id);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var viewer = player.GetComponent<MapViewerTarget>();
        if (viewer == null) viewer = player.gameObject.AddComponent<MapViewerTarget>();
        if (camera != null)
        {
            var so = new SerializedObject(viewer);
            so.FindProperty("headingSource").objectReferenceValue = camera.transform;   // the map turns with the camera
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (ui.GetComponent<MinimapHud>() == null) ui.gameObject.AddComponent<MinimapHud>();
        if (ui.GetComponent<MinimapUnlock>() == null) ui.gameObject.AddComponent<MinimapUnlock>();

        EditorSceneManager.MarkSceneDirty(scene);
        return EditorSceneManager.SaveScene(scene);
    }

    // A straight-down orthographic render. Up in the picture is +Z (north), right is +X (east).
    static Texture2D TakePicture(Scene scene, Vector3 from, Vector2 size, float depth, bool indoors, string fileName)
    {
        string artPath = ArtFolder + fileName + ".png";

        // Pickups and characters move or disappear, so they must not be baked into the picture.
        var hidden = new System.Collections.Generic.List<Renderer>();
        foreach (var p in FindAll<PickAuthoring>(scene)) Hide(p.gameObject, hidden);
        foreach (var t in FindAll<TalkAuthoring>(scene)) Hide(t.gameObject, hidden);

        // Indoors the roof we cut away would still cast a shadow over the room.
        var shadows = new System.Collections.Generic.Dictionary<Light, LightShadows>();
        bool hasSun = false;
        foreach (var light in FindAll<Light>(scene))
        {
            if (light.isActiveAndEnabled && light.type == LightType.Directional) hasSun = true;
            if (indoors) { shadows[light] = light.shadows; light.shadows = LightShadows.None; }
        }
        Light sun = null;
        if (!hasSun)
        {
            sun = new GameObject("MapLight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(60f, -30f, 0f);
        }

        float longest = Mathf.Max(size.x, size.y);
        int w = Mathf.Max(64, Mathf.RoundToInt(PictureSize * size.x / longest));
        int h = Mathf.Max(64, Mathf.RoundToInt(PictureSize * size.y / longest));

        var cam = new GameObject("MapCamera").AddComponent<Camera>();
        var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        bool fog = RenderSettings.fog;
        var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            RenderSettings.fog = false;
            cam.transform.position = from;
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.orthographic = true;
            cam.orthographicSize = size.y * 0.5f;
            cam.aspect = size.x / size.y;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = depth;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.12f, 0.15f);

            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else { cam.targetTexture = target; cam.Render(); cam.targetTexture = null; }

            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            picture.Apply();

            Directory.CreateDirectory(ArtFolder);
            File.WriteAllBytes(artPath, picture.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            RenderSettings.fog = fog;
            foreach (var r in hidden) r.enabled = true;
            foreach (var pair in shadows) pair.Key.shadows = pair.Value;
            if (sun != null) Object.DestroyImmediate(sun.gameObject);
            Object.DestroyImmediate(cam.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
        }

        AssetDatabase.ImportAsset(artPath);
        var importer = (TextureImporter)AssetImporter.GetAtPath(artPath);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(artPath);
    }

    static void Hide(GameObject go, System.Collections.Generic.List<Renderer> hidden)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }

    static void Track(GameObject go, BuiltInMarker kind)
    {
        if (go.GetComponent<MapTracker>() != null) return;
        var so = new SerializedObject(go.AddComponent<MapTracker>());
        SetEnum(so, "kind", kind);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetEnum(SerializedObject so, string field, System.Enum value)
    {
        so.FindProperty(field).enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(value.GetType()), value);
    }

    static T Find<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    static System.Collections.Generic.List<T> FindAll<T>(Scene scene) where T : Component
    {
        var all = new System.Collections.Generic.List<T>();
        foreach (var root in scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<T>(true));
        return all;
    }
}
