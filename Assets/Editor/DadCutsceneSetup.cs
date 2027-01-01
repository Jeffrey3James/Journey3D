using System.Collections.Generic;
using System.IO;
using System.Linq;
using FC_CutsceneSystem;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey To The End > Set Up Dad Cutscene
///
/// Turns Dad's first talk (the errand) from a conversation into a short Fantacode cutscene with simple gestures:
///   1. Switches Generic_Characters.fbx to a Humanoid rig, so the idle pack's clips can play on Dad's model.
///   2. Builds Assets/Animations/Dad/AC_DadTalk.controller from clips in Synty/AnimationIdles (idle + a few one-shot gestures).
///   3. Gives Dad's model that controller (scene: Journey3D).
///   4. Builds a Fantacode graph called "abraham_errand": his lines, each playing a gesture.
///   5. Points Dad's TalkAuthoring at it, only while the quest step "talk_abraham" is active.
///
/// Safe to run again: each step checks what is already there and leaves it alone.
/// </summary>
public static class DadCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/Journey3D.unity";
    const string RigPath = "Assets/Synty/PolygonGeneric/Models/Generic_Characters.fbx";
    const string ControllerFolder = "Assets/Animations/Dad";
    const string ControllerPath = ControllerFolder + "/AC_DadTalk.controller";

    const string DadInteractableId = "abraham";     // TalkAuthoring.id on Dad
    const string CutsceneId = "abraham_errand";     // the graph's name = the id the bridge and TalkAuthoring use
    const string QuestStep = "talk_abraham";        // the cutscene replaces the conversation only while this is active
    const string Speaker = "Abraham";

    // Animator state name -> clip file (Polygon, masculine) in Synty/AnimationIdles. Idle loops; the rest play once and return to Idle.
    const string IdleState = "Idle";
    static readonly string[][] States =
    {
        new[] { IdleState,            "A_POLY_IDL_Base_Masc" },
        new[] { "Greet",              "A_POLY_IDL_HeadNod_Greet_Masc" },
        new[] { "NodSmall",           "A_POLY_IDL_HeadNod_Small_Masc" },
        new[] { "NodLarge",           "A_POLY_IDL_HeadNod_Large_Masc" },
        new[] { "ShakeSmall",         "A_POLY_IDL_HeadShake_Small_Masc" },
        new[] { "PointForward",       "A_POLY_IDL_PointHand_Index_F_Masc" },
        new[] { "PointForwardSmall",  "A_POLY_IDL_PointHand_Index_F_Small_Masc" },
        new[] { "PointLeft",          "A_POLY_IDL_PointHand_Index_L_Masc" },
        new[] { "PointRight",         "A_POLY_IDL_PointHand_Index_R_Masc" },
        new[] { "LookLeft",           "A_POLY_IDL_Look_L_Masc" },
        new[] { "LookRight",          "A_POLY_IDL_Look_R_Masc" },
        new[] { "Plead",              "A_POLY_IDL_Plead_F_Masc" },
    };

    // The lines are Dad's first meeting from JourneyToTheEndConversations.AbrahamConversation(), split into short beats.
    // Each beat plays one gesture while its line is on screen. Edit freely, then delete the graph and run this again
    // (or just edit the nodes in the Fantacode window).
    static readonly string[][] Beats =
    {
        new[] { "Greet",             "Good morning my child. How are you this morning?" },
        new[] { "NodSmall",          "I have an errand for you." },
        new[] { "PointForwardSmall", "On the Table there is Map and a signed voucher for Cutlas Diamonds." },
        new[] { "ShakeSmall",        "I cant let you go out into the world without a way to protect yourself." },
        new[] { "LookRight",         "In the back of the property. You remember that Rock I told you to never go near." },
        new[] { "PointForward",      "Go to the very end of it. There is something there for you." },
    };

    // [MenuItem("Tools/Journey To The End/Set Up Dad Cutscene")]
    public static void Run()
    {
       /* if (EditorApplication.isPlayingOrWillEnterPlayMode)
        {
            EditorUtility.DisplayDialog("Set up Dad's cutscene", "Leave Play mode first.", "OK");
            return;
        }*/

        if (!EditorUtility.DisplayDialog("Set up Dad's cutscene",
                "This will:\n" +
                "  - switch Generic_Characters.fbx to a Humanoid rig\n" +
                "  - create " + ControllerPath + "\n" +
                "  - open and change the Journey3D scene (Dad's Animator, a new cutscene graph, Dad's Talk settings)\n\n" +
                "Anything that already exists is left as it is.",
                "Go", "Cancel"))
            return;

        var report = new List<string>();

        if (!SetUpRig(report)) { Finish(report, false); return; }

        var controller = SetUpController(report);
        if (controller == null) { Finish(report, false); return; }

        var scene = OpenScene(report);
        if (!scene.IsValid()) { Finish(report, false); return; }

        var talk = InScene<TalkAuthoring>(scene).FirstOrDefault(t => t.id == DadInteractableId);
        if (talk == null)
        {
            report.Add("ERROR: no TalkAuthoring with id '" + DadInteractableId + "' in " + ScenePath + ". Is Dad's id different?");
            Finish(report, false);
            return;
        }

        var animator = talk.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            report.Add("ERROR: Dad ('" + talk.name + "') has no Animator under him. Put his character model under him first.");
            Finish(report, false);
            return;
        }

        AssignController(animator, controller, report);
        BuildGraph(scene, animator, report);
        WireTalk(talk, report);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report.Add("Saved " + ScenePath + ".");
        Finish(report, true);
    }

    // ------------------------------------------------------------------ 1. rig

    static bool SetUpRig(List<string> report)
    {
        var importer = AssetImporter.GetAtPath(RigPath) as ModelImporter;
        if (importer == null)
        {
            report.Add("ERROR: can't find " + RigPath + ". Is Dad's model from a different file?");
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

    // ------------------------------------------------------------------ 2. controller

    static AnimatorController SetUpController(List<string> report)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (existing != null)
        {
            report.Add(ControllerPath + " already exists; leaving it as it is (delete it to rebuild).");
            return existing;
        }

        var missing = new List<string>();
        var clips = new Dictionary<string, AnimationClip>();
        foreach (var s in States)
        {
            var clip = FindClip(s[1]);
            if (clip == null) missing.Add(s[1]); else clips[s[0]] = clip;
        }
        if (!clips.ContainsKey(IdleState))
        {
            report.Add("ERROR: couldn't find the idle clip " + States[0][1] + " in Synty/AnimationIdles.");
            return null;
        }
        if (missing.Count > 0)
            report.Add("Skipped these clips (not found): " + string.Join(", ", missing));

        if (!AssetDatabase.IsValidFolder(ControllerFolder))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Animations")) AssetDatabase.CreateFolder("Assets", "Animations");
            AssetDatabase.CreateFolder("Assets/Animations", "Dad");
        }

        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var machine = controller.layers[0].stateMachine;

        var idle = machine.AddState(IdleState, new Vector3(300f, 0f, 0f));
        idle.motion = clips[IdleState];
        machine.defaultState = idle;

        int i = 0;
        foreach (var s in States)
        {
            if (s[0] == IdleState || !clips.ContainsKey(s[0])) continue;
            var state = machine.AddState(s[0], new Vector3(600f, i * 55f - 250f, 0f));
            state.motion = clips[s[0]];
            var back = state.AddTransition(idle);          // plays once, then returns to Idle on its own
            back.hasExitTime = true;
            back.exitTime = 0.9f;
            back.hasFixedDuration = true;
            back.duration = 0.25f;
            i++;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        report.Add("Created " + ControllerPath + " (" + (clips.Count) + " states, all gestures return to Idle).");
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

    // ------------------------------------------------------------------ 3. scene + Dad's Animator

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
        SceneManager.SetActiveScene(scene);   // the graph is created in the active scene
        return scene;
    }

    static void AssignController(Animator animator, RuntimeAnimatorController controller, List<string> report)
    {
        if (animator.runtimeAnimatorController == controller)
        {
            report.Add("Dad's Animator already uses " + controller.name + ".");
            return;
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;     // the idle clips are in place; don't let a stray offset move him
        EditorUtility.SetDirty(animator);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        report.Add("Gave Dad's Animator (" + animator.gameObject.name + ") the controller " + controller.name + ".");
    }

    // ------------------------------------------------------------------ 4. the cutscene graph

    static void BuildGraph(Scene scene, Animator animator, List<string> report)
    {
        foreach (var graph in InScene<CutsceneGraph>(scene))
        {
            if (graph.name == CutsceneId || graph.graphName == CutsceneId)
            {
                report.Add("A cutscene graph named '" + CutsceneId + "' already exists; leaving it as it is (delete its object to rebuild).");
                return;
            }
        }

        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (manager == null)
        {
            report.Add("ERROR: no 'Cutscene Graph Editor' object (CutsceneEditorManager) in the scene, so no graph was made. " +
                       "Drag Fantacode Studios > Prefab > Manager > Cutscene Graph Editor into the scene and run this again.");
            return;
        }

        var made = manager.CreateNewGraph(CutsceneId);
        made.graphName = CutsceneId;
        if (made.gameObject.scene != scene)
            report.Add("WARNING: the new graph landed in scene '" + made.gameObject.scene.name + "', not Journey3D " +
                       "(another Cutscene Graph Editor is loaded). Move it into Journey3D by hand.");

        NodeBase previous = made.nodes.First(n => n.nodeType == NodeType.Start);
        float x = 300f;
        foreach (var beat in Beats)
        {
            var node = (DialogueNode)manager.CreateNode(made, NodeType.Dialog, new Vector2(x, 50f));
            node.speaker = Speaker;
            node.DialogText = beat[1];
            node.wantToPlayAnm = true;
            node.objectSource = ObjectSource.AssignObject;
            node.animator = animator;
            node.anmName = beat[0];
            node.anmLayerIndex = 0;
            node.crossFadeTime = 0.25f;

            previous.output.CreateConnection(node.input);
            previous = node;
            x += 280f;
        }

        EditorUtility.SetDirty(made);
        report.Add("Built the cutscene graph '" + CutsceneId + "' (" + Beats.Length + " lines, each with a gesture).");
    }

    // ------------------------------------------------------------------ 5. Dad's Talk settings

    static void WireTalk(TalkAuthoring talk, List<string> report)
    {
        if (talk.cutsceneId == CutsceneId && talk.cutsceneWhileActive == QuestStep)
        {
            report.Add("Dad's Talk settings already point at the cutscene.");
            return;
        }
        talk.cutsceneId = CutsceneId;
        talk.cutsceneWhileActive = QuestStep;
        EditorUtility.SetDirty(talk);
        PrefabUtility.RecordPrefabInstancePropertyModifications(talk);
        report.Add("Dad now plays '" + CutsceneId + "' instead of the conversation while '" + QuestStep + "' is active.");
    }

    // ------------------------------------------------------------------ helpers

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }

    static void Finish(List<string> report, bool ok)
    {
        var text = string.Join("\n", report);
        if (ok) Debug.Log("Set Up Dad Cutscene:\n" + text);
        else Debug.LogError("Set Up Dad Cutscene stopped:\n" + text);
        EditorUtility.DisplayDialog(ok ? "Dad's cutscene is set up" : "Stopped", text, "OK");
    }
}
