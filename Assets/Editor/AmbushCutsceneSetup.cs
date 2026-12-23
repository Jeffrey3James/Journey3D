using System.Collections.Generic;
using System.Linq;
using FC_CutsceneSystem;
using GameUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using J = GameModel.JourneyToTheEndModel;

/// <summary>
/// Tools > Journey To The End > Set Up Ambush Cutscene
///
/// The player gets jumped on the road in the open world:
///   1. OpenWorld: a "BanditAmbush" object at the "bandit_pass" trigger that Wire Prologue made, with three
///      placeholder bandits, two cameras, and the Fantacode graph "bandit_ambush". The trigger itself is not touched.
///   2. Bootstrap: a SceneTransitionOnCutscene, so the player wakes up at Simone's when the cutscene ends.
///
/// Safe to run again: anything that already exists is left alone. If you move bandit_pass later, delete "BanditAmbush" and the "bandit_ambush" graph, then run this again.
/// </summary>
public static class AmbushCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/OpenWorld.unity";
    const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    const string GraphEditorPrefab = "Assets/Fantacode Studios/Dialogue & Cutscene System/Prefab/Manager/Cutscene Graph Editor.prefab";
    const string CharacterFolder = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";
    const string PosePath = "Assets/Animations/Orbs/AC_OrbsTwin.controller";   // arms-folded idle, so nobody T-poses
    const string RootName = "BanditAmbush";

    sealed class Line
    {
        public string speaker, text, camera;
        public bool? cast;      // show or hide the bandits as this line starts
    }

    static Line Say(string speaker, string text, string camera = null, bool? cast = null)
    { return new Line { speaker = speaker, text = text, camera = camera, cast = cast }; }

    // Draft dialogue: edit here before running, or in the Fantacode window afterwards.
    static readonly Line[] Script =
    {
        Say("",              "The road narrows. Someone has been waiting.", "AmbushCam_Behind", true),
        Say("Bandit",        "That's a heavy bag for a man walking alone."),
        Say("Bandit",        "Set it down. The axe too.", "AmbushCam_Front"),
        Say("Second Bandit", "Don't make this a long afternoon."),
        Say("",              "He reaches for the axe. A boot scrapes on the road behind him.", "AmbushCam_Behind"),
        Say("",              "Something hard meets the back of his head.", null, false),
    };

    [MenuItem("Tools/Journey To The End/Set Up Ambush Cutscene")]
    public static void Run()
    {/*
        if (EditorApplication.isPlayingOrWillEnterPlayMode)
        {
            EditorUtility.DisplayDialog("Set up the ambush", "Leave Play mode first.", "OK");
            return;
        }*/
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var report = new List<string>();
        if (BuildOpenWorld(report)) BuildBootstrap(report);
        var text = string.Join("\n", report);
        Debug.Log("Set Up Ambush Cutscene:\n" + text);
        EditorUtility.DisplayDialog("Set Up Ambush Cutscene", text, "OK");
    }

    [MenuItem("Tools/Journey To The End/Play Ambush Cutscene (Play mode)")]
    static void PlayNow()
    {
        var engine = EngineBootstrap.Engine;
        if (!Application.isPlaying || engine == null)
        {
            EditorUtility.DisplayDialog("Play the ambush", "Press Play from Bootstrap, travel to the open world, then use this.", "OK");
            return;
        }
        engine.PlayCutscene(J.CutsceneIds.BanditAmbush);
    }

    static bool BuildOpenWorld(List<string> report)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (root == null)
        {
            // Stage it where the trigger is, facing the way the player walks in from the arrival point.
            var pass = InScene<QuestEventEmitter>(scene).FirstOrDefault(e => e.eventKey == J.Location.BanditPass.Value);
            if (pass == null)
            {
                report.Add("ERROR: OpenWorld has no '" + J.Location.BanditPass.Value + "' trigger. Nothing was changed.");
                return false;
            }
            var arrival = InScene<SpawnPoint>(scene).FirstOrDefault(p => p.id == SpawnId.Default);
            var walking = arrival != null ? pass.transform.position - arrival.transform.position : Vector3.forward;
            walking.y = 0f;
            var facing = walking.sqrMagnitude > 0.01f ? Quaternion.LookRotation(walking) : Quaternion.identity;

            var poses = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PosePath);
            if (poses == null) report.Add("Note: " + PosePath + " is missing, so the bandits will T-pose.");

            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var origin = pass.transform.position;
            origin.y -= 0.05f;      // the pad sits just above the ground
            root.transform.SetPositionAndRotation(origin, facing);

            var cast = new GameObject("Cast");
            cast.transform.SetParent(root.transform, false);
            Bandit(cast.transform, "SM_Gen_Chr_Prisoner_Male_01", new Vector3(0f, 0f, 6f), 180f, poses, report);
            Bandit(cast.transform, "SM_Gen_Chr_Street_Male_02", new Vector3(3f, 0f, 5f), 210f, poses, report);
            Bandit(cast.transform, "SM_Gen_Chr_Peasent_Male_01", new Vector3(-2.5f, 0f, -4f), 30f, poses, report);
            cast.SetActive(false);      // the graph shows them

            MakeCamera("AmbushCam_Behind", root.transform, new Vector3(2.5f, 3f, -8f), new Vector3(0f, 1.2f, 3f));
            MakeCamera("AmbushCam_Front", root.transform, new Vector3(-2f, 2f, 11f), new Vector3(0f, 1.3f, 0f));

            var shot = new GameObject("OpeningShot_" + J.CutsceneIds.BanditAmbush).AddComponent<CutsceneOpeningShot>();
            shot.transform.SetParent(root.transform, false);
            shot.cutsceneId = J.CutsceneIds.BanditAmbush;
            shot.shotCamera = root.transform.Find("AmbushCam_Behind").GetComponent<Camera>();
            report.Add("Built the bandits and cameras under '" + RootName + "'.");
        }
        else report.Add("'" + RootName + "' is already in OpenWorld; left as it is (delete it to rebuild).");

        if (!InScene<FantacodeCutsceneBridge>(scene).Any())
        {
            var go = new GameObject("FantacodeCutsceneBridge");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<FantacodeCutsceneBridge>();
            report.Add("Added a FantacodeCutsceneBridge to OpenWorld.");
        }

        bool ok = BuildGraph(scene, root.transform, report);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return ok;
    }

    static void Bandit(Transform cast, string prefabName, Vector3 at, float yaw, RuntimeAnimatorController poses, List<string> report)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterFolder + prefabName + ".prefab");
        if (prefab == null) { report.Add("Missing prefab " + prefabName); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cast);
        go.name = "Bandit";
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var animator = go.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = poses;
        animator.applyRootMotion = false;
    }

    static void MakeCamera(string name, Transform root, Vector3 at, Vector3 lookAt)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.localPosition = at;
        go.transform.LookAt(root.TransformPoint(lookAt));
        go.AddComponent<Camera>().fieldOfView = 50f;    // no AudioListener: the game camera keeps that
        go.SetActive(false);                            // the graph switches it on
    }

    static bool BuildGraph(Scene scene, Transform root, List<string> report)
    {
        var id = J.CutsceneIds.BanditAmbush;
        if (InScene<CutsceneGraph>(scene).Any(g => g.name == id || g.graphName == id))
        {
            report.Add("A graph named '" + id + "' already exists; left as it is.");
            return true;
        }

        var castT = root.Find("Cast");
        var behind = root.Find("AmbushCam_Behind");
        var front = root.Find("AmbushCam_Front");
        if (castT == null || behind == null || front == null)
        {
            report.Add("ERROR: '" + RootName + "' is missing its Cast or cameras. Delete it and run this again.");
            return false;
        }

        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (manager == null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GraphEditorPrefab);
            if (prefab == null) { report.Add("ERROR: can't find " + GraphEditorPrefab); return false; }
            manager = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponentInChildren<CutsceneEditorManager>(true);
        }

        var graph = manager.CreateNewGraph(id);
        graph.graphName = id;

        NodeBase spine = graph.nodes.First(n => n.nodeType == NodeType.Start);
        float x = 300f;
        foreach (var line in Script)
        {
            var dialogue = (DialogueNode)manager.CreateNode(graph, NodeType.Dialog, new Vector2(x, 50f));
            dialogue.speaker = line.speaker;
            dialogue.DialogText = line.text;
            spine.output.CreateConnection(dialogue.input);

            // Side nodes hang off the same parent as the line, so they start when the line does.
            if (line.camera != null)
            {
                var cut = (CutSceneNode)manager.CreateNode(graph, NodeType.Cutscene, new Vector2(x, 220f));
                var action = new ChangeCameraAction(null);
                action.newCam = (line.camera == "AmbushCam_Front" ? front : behind).GetComponent<Camera>();
                action.blendTime = 0f;
                cut.currentAction = action;
                spine.output.CreateConnection(cut.input);
            }
            if (line.cast.HasValue)
            {
                var trigger = (TriggerEventNode)manager.CreateNode(graph, NodeType.TriggerEvent, new Vector2(x, 360f));
                UnityEventTools.AddBoolPersistentListener(trigger.Event, castT.gameObject.SetActive, line.cast.Value);
                spine.output.CreateConnection(trigger.input);
            }

            spine = dialogue;
            x += 280f;
        }
        EditorUtility.SetDirty(graph);
        report.Add("Built the cutscene graph '" + id + "' (" + Script.Length + " draft lines).");
        return true;
    }

    static void BuildBootstrap(List<string> report)
    {
        var scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        if (InScene<SceneTransitionOnCutscene>(scene).Any(t => t.cutsceneId == J.CutsceneIds.BanditAmbush))
        {
            report.Add("Bootstrap already changes scene after the ambush.");
        }
        else
        {
            var go = new GameObject("WakeAtSimonesAfterAmbush");
            SceneManager.MoveGameObjectToScene(go, scene);
            var t = go.AddComponent<SceneTransitionOnCutscene>();
            t.cutsceneId = J.CutsceneIds.BanditAmbush;
            t.target = SceneId.SimoneProperty;
            t.thenPlayCutscene = J.CutsceneIds.SimoneWake;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.Add("Bootstrap: after the ambush the player now wakes up at Simone's.");
        }
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }
}
