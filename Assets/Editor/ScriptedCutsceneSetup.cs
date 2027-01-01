using System.Collections.Generic;
using System.IO;
using System.Linq;
using FC_CutsceneSystem;
using GameUnity;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey To The End > Build Cutscene From Script
///
/// Turns a script file (CUTSCENE-SCRIPT-TEMPLATE.md) into a Fantacode cutscene: a placeholder set and cast high above the
/// scene, the cameras, and a graph with one dialogue node per line. Running it again replaces what it made last time.
/// </summary>
public static class ScriptedCutsceneSetup
{
    const string ScriptFolder = "Assets/JadedBelles/Game/Content/Cutscenes";
    const string DefaultScript = ScriptFolder + "/stormfang_to_bobbi.script.txt";
    const string GraphEditorPrefab = "Assets/Fantacode Studios/Dialogue & Cutscene System/Prefab/Manager/Cutscene Graph Editor.prefab";
    const string RigPath = "Assets/Synty/PolygonGeneric/Models/Generic_Characters.fbx";
    const string CharacterFolder = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";
    const string Folder = "Assets/Animations/ScriptedCutscenes";
    const string ControllerPath = Folder + "/AC_CutsceneActor.controller";
    const float Height = 300f;   // the set sits far above the world, so nothing in the scene gets in shot

    // state, clip file, "return" = plays once then goes back to Idle
    static readonly string[][] States =
    {
        new[] { "Idle",        "A_POLY_IDL_Base_Masc",                     "hold" },
        new[] { "Walk",        "A_MOD_BL_Walk_F_Masc",                     "hold" },
        new[] { "NodSmall",    "A_POLY_IDL_HeadNod_Small_Masc",            "return" },
        new[] { "ShakeSmall",  "A_POLY_IDL_HeadShake_Small_Masc",          "return" },
        new[] { "Point",       "A_POLY_IDL_PointHand_Index_F_Masc",        "return" },
        new[] { "ChinScratch", "A_POLY_IDL_Thoughtful_R_ChinScratch_Masc", "return" },
    };

    // [MenuItem("Tools/Journey To The End/Build Cutscene From Script")]
    public static void BuildStormfangToBobbi() { Build(DefaultScript); }

    // [MenuItem("Tools/Journey To The End/Build Cutscene From Another Script...")]
    public static void BuildOther()
    {
        var path = EditorUtility.OpenFilePanel("Cutscene script", ScriptFolder, "txt");
        if (!string.IsNullOrEmpty(path)) Build(path);
    }

    [MenuItem("Tools/Journey To The End/Play Stormfang to Bobbi Cutscene (Play mode)")]
    static void PlayNow()
    {
        var engine = EngineBootstrap.Engine;
        if (!Application.isPlaying || engine == null)
        {
            EditorUtility.DisplayDialog("Play the cutscene", "Press Play from the Bootstrap scene first, and be in the open world.", "OK");
            return;
        }
        engine.PlayCutscene("stormfang_to_bobbi");
    }

