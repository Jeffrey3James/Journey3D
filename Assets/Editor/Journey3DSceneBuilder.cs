using System.IO;
using Characters;
using GameUnity;
using JadedBelles.AI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Journey To The End > Build 3D Scene
/// Builds a playable greybox of the opening of "Journey to the End" with the 3D controller:
/// engine, HUD, third-person player and camera, Dad, the four quest pickups and six rabbits, and the minimap (M opens the full map).
/// It saves Assets/Scenes/Journey3D.unity and adds it to the Build Settings. Swap the primitives for your art afterwards;
/// the components and ids are what matter.
/// </summary>
public static class Journey3DSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Journey3D.unity";
    const string MatDir = "Assets/Journey3D/Materials";

    // [MenuItem("Tools/Journey To The End/Build 3D Scene")]
    public static void Build()
    {
#if !ENABLE_LEGACY_INPUT_MANAGER
        if (!EditorUtility.DisplayDialog("Input setting",
            "Project Settings > Player > Other Settings > Active Input Handling is set to 'Input System Package (New)' only.\n\n" +
            "PlayerInputSource3D reads the old Input Manager, so with this setting the keyboard and mouse do nothing. " +
            "Set it to 'Both' (Unity restarts), or feed PlayerInputSource3D from your own Input System actions.",
            "Build anyway", "Cancel")) return;
#endif
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Replace scene?",
            ScenePath + " already exists. Rebuild it from scratch? Edits you made in it are lost.", "Rebuild", "Cancel")) return;

        Directory.CreateDirectory(MatDir);
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var grass = Mat("Grass", new Color(0.36f, 0.58f, 0.30f));
        var wood = Mat("Wood", new Color(0.55f, 0.38f, 0.22f));
        var dadMat = Mat("Dad", new Color(0.30f, 0.40f, 0.70f));
        var heroMat = Mat("Hero", new Color(0.85f, 0.65f, 0.25f));
        var paper = Mat("Paper", new Color(0.93f, 0.88f, 0.70f));
        var steel = Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
        var rabbitMat = Mat("Rabbit", new Color(0.78f, 0.74f, 0.70f));

        // ---------------------------------------------------------------- world
        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(8f, 1f, 8f);   // 80 x 80 m
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        // ---------------------------------------------------------------- player
        var player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.05f, 0f);

        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
        cc.skinWidth = 0.035f;   // ~10% of the radius (Unity's advice). The default 0.08 holds the capsule, and the feet with it, ~8 cm off the floor.

        var model = new GameObject("Model").transform;
        model.SetParent(player.transform, false);
        Prim(PrimitiveType.Capsule, "Body", model, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), heroMat, false);
        Prim(PrimitiveType.Cube, "FrontMarker", model, new Vector3(0f, 1.45f, 0.35f), new Vector3(0.25f, 0.2f, 0.3f), wood, false); // shows which way you face

        var attackOrigin = new GameObject("AttackOrigin").transform;
        attackOrigin.SetParent(player.transform, false);
        attackOrigin.localPosition = new Vector3(0f, 0.9f, 0f);

        var inputSrc = player.AddComponent<PlayerInputSource3D>();
        var pc = player.AddComponent<PlayerController3D>();
        pc.input = inputSrc;
        pc.modelRoot = model;
        pc.attackOrigin = attackOrigin;

        // ---------------------------------------------------------------- camera
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        camGo.AddComponent<AudioListener>();
        var rig = camGo.AddComponent<ThirdPersonCamera>();
        rig.target = player.transform;
        rig.input = inputSrc;
        pc.cameraRig = rig;

        // ---------------------------------------------------------------- prompt UI
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var promptGo = new GameObject("Prompt", typeof(RectTransform));
        promptGo.transform.SetParent(canvasGo.transform, false);
        var label = promptGo.AddComponent<TextMeshProUGUI>();
        label.text = "Interact";
        label.fontSize = 40f;
        label.alignment = TextAlignmentOptions.Center;
        var rt = promptGo.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 160f);
        rt.sizeDelta = new Vector2(800f, 70f);

        var promptView = canvasGo.AddComponent<InteractionPromptView>();
        SetRef(promptView, "label", label);

        // ---------------------------------------------------------------- engine
        var engineGo = new GameObject("Engine");
        var boot = engineGo.AddComponent<EngineBootstrap>();
        boot.useSaturdayTutorial = false;                      // Journey to the End
        boot.controllerMode = ControllerMode.ThirdPerson3D;
        boot.player = player.transform;
        SetRef(boot, "promptView", promptView);
        var hud = engineGo.AddComponent<EngineHud>();
        hud.cam = cam;
        engineGo.AddComponent<CombatWorld>();   // the weapon system's target query and projectiles (3D-aware)
        engineGo.AddComponent<CombatHud>();     // health bar (shown once the story reveals it), level and weapon

        // ---------------------------------------------------------------- map: minimap in the corner, M opens the full map
        BuildMap(player, camGo.transform, new Vector2(80f, 80f));   // the ground is 80 x 80 m, centred on the origin

        // ---------------------------------------------------------------- Dad
        var dad = Prim(PrimitiveType.Capsule, "Abraham", null, new Vector3(3f, 1f, 6f), new Vector3(0.8f, 1f, 0.8f), dadMat, true);
        var talk = dad.AddComponent<TalkAuthoring>();
        talk.id = "abraham";
        talk.displayName = "Dad";
        talk.kind = InteractableKind.Npc;
        talk.prompt = "Talk";
        talk.range = 2.5f;
        talk.conversation = "abraham_1";

        // ---------------------------------------------------------------- the four things Dad asks for
        var table = Prim(PrimitiveType.Cube, "Table", null, new Vector3(-3f, 0.5f, 6f), new Vector3(2f, 1f, 1f), wood, true);
        Pickup("Map", "pickup_map", "world_map", "get_map", new Vector3(-3.5f, 1.04f, 6f), new Vector3(0.6f, 0.04f, 0.45f), paper);
        Pickup("DadsList", "pickup_list", "dads_list", "get_list", new Vector3(-2.5f, 1.04f, 6f), new Vector3(0.35f, 0.04f, 0.5f), Mat("List", Color.white));
        Pickup("DadsAxe", "pickup_sword", "starter_sword", "get_starter_sword", new Vector3(0f, 0.12f, 8.5f), new Vector3(0.12f, 0.06f, 1.1f), steel);
        Pickup("Wagon", "pickup_wagon", "wagon", "get_wagon", new Vector3(8f, 0.6f, 1f), new Vector3(1.6f, 1.2f, 2.8f), wood);

        // ---------------------------------------------------------------- six rabbits in the field to the south
        var field = new GameObject("RabbitField").transform;
        field.position = new Vector3(0f, 0f, -12f);
        var spots = new[]
        {
            new Vector3(-6f, 0f, -9f), new Vector3(0f, 0f, -8f), new Vector3(6f, 0f, -10f),
            new Vector3(-5f, 0f, -15f), new Vector3(1f, 0f, -16f), new Vector3(7f, 0f, -14f)
        };
        for (int i = 0; i < spots.Length; i++) Rabbit("Rabbit_" + (i + 1), spots[i], field, rabbitMat);

        // markers on the map: Dad is an NPC (the default kind), the rabbits are enemies (shown once that spot is explored)
        dad.AddComponent<MapsUnity.MapTracker>();
        foreach (Transform rabbit in field) SetEnum(rabbit.gameObject.AddComponent<MapsUnity.MapTracker>(), "kind", MapsUnity.BuiltInMarker.Enemy);

        // ---------------------------------------------------------------- save
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings(ScenePath);
        Selection.activeGameObject = player;
        Debug.Log("Journey3D scene built: " + ScenePath + ". Press Play. WASD move, mouse look, LMB attack, Space jump, Shift sprint, Ctrl/E roll, F interact, Esc frees the cursor.");
    }

    // ------------------------------------------------------------------ builders

    static void Pickup(string name, string id, string itemId, string questNode, Vector3 pos, Vector3 scale, Material m)
    {
        var go = Prim(PrimitiveType.Cube, name, null, pos, scale, m, false);
        var p = go.AddComponent<PickAuthoring>();
        p.id = id;
        p.itemId = itemId;
        p.kind = InteractableKind.ItemInteractable;
        p.prompt = "Pick up";
        p.range = 2f;
        p.once = true;
        p.requiresActive = questNode;      // does nothing until the quest step is open (talk to Dad first). Clear it to test freely.
        go.AddComponent<HideWhenUsed>();
    }

    static void Rabbit(string name, Vector3 pos, Transform parent, Material m)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = pos + new Vector3(0f, 0.05f, 0f);

        var cc = go.AddComponent<CharacterController>();
        cc.height = 0.5f; cc.radius = 0.25f; cc.center = new Vector3(0f, 0.25f, 0f);

        var body = Prim(PrimitiveType.Sphere, "Body", go.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.4f, 0.65f), m, false);
        Prim(PrimitiveType.Cube, "Ears", body.transform, new Vector3(0f, 0.6f, 0.35f), new Vector3(0.35f, 0.7f, 0.15f), m, false);

        var brain = go.AddComponent<BrainHost>();
        brain.type = BrainType.Wander;
        brain.walkSpeed = 1.2f;
        brain.wanderRadius = 4f;

        var enemy = go.AddComponent<EnemyController3D>();
        enemy.key = "rabbit";
        enemy.maxHealth = 12f;
        enemy.lootItemId = "rabbit_meat";
        enemy.brain = brain;
    }

    internal static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return go;
    }

    internal static Material Mat(string name, Color c)
    {
        string path = MatDir + "/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var m = new Material(shader) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // The map. There is no Bootstrap scene here, so MapHost is told which area this scene is (Start Area).
    static void BuildMap(GameObject player, Transform camera, Vector2 worldSize)
    {
        var host = new GameObject("Map").AddComponent<MapsUnity.MapHost>();
        SetEnum(host, "startArea", SceneSystem.SceneId.OpenWorld);

        var area = new GameObject("MapArea").AddComponent<MapsUnity.MapAreaAuthoring>();
        SetEnum(area, "scene", SceneSystem.SceneId.OpenWorld);
        SetVector2(area, "size", worldSize);
        SetFloat(area, "fogCellSize", 4f);

        var viewer = player.AddComponent<MapsUnity.MapViewerTarget>();
        SetRef(viewer, "headingSource", camera);   // the map turns with the camera

        // The map is drawn with UI Toolkit, which needs a UIDocument with panel settings. Use the project's own if there is one.
        UnityEngine.UIElements.PanelSettings panel = null;
        foreach (var guid in AssetDatabase.FindAssets("t:PanelSettings"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var candidate = AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>(path);
            if (candidate != null && (panel == null || path.Contains("Journey3D"))) panel = candidate;
        }
        var hudGo = new GameObject("MapHud");
        var doc = hudGo.AddComponent<UnityEngine.UIElements.UIDocument>();
        if (panel != null) doc.panelSettings = panel;
        else Debug.LogWarning("Journey3D builder: no Panel Settings asset found. Assign one to the UIDocument on 'MapHud' to see the map.");
        hudGo.AddComponent<MapsUnity.MinimapHud>();
    }

    // Enum, Vector2 and float fields that are private SerializeFields.
    internal static void SetEnum(Object target, string field, System.Enum value)
    {
        var prop = new SerializedObject(target).FindProperty(field);
        if (prop == null) { Debug.LogError("Journey3D builder: " + target.GetType().Name + " has no serialized field '" + field + "'. Set it by hand."); return; }
        var so = prop.serializedObject;
        prop.enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(value.GetType()), value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void SetVector2(Object target, string field, Vector2 value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError("Journey3D builder: " + target.GetType().Name + " has no serialized field '" + field + "'. Set it by hand."); return; }
        prop.vector2Value = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetFloat(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError("Journey3D builder: " + target.GetType().Name + " has no serialized field '" + field + "'. Set it by hand."); return; }
        prop.floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // SerializeField private fields (EngineBootstrap.promptView, InteractionPromptView.label) are set through SerializedObject.
    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError("Journey3D builder: " + target.GetType().Name + " has no serialized field '" + field + "'. Assign it by hand."); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void AddToBuildSettings(string path)
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list) if (s.path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
