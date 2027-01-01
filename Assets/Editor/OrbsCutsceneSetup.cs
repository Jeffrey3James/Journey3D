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
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey To The End > Set Up Orbs Cutscene
///
/// Builds "The Orbs" (the five-orb aura test, ending in Dawnbreak) as a Fantacode cutscene with the id "orbs":
///   1. Makes sure Generic_Characters.fbx is Humanoid, so the idle pack's clips can play on the placeholder cast.
///   2. Creates two animator controllers in Assets/Animations/Orbs (Simone's gestures; the twins' smug / glance / scared / wary poses).
///   3. Puts a placeholder set in the SimoneProperty scene under "OrbsCutscene": a ring of five orbs on pedestals, Simone and the twins
///      (Synty characters), two cutscene cameras, and an OrbsCutsceneStage component that animates the orbs and the cast.
///   4. Builds the graph "orb_reveal" (the id the quest uses) in the same scene, with a Cutscene Graph Editor, a FantacodeCutsceneBridge
///      and an opening-shot marker, then checks that every camera / event reference actually saved: each line of dialogue, with Trigger Event / Change Camera nodes that fire as the line starts.
///
/// Safe to run again: each step leaves what already exists alone.
/// </summary>
public static class OrbsCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/SimoneProperty.unity";
    const string GraphEditorPrefab = "Assets/Fantacode Studios/Dialogue & Cutscene System/Prefab/Manager/Cutscene Graph Editor.prefab";
    const string RigPath = "Assets/Synty/PolygonGeneric/Models/Generic_Characters.fbx";
    const string CharacterFolder = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";

    const string Folder = "Assets/Animations/Orbs";
    const string MaterialFolder = Folder + "/Materials";
    const string SimoneControllerPath = Folder + "/AC_OrbsSimone.controller";
    const string TwinControllerPath = Folder + "/AC_OrbsTwin.controller";

    // Must equal JourneyToTheEndModel.CutsceneIds.OrbReveal: the quest step "orb_reveal" plays this id.
    const string CutsceneId = "orb_reveal";
    const string RootName = "OrbsCutscene";

    // Placeholder cast. Swap the models later; the states below only need a Humanoid Animator.
    const string SimonePrefab = "SM_Gen_Chr_Peasent_Female_01.prefab";
    const string CarterPrefab = "SM_Gen_Chr_Street_Male_01.prefab";
    const string CarsonPrefab = "SM_Gen_Chr_Business_Female_01.prefab";

    static readonly string[] OrbNames = { "Dawnward", "Dawnshift", "Dawnreach", "Dawnforge", "Dawnbind" };

    // state name, clip file (Synty/AnimationIdles, Polygon masculine), "return" = plays once and goes back to the first state, "hold" = stays.
    // The first entry of each list is the default state.
    static readonly string[][] SimoneStates =
    {
        new[] { "Idle",         "A_POLY_IDL_Base_Masc",                       "hold" },
        new[] { "NodSmall",     "A_POLY_IDL_HeadNod_Small_Masc",              "return" },
        new[] { "PointForward", "A_POLY_IDL_PointHand_Index_F_Masc",          "return" },
        new[] { "ChinScratch",  "A_POLY_IDL_Thoughtful_R_ChinScratch_Masc",   "return" },
        new[] { "ShakeSmall",   "A_POLY_IDL_HeadShake_Small_Masc",            "return" },
    };

    static readonly string[][] TwinStates =
    {
        new[] { "Smug",         "A_POLY_IDL_ArmsFolded_Casual_Loop_Masc",     "hold" },
        new[] { "GlanceRight",  "A_POLY_IDL_Look_R_Masc",                     "return" },
        new[] { "GlanceLeft",   "A_POLY_IDL_Look_L_Masc",                     "return" },
        new[] { "ScaredRight",  "A_POLY_IDL_Look_R_Scared_Masc",              "return" },
        new[] { "ScaredLeft",   "A_POLY_IDL_Look_L_Scared_Masc",              "return" },
        new[] { "ShakeSmall",   "A_POLY_IDL_HeadShake_Small_Masc",            "return" },
        new[] { "Wary",         "A_POLY_IDL_Posture_Shy_Loop_Masc",           "hold" },
    };

    // ------------------------------------------------------------------ the script
    // Narration lines have no speaker. The lines Stro quoted are word for word (Carter's "it's picky", "Mom, what's wrong with
    // him?", Carson's "that explains why..."); the rest are drafts in the same voices: Carter jokes, Carson is dry and short.

    delegate void Wire(UnityEvent evt, OrbsCutsceneStage stage);

    sealed class Side
    {
        public string camera;
        public Wire[] wires;
    }

    sealed class Line
    {
        public string speaker;
        public string text;
        public Side[] sides;     // each runs as the line starts
    }

    static Line Say(string speaker, string text, params Side[] sides) { return new Line { speaker = speaker, text = text, sides = sides }; }
    static Line Narrate(string text, params Side[] sides) { return Say("", text, sides); }
    static Side Do(params Wire[] wires) { return new Side { wires = wires }; }
    static Side Cut(string camera) { return new Side { camera = camera }; }

    static readonly Wire Begin = (e, s) => UnityEventTools.AddVoidPersistentListener(e, s.Begin);
    static readonly Wire Glance = (e, s) => UnityEventTools.AddVoidPersistentListener(e, s.TwinsGlance);
    static readonly Wire SimoneCloser = (e, s) => UnityEventTools.AddVoidPersistentListener(e, s.SimoneCloser);
    static readonly Wire CarsonBack = (e, s) => UnityEventTools.AddVoidPersistentListener(e, s.CarsonStepBack);
    static readonly Wire Finish = (e, s) => UnityEventTools.AddVoidPersistentListener(e, s.Finish);
    static Wire Touch(int orb) { return (e, s) => UnityEventTools.AddIntPersistentListener(e, s.TouchOrb, orb); }
    static Wire Simone(string state) { return (e, s) => UnityEventTools.AddStringPersistentListener(e, s.PlaySimone, state); }

    static readonly Line[] Script =
    {
        // 1. Setup
        Say("Simone", "Come with me. This is what I brought you out here for.", Cut("OrbsCam_Wide"), Do(Begin, Simone("NodSmall"))),
        Say("Carter", "Still can't believe they lost to us."),
        Say("Simone", "Five orbs, one for each branch. Each one answers a person's aura. Touch the one that calls to you.", Do(Simone("PointForward"))),

        // 2. Dawnward
        Narrate("You touch the first orb. Its glow dulls, and it hardens like stone.", Do(Touch(0))),
        Say("Carter", "Ha. It's picky."),

        // 3. Dawnshift
        Narrate("The second orb flickers through every color, then sputters out.", Do(Touch(1))),
        Narrate("Carter and Carson stop smirking. They trade a look, and Simone steps closer.", Do(Glance, SimoneCloser)),

        // 4. Dawnreach (the loud one)
        Narrate("The third orb bursts and throws you back onto the grass.", Cut("OrbsCam_Reverse"), Do(Touch(2))),
        Narrate("Carter and Carson flinch at the same instant. Simone doesn't move."),

        // 5. Dawnforge
        Narrate("You get back up. Cracks spread across the fourth orb.", Do(Touch(3))),
        Narrate("The joke is gone. Carson takes half a step back.", Do(CarsonBack)),
        Say("Carson", "That isn't supposed to happen."),

        // 6. Dawnbind
        Narrate("The last orb pulls away from your hand, as if it wants nothing to do with you.", Do(Touch(4))),
        Narrate("Nobody speaks."),
        Say("Carter", "Mom, what's wrong with them?"),

        // 7. Simone's reveal
        Narrate("Simone is quiet for a long moment.", Do(Simone("ChinScratch"))),
        Say("Simone", "Dawnbreak."),
        Say("Simone", "Most people can only reach their primary branch and the two next to it. You have no branch of your own, so you can reach all five.", Do(Simone("PointForward"))),
        Say("Carson", "That explains why we could beat them."),

        // 8. Close (the rematch itself is gameplay: hook it to OrbsCutsceneStage.onFinished)
        Narrate("You turn back to Carter and Carson. This time, they look more careful than confident.", Do(Finish)),
    };

    // ------------------------------------------------------------------ entry points

    // [MenuItem("Tools/Journey To The End/Set Up Orbs Cutscene")]
    public static void Run()
    {
        // In Play mode Bootstrap and other scenes are loaded too, so Fantacode's FindObjectOfType could pick a Cutscene Graph Editor
        // from another scene, and references saved across scenes come back as None.
        /*if (EditorApplication.isPlayingOrWillEnterPlayMode)
        {
            EditorUtility.DisplayDialog("Set up the Orbs cutscene", "Leave Play mode first.", "OK");
            return;
        }*/

        if (!EditorUtility.DisplayDialog("Set up the Orbs cutscene",
                "This will:\n" +
                "  - make Generic_Characters.fbx a Humanoid rig (if it isn't)\n" +
                "  - create two animator controllers in " + Folder + "\n" +
                "  - open and change the SimoneProperty scene: a placeholder set (orbs, Simone, Carter, Carson, two cameras), a Cutscene Graph Editor, a cutscene bridge and the cutscene graph '" + CutsceneId + "'\n\n" +
                "Anything that already exists is left as it is.",
                "Go", "Cancel"))
            return;

        var report = new List<string>();

        if (!SetUpRig(report)) { Finish_(report, false); return; }

        var simoneController = SetUpController(SimoneControllerPath, SimoneStates, report);
        var twinController = SetUpController(TwinControllerPath, TwinStates, report);
        if (simoneController == null || twinController == null) { Finish_(report, false); return; }

        var scene = OpenScene(report);
        if (!scene.IsValid()) { Finish_(report, false); return; }

        var stage = SetUpStage(scene, simoneController, twinController, report);
        if (stage == null) { Finish_(report, false); return; }

        BuildGraph(scene, stage, report);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report.Add("Saved " + ScenePath + ".");
        Finish_(report, true);
    }

    [MenuItem("Tools/Journey To The End/Play Orbs Cutscene (Play mode)")]
    static void PlayNow()
    {
        var engine = EngineBootstrap.Engine;
        if (!Application.isPlaying || engine == null)
        {
            EditorUtility.DisplayDialog("Play the Orbs cutscene", "Press Play and start the game first (from the Bootstrap scene), then use this.", "OK");
            return;
        }
        engine.PlayCutscene(CutsceneId);
    }

    // ------------------------------------------------------------------ 1. rig

    static bool SetUpRig(List<string> report)
    {
        var importer = AssetImporter.GetAtPath(RigPath) as ModelImporter;
        if (importer == null)
        {
            report.Add("ERROR: can't find " + RigPath + ".");
            return false;
        }

        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            report.Add("Switched Generic_Characters.fbx to Humanoid.");
        }
        else report.Add("Generic_Characters.fbx is already Humanoid.");

        var avatar = AssetDatabase.LoadAllAssetsAtPath(RigPath).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            report.Add("ERROR: Unity could not build a Humanoid avatar from Generic_Characters.fbx. " +
                       "Select the file > Rig tab > Configure..., fix the bones that show red, Apply, then run this again.");
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ 2. controllers

    static AnimatorController SetUpController(string path, string[][] states, List<string> report)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null)
        {
            report.Add(path + " already exists; leaving it as it is (delete it to rebuild).");
            return existing;
        }

        var clips = new Dictionary<string, AnimationClip>();
        var missing = new List<string>();
        foreach (var s in states)
        {
            var clip = FindClip(s[1]);
            if (clip == null) missing.Add(s[1]); else clips[s[0]] = clip;
        }
        if (!clips.ContainsKey(states[0][0]))
        {
            report.Add("ERROR: couldn't find the default clip " + states[0][1] + " in Synty/AnimationIdles.");
            return null;
        }
        if (missing.Count > 0) report.Add("Skipped these clips (not found): " + string.Join(", ", missing));

        EnsureFolder(Folder);

        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;

        var first = machine.AddState(states[0][0], new Vector3(300f, 0f, 0f));
        first.motion = clips[states[0][0]];
        machine.defaultState = first;

        int i = 0;
        foreach (var s in states.Skip(1))
        {
            if (!clips.ContainsKey(s[0])) continue;
            var state = machine.AddState(s[0], new Vector3(600f, i * 55f - 150f, 0f));
            state.motion = clips[s[0]];
            if (s[2] == "return")
            {
                var back = state.AddTransition(first);
                back.hasExitTime = true;
                back.exitTime = 0.9f;
                back.hasFixedDuration = true;
                back.duration = 0.25f;
            }
            i++;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        report.Add("Created " + path + " (" + clips.Count + " states).");
        return controller;
    }

    static AnimationClip FindClip(string fileName)
    {
        string fallback = null;
        foreach (var guid in AssetDatabase.FindAssets(fileName + " t:Model"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
            if (!path.Contains("AnimationIdles")) { if (fallback == null) fallback = path; continue; }
            var clip = FirstClip(path);
            if (clip != null) return clip;
        }
        return fallback != null ? FirstClip(fallback) : null;
    }

    static AnimationClip FirstClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    // ------------------------------------------------------------------ 3. scene and placeholder set

    static Scene OpenScene(List<string> report)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                report.Add("Cancelled: the open scenes weren't saved.");
                return default(Scene);
            }
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        SceneManager.SetActiveScene(scene);
        return scene;
    }

    static OrbsCutsceneStage SetUpStage(Scene scene, RuntimeAnimatorController simoneController, RuntimeAnimatorController twinController, List<string> report)
    {
        var existing = InScene<OrbsCutsceneStage>(scene).FirstOrDefault();
        if (existing != null)
        {
            report.Add("'" + RootName + "' is already in the scene; leaving it as it is (delete the object to rebuild).");
            return existing;
        }

        // Somewhere inside the 80 x 80 ground. Move the whole "OrbsCutscene" object to the real spot behind Simone's property.
        var origin = new Vector3(-22f, 0f, 22f);
        RaycastHit hit;
        if (Physics.Raycast(origin + Vector3.up * 50f, Vector3.down, out hit, 200f)) origin.y = hit.point.y;

        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = origin;

        var stage = root.AddComponent<OrbsCutsceneStage>();
        var ring = new GameObject("RingCenter");
        ring.transform.SetParent(root.transform, false);
        stage.ringCenter = ring.transform;

        EnsureFolder(MaterialFolder);
        var pedestalMat = MakeMaterial("Orb_Pedestal", new Color(0.35f, 0.35f, 0.38f), 0f);

        stage.orbs = new Renderer[OrbNames.Length];
        const float radius = 3.2f;
        for (int i = 0; i < OrbNames.Length; i++)
        {
            float angle = (i - 2) * 72f * Mathf.Deg2Rad;     // orb 2 straight ahead; the ring is a regular pentagon
            var spot = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;

            var pedestal = Prop(PrimitiveType.Cylinder, "Pedestal_" + OrbNames[i], root.transform, spot + Vector3.up * 0.5f, new Vector3(0.7f, 0.5f, 0.7f));
            pedestal.GetComponent<Renderer>().sharedMaterial = pedestalMat;

            var orb = Prop(PrimitiveType.Sphere, "Orb_" + OrbNames[i], root.transform, spot + Vector3.up * 1.45f, Vector3.one * 0.8f);
            orb.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Orb_" + OrbNames[i], stage.orbColors[i], 2f);
            stage.orbs[i] = orb.GetComponent<Renderer>();
        }

        // The cast stands outside the ring, facing it, mirrored: Carter on Simone's left, Carson on her right, same pose.
        var simone = Actor("Simone", SimonePrefab, root.transform, new Vector3(0f, 0f, -6.5f), simoneController, report);
        var carter = Actor("Carter", CarterPrefab, root.transform, new Vector3(-1.6f, 0f, -6.5f), twinController, report);
        var carson = Actor("Carson", CarsonPrefab, root.transform, new Vector3(1.6f, 0f, -6.5f), twinController, report);
        if (simone == null || carter == null || carson == null)
        {
            Object.DestroyImmediate(root);
            report.Add("ERROR: one of the placeholder character prefabs is missing, so the set wasn't built.");
            return null;
        }
        stage.simone = simone.transform; stage.carter = carter.transform; stage.carson = carson.transform;
        stage.simoneAnimator = simone.GetComponentInChildren<Animator>(true);
        stage.carterAnimator = carter.GetComponentInChildren<Animator>(true);
        stage.carsonAnimator = carson.GetComponentInChildren<Animator>(true);

        // Wide: behind the cast, so the framing is symmetrical. Reverse: past the ring, looking back at the player and the three of them.
        MakeCamera("OrbsCam_Wide", root.transform, new Vector3(0f, 2.4f, -11f), new Vector3(0f, 1.2f, 0f));
        MakeCamera("OrbsCam_Reverse", root.transform, new Vector3(0f, 2.0f, 7.5f), new Vector3(0f, 1.3f, -5.5f));

        EditorUtility.SetDirty(stage);
        report.Add("Built the placeholder set under '" + RootName + "' at " + origin + " (move that object where you want it).");
        return stage;
    }

    static GameObject Prop(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        var collider = go.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);    // nothing here should block him afterwards
        return go;
    }

    static GameObject Actor(string name, string prefabFile, Transform parent, Vector3 localPos, RuntimeAnimatorController controller, List<string> report)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + prefabFile);
        if (prefab == null)
        {
            report.Add("Missing prefab " + CharacterFolder + prefabFile);
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;

        var animator = go.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        return go;
    }

    static Camera MakeCamera(string name, Transform parent, Vector3 localPos, Vector3 lookAtLocal)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.LookAt(parent.TransformPoint(lookAtLocal));
        var cam = go.AddComponent<Camera>();      // no AudioListener: the game camera keeps that
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.fieldOfView = 50f;
        go.SetActive(false);                      // the graph switches it on
        return cam;
    }

    static Material MakeMaterial(string assetName, Color color, float glow)
    {
        var path = MaterialFolder + "/" + assetName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (glow > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * glow);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ------------------------------------------------------------------ 4. the cutscene graph

    static void BuildGraph(Scene scene, OrbsCutsceneStage stage, List<string> report)
    {
        foreach (var existing in InScene<CutsceneGraph>(scene))
        {
            if (existing.name == CutsceneId || existing.graphName == CutsceneId)
            {
                report.Add("A cutscene graph named '" + CutsceneId + "' already exists; leaving it as it is (delete its object to rebuild).");
                return;
            }
        }

        var manager = EnsureManager(scene, report);
        if (manager == null) return;
        EnsureBridge(scene, report);

        var cameras = new Dictionary<string, Camera>();
        foreach (var name in new[] { "OrbsCam_Wide", "OrbsCam_Reverse" })
        {
            var t = stage.transform.Find(name);
            if (t == null || t.GetComponent<Camera>() == null)
            {
                report.Add("ERROR: camera '" + name + "' is missing under '" + RootName + "', so no graph was made.");
                return;
            }
            cameras[name] = t.GetComponent<Camera>();
        }

        var graph = manager.CreateNewGraph(CutsceneId);
        graph.graphName = CutsceneId;
        if (graph.gameObject.scene != scene)
        {
            // References from a graph in one scene to cameras / the stage in another scene are saved as None.
            report.Add("ERROR: the new graph landed in scene '" + graph.gameObject.scene.name + "', not SimoneProperty " +
                       "(another Cutscene Graph Editor is loaded). It was removed; close the other scenes and run this again.");
            Object.DestroyImmediate(graph.gameObject);
            return;
        }
        var camNodes = new List<KeyValuePair<CutSceneNode, string>>();

        NodeBase spine = graph.nodes.First(n => n.nodeType == NodeType.Start);
        float x = 300f;
        int sideCount = 0;
        foreach (var line in Script)
        {
            var dialogue = (DialogueNode)manager.CreateNode(graph, NodeType.Dialog, new Vector2(x, 50f));
            dialogue.speaker = line.speaker;
            dialogue.DialogText = line.text;
            spine.output.CreateConnection(dialogue.input);

            // Side nodes hang off the same parent as the line, so they start the moment the line does.
            float y = 220f;
            foreach (var side in line.sides)
            {
                NodeBase node;
                if (side.camera != null)
                {
                    var cut = (CutSceneNode)manager.CreateNode(graph, NodeType.Cutscene, new Vector2(x, y));
                    var action = new ChangeCameraAction(null);
                    action.newCam = cameras[side.camera];
                    action.blendTime = 0f;
                    cut.currentAction = action;
                    camNodes.Add(new KeyValuePair<CutSceneNode, string>(cut, side.camera));
                    node = cut;
                }
                else
                {
                    var trigger = (TriggerEventNode)manager.CreateNode(graph, NodeType.TriggerEvent, new Vector2(x, y));
                    foreach (var wire in side.wires) wire(trigger.Event, stage);
                    node = trigger;
                }
                spine.output.CreateConnection(node.input);
                y += 140f;
                sideCount++;
            }

            spine = dialogue;
            x += 280f;
        }

        // Set the cameras once more now that every node exists, then check that nothing came out empty.
        foreach (var pair in camNodes)
        {
            var action = pair.Key.currentAction as ChangeCameraAction;
            if (action != null) action.newCam = cameras[pair.Value];
        }
        EditorUtility.SetDirty(graph);

        int empty = CountEmptyReferences(graph);
        if (empty > 0)
            report.Add("ERROR: " + empty + " camera / event reference(s) in graph '" + CutsceneId + "' are empty. Delete the graph object and run this again.");

        EnsureOpeningShot(stage, cameras["OrbsCam_Wide"], report);
        report.Add("Built the cutscene graph '" + CutsceneId + "': " + Script.Length + " lines, " + sideCount + " camera / event nodes.");
    }

    // ------------------------------------------------------------------ the rest of what the cutscene needs in this scene

    static CutsceneEditorManager EnsureManager(Scene scene, List<string> report)
    {
        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (manager != null) return manager;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GraphEditorPrefab);
        if (prefab == null)
        {
            report.Add("ERROR: can't find the prefab '" + GraphEditorPrefab + "', so no graph was made.");
            return null;
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        manager = instance.GetComponentInChildren<CutsceneEditorManager>(true);
        report.Add("Added a 'Cutscene Graph Editor' to " + scene.name + " (the graph has to live in the same scene as the cameras it uses).");
        return manager;
    }

    // The bridge is what turns engine.PlayCutscene("orb_reveal") into this graph playing. Journey3D has its own; it unloads with that scene.
    static void EnsureBridge(Scene scene, List<string> report)
    {
        if (InScene<FantacodeCutsceneBridge>(scene).Any()) return;
        var go = new GameObject("FantacodeCutsceneBridge");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<FantacodeCutsceneBridge>();
        report.Add("Added a FantacodeCutsceneBridge to " + scene.name + ".");
    }

    // The player's camera glides to OrbsCam_Wide before the graph starts (see CutsceneOpeningShot).
    static void EnsureOpeningShot(OrbsCutsceneStage stage, Camera wide, List<string> report)
    {
        foreach (var s in stage.GetComponentsInChildren<CutsceneOpeningShot>(true))
            if (s.cutsceneId == CutsceneId) return;

        var go = new GameObject("OpeningShot_" + CutsceneId);
        go.transform.SetParent(stage.transform, false);
        var shot = go.AddComponent<CutsceneOpeningShot>();
        shot.cutsceneId = CutsceneId;
        shot.shotCamera = wide;
        shot.blendSeconds = 1.5f;
        report.Add("Added an opening shot: the camera glides to OrbsCam_Wide for 1.5s before the cutscene starts.");
    }

    // Camera and Trigger Event references that came out as None (they would be skipped silently, or black out the screen).
    static int CountEmptyReferences(CutsceneGraph graph)
    {
        int empty = 0;
        foreach (var n in graph.nodes)
        {
            var cut = n as CutSceneNode;
            if (cut != null)
            {
                var action = cut.currentAction as ChangeCameraAction;
                if (action != null && action.newCam == null) empty++;
            }
            var trigger = n as TriggerEventNode;
            if (trigger != null)
                for (int i = 0; i < trigger.Event.GetPersistentEventCount(); i++)
                    if (trigger.Event.GetPersistentTarget(i) == null) empty++;
        }
        return empty;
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
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }

    static void Finish_(List<string> report, bool ok)
    {
        var text = string.Join("\n", report);
        if (ok) Debug.Log("Set Up Orbs Cutscene:\n" + text);
        else Debug.LogError("Set Up Orbs Cutscene stopped:\n" + text);
        EditorUtility.DisplayDialog(ok ? "The Orbs cutscene is set up" : "Stopped", text, "OK");
    }
}