    static void Build(string scriptPath)
    {
        /*if (EditorApplication.isPlayingOrWillEnterPlayMode) { Stop("Leave Play mode first."); return; }*/
        if (!File.Exists(scriptPath)) { Stop("Can't find " + scriptPath); return; }

        var script = CutsceneScript.Parse(File.ReadAllText(scriptPath));
        if (script.errors.Count > 0) { Stop("The script has mistakes:\n" + string.Join("\n", script.errors.Take(15))); return; }

        if (!EditorUtility.DisplayDialog("Build cutscene '" + script.id + "'",
                "This opens " + script.scene + " and replaces the set and graph for '" + script.id + "' with what the script says (" +
                script.lines.Count + " lines). Hand edits to that graph or set are lost.", "Build", "Cancel"))
            return;

        // Check every asset before touching the scene.
        var prefabs = new Dictionary<string, GameObject>();
        foreach (var actor in script.actors)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + actor.prefab + ".prefab");
            if (prefab == null) { Stop("No prefab " + CharacterFolder + actor.prefab + ".prefab (actor " + actor.name + ")."); return; }
            prefabs[actor.name] = prefab;
        }
        var controller = SetUpAnimation();
        if (controller == null) return;

        var scene = SceneManager.GetSceneByPath(script.scene);
        if (!scene.IsValid() || !scene.isLoaded || SceneManager.sceneCount > 1)
        {
            // Only this scene may be open, or the graph can land in another scene's Cutscene Graph Editor.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            scene = EditorSceneManager.OpenScene(script.scene, OpenSceneMode.Single);
        }
        SceneManager.SetActiveScene(scene);

        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (manager == null)
        {
            var editorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GraphEditorPrefab);
            if (editorPrefab == null) { Stop("Can't find " + GraphEditorPrefab); return; }
            manager = ((GameObject)PrefabUtility.InstantiatePrefab(editorPrefab, scene)).GetComponentInChildren<CutsceneEditorManager>(true);
        }
        if (!InScene<FantacodeCutsceneBridge>(scene).Any())
        {
            var bridge = new GameObject("FantacodeCutsceneBridge");
            SceneManager.MoveGameObjectToScene(bridge, scene);
            bridge.AddComponent<FantacodeCutsceneBridge>();
        }

        foreach (var old in InScene<CutsceneGraph>(scene).Where(g => g.graphName == script.id || g.name == script.id).ToList())
            Object.DestroyImmediate(old.gameObject);
        foreach (var old in InScene<ScriptedCutsceneStage>(scene).Where(s => s.cutsceneId == script.id).ToList())
            Object.DestroyImmediate(old.gameObject);

        Dictionary<string, Camera> cameras;
        var stage = BuildSet(script, scene, prefabs, controller, out cameras);
        int empty = BuildGraph(script, manager, stage, cameras);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        var message = "Built '" + script.id + "': " + script.lines.Count + " lines, " + script.actors.Count + " actors, saved in " + scene.name + ".";
        if (empty > 0) message += "\nERROR: " + empty + " camera / event reference(s) came out empty. Run this again.";
        if (empty > 0) Debug.LogError(message); else Debug.Log(message);
        EditorUtility.DisplayDialog("Cutscene built", message, "OK");
    }

    static void Stop(string message)
    {
        Debug.LogError("Build Cutscene From Script: " + message);
        EditorUtility.DisplayDialog("Stopped", message, "OK");
    }

    // ------------------------------------------------------------------ animation

    static AnimatorController SetUpAnimation()
    {
        var importer = AssetImporter.GetAtPath(RigPath) as ModelImporter;
        if (importer == null) { Stop("Can't find " + RigPath); return null; }
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
        }

        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing != null) return existing;

        EnsureFolder(Folder);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var machine = controller.layers[0].stateMachine;
        AnimatorState idle = null;
        foreach (var s in States)
        {
            var clip = FindClip(s[1]);
            if (clip == null)
            {
                Debug.LogWarning("Cutscene actors: no clip " + s[1] + ", so there is no '" + s[0] + "' animation.");
                if (idle != null) continue;
            }
            var state = machine.AddState(s[0]);
            state.motion = clip;
            if (idle == null) { idle = state; machine.defaultState = state; }
            else if (s[2] == "return")
            {
                var back = state.AddTransition(idle);
                back.hasExitTime = true;
                back.exitTime = 0.9f;
                back.hasFixedDuration = true;
                back.duration = 0.25f;
            }
        }
        AssetDatabase.SaveAssets();
        return controller;
    }

    static AnimationClip FindClip(string fileName)
    {
        foreach (var guid in AssetDatabase.FindAssets(fileName + " t:Model"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip != null) return clip;
        }
        return null;
    }

    // ------------------------------------------------------------------ set

    static ScriptedCutsceneStage BuildSet(CutsceneScript script, Scene scene, Dictionary<string, GameObject> prefabs,
                                          RuntimeAnimatorController controller, out Dictionary<string, Camera> cameras)
    {
        var root = new GameObject("Cutscene_" + script.id);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = new Vector3(0f, Height, 0f);

        var stage = root.AddComponent<ScriptedCutsceneStage>();
        stage.cutsceneId = script.id;
        var set = Child("Set", root.transform);
        stage.set = set.gameObject;

        var materials = new Dictionary<string, Material>();
        EnsureFolder(Folder + "/Materials");
        foreach (var box in script.boxes)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = box.name;
            go.transform.SetParent(set, false);
            go.transform.localPosition = V(box.centre);
            go.transform.localScale = V(box.size);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(box.colour, materials);
        }

        foreach (var mark in script.marks)
        {
            var t = Child("Mark_" + mark.name, set);
            t.localPosition = V(mark.position);
            t.localRotation = Quaternion.Euler(0f, mark.yaw, 0f);
            stage.marks.Add(new ScriptedCutsceneStage.Named { name = mark.name, transform = t });
        }

        foreach (var actor in script.actors)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[actor.name], set);
            go.name = actor.name;
            var animator = go.GetComponentInChildren<Animator>(true);
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            go.SetActive(false);
            stage.actors.Add(new ScriptedCutsceneStage.Named { name = actor.name, transform = go.transform });
        }

        cameras = new Dictionary<string, Camera>();
        foreach (var shot in script.cameras)
        {
            var t = Child(shot.name, root.transform);
            t.localPosition = V(shot.position);
            t.LookAt(root.transform.TransformPoint(V(shot.lookAt)));
            var cam = t.gameObject.AddComponent<Camera>();   // no AudioListener
            cam.fieldOfView = 50f;
            cam.farClipPlane = 200f;
            t.gameObject.SetActive(false);                   // the graph switches it on
            cameras[shot.name] = cam;
        }

        set.gameObject.SetActive(false);
        EditorUtility.SetDirty(stage);
        return stage;
    }

    static Transform Child(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static Vector3 V(float[] a) { return new Vector3(a[0], a[1], a[2]); }

    static Material MaterialFor(string html, Dictionary<string, Material> cache)
    {
        Material material;
        if (cache.TryGetValue(html, out material)) return material;
        var path = Folder + "/Materials/Set_" + html.TrimStart('#') + ".mat";
        material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Color colour;
            if (!ColorUtility.TryParseHtmlString(html, out colour)) colour = Color.grey;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader != null ? shader : Shader.Find("Standard")) { color = colour };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
            AssetDatabase.CreateAsset(material, path);
        }
        cache[html] = material;
        return material;
    }

    // ------------------------------------------------------------------ graph

    static int BuildGraph(CutsceneScript script, CutsceneEditorManager manager, ScriptedCutsceneStage stage, Dictionary<string, Camera> cameras)
    {
        var graph = manager.CreateNewGraph(script.id);
        graph.graphName = script.id;

        NodeBase spine = graph.nodes.First(n => n.nodeType == NodeType.Start);
        var cuts = new List<KeyValuePair<CutSceneNode, Camera>>();
        var triggers = new List<TriggerEventNode>();
        float x = 300f;
        bool first = true;

        foreach (var line in script.lines)
        {
            var dialogue = (DialogueNode)manager.CreateNode(graph, NodeType.Dialog, new Vector2(x, 50f));
            dialogue.speaker = line.speaker;
            dialogue.DialogText = line.text;
            spine.output.CreateConnection(dialogue.input);

            // Side nodes hang off the same parent as the line, so they start the moment the line does, in this order.
            float y = 220f;
            var events = line.commands.Where(c => c.verb != "cam").ToList();
            if (first || events.Count > 0)
            {
                var trigger = (TriggerEventNode)manager.CreateNode(graph, NodeType.TriggerEvent, new Vector2(x, y));
                if (first) UnityEventTools.AddVoidPersistentListener(trigger.Event, stage.Begin);
                foreach (var c in events) Wire(trigger, stage, c);
                spine.output.CreateConnection(trigger.input);
                triggers.Add(trigger);
                y += 140f;
                first = false;
            }
            foreach (var c in line.commands.Where(c => c.verb == "cam"))
            {
                var cut = (CutSceneNode)manager.CreateNode(graph, NodeType.Cutscene, new Vector2(x, y));
                cut.currentAction = new ChangeCameraAction(null) { newCam = cameras[c.a], blendTime = 0f };
                cuts.Add(new KeyValuePair<CutSceneNode, Camera>(cut, cameras[c.a]));
                spine.output.CreateConnection(cut.input);
                y += 140f;
            }

            spine = dialogue;
            x += 280f;
        }

        // Set the cameras once more now that every node exists, then count anything that came out empty.
        int empty = 0;
        foreach (var pair in cuts)
        {
            var action = pair.Key.currentAction as ChangeCameraAction;
            if (action != null) action.newCam = pair.Value;
            if (action == null || action.newCam == null) empty++;
        }
        foreach (var trigger in triggers)
            for (int i = 0; i < trigger.Event.GetPersistentEventCount(); i++)
                if (trigger.Event.GetPersistentTarget(i) == null) empty++;
        EditorUtility.SetDirty(graph);
        return empty;
    }

    static void Wire(TriggerEventNode node, ScriptedCutsceneStage stage, CutsceneScript.Command c)
    {
        var e = node.Event;
        switch (c.verb)
        {
            case "black": UnityEventTools.AddBoolPersistentListener(e, stage.Black, c.a == "on"); break;
            case "show": UnityEventTools.AddStringPersistentListener(e, stage.Show, c.a + " " + c.b); break;
            case "walk": UnityEventTools.AddStringPersistentListener(e, stage.Walk, c.a + " " + c.b); break;
            case "hide": UnityEventTools.AddStringPersistentListener(e, stage.Hide, c.a); break;
            case "face": UnityEventTools.AddStringPersistentListener(e, stage.Face, c.a + " " + c.b); break;
            case "gesture": UnityEventTools.AddStringPersistentListener(e, stage.Gesture, c.a + " " + c.b); break;
        }
    }

    // ------------------------------------------------------------------ helpers

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToList();
    }
}
