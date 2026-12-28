using System.Linq;
using GameUnity;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using GW = global::Game.Weapons;

/// <summary>Tools > Journey3D > Build Controller Test Scene.</summary>
public static class ControllerTestSceneBuilder
{
    const string ScenePath = "Assets/Scenes/ControllerTest.unity";
    const string DefaultModel = "Assets/Synty/PolygonGeneric/Models/Generic_Characters.fbx";

    [MenuItem("Tools/Journey3D/Build Controller Test Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var chosen = Selection.activeObject as GameObject;   // select a character prefab first to use it
        if (chosen == null || !AssetDatabase.Contains(chosen)) chosen = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultModel);
        var wolf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Journey3D/Prefabs/DireWolf.prefab");
        if (chosen == null || wolf == null) { Debug.LogError("[TestScene] Missing character model or DireWolf prefab."); return; }

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(6f, 1f, 6f);

        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 0.05f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f); cc.skinWidth = 0.035f;
        var model = new GameObject("Model").transform;
        model.SetParent(player.transform, false);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(chosen);
        body.transform.SetParent(model, false);
        var meshes = body.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (chosen.name == "Generic_Characters")   // one file holding many characters: show the first
            for (int i = 1; i < meshes.Length; i++) meshes[i].gameObject.SetActive(false);
        var animator = body.GetComponentInChildren<Animator>();
        if (animator == null) animator = body.AddComponent<Animator>();
        animator.applyRootMotion = false;
        if (!animator.isHuman) Debug.LogWarning("[TestScene] " + chosen.name + " is not Humanoid, so pack animations will not retarget.");

        var input = player.AddComponent<PlayerInputSource3D>();
        var pc = player.AddComponent<PlayerController3D>();
        pc.input = input; pc.modelRoot = model; pc.animator = animator;
        player.AddComponent<PlayerCombat3D>().startingWeaponId = GW.ExampleWeapons.AbrahamsBlade;

        var cam = Camera.main;
        var rig = cam.gameObject.AddComponent<ThirdPersonCamera>();
        rig.target = player.transform; rig.input = input; pc.cameraRig = rig;

        var canvas = new GameObject("Canvas", typeof(Canvas));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var label = new GameObject("Prompt", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(canvas.transform, false);
        var prompt = canvas.AddComponent<InteractionPromptView>();
        SetRef(prompt, "label", label);

        var engine = new GameObject("Engine");
        var boot = engine.AddComponent<EngineBootstrap>();
        boot.useSaturdayTutorial = false;
        boot.sandbox = true;
        boot.controllerMode = Characters.ControllerMode.ThirdPerson3D;
        boot.player = player.transform;
        SetRef(boot, "promptView", prompt);
        engine.AddComponent<EngineHud>().cam = cam;
        engine.AddComponent<CombatWorld>();
        engine.AddComponent<CombatHud>();
        engine.AddComponent<SpawnWorld>();

        var spawn = new GameObject("Wolf Spawn");
        spawn.transform.position = new Vector3(0f, 0f, 16f);
        var spawner = spawn.AddComponent<SpawnerAuthoring>();
        spawner.entries = new[] { new SpawnerEntryData { prefab = wolf } };
        spawner.maxAlive = 3;
        spawner.radius = 4f;

        var lab = engine.AddComponent<ControllerTestLab>();
        lab.player = pc; lab.animator = animator; lab.wolfSpawn = spawn;
        lab.controllers = AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.Contains("AC_Polygon") || p.Contains("SwordPlayer") || p.Contains("Warrior") && !p.Contains("Interface") || p.Contains("Ninja"))
            .Select(p => (RuntimeAnimatorController)AssetDatabase.LoadAssetAtPath<AnimatorController>(p))
            .ToList();

        EditorSceneManager.SaveScene(player.scene, ScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.All(s => s.path != ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[TestScene] Built " + ScenePath + " with " + lab.controllers.Count + " controller(s).");
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
