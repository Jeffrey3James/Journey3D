using System.Collections.Generic;
using System.Linq;
using FC_CutsceneSystem;
using GameUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using J = GameModel.JourneyToTheEndModel;

/// <summary>
/// Tools > Journey To The End > Set Up Simone Wake Cutscene
///
/// Adds the Fantacode graph "simone_wake" and two cameras to SimoneProperty, framed on the arrival point (the bed) and Simone.
/// Nothing already in the scene is moved. Safe to run again: an existing graph or "SimoneWake" object is left alone.
/// </summary>
public static class SimoneWakeCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/SimoneProperty.unity";
    const string RootName = "SimoneWake";
    const string BedCam = "WakeCam_Bed";
    const string RoomCam = "WakeCam_Room";

    sealed class Line
    {
        public string speaker, text, camera;
    }

    static Line Say(string speaker, string text, string camera = null)
    { return new Line { speaker = speaker, text = text, camera = camera }; }

    // From Docs/Chapter-2.md. Edit here before running, or in the Fantacode window afterwards.
    static readonly Line[] Script =
    {
        Say("",       "You wake under a quilt, your shoulder bandaged. A woman sits close by.", BedCam),
        Say("Simone", "I wouldn't. Not unless you want to meet the floor."),
        Say("Simone", "This is Simone's Hold. My hands found you face down in the road."),
        Say("",       "You push yourself up to leave.", RoomCam),
        Say("Simone", "You won't make it to the capital."),
        Say("Simone", "Because you can't harness your Hemdawn Aura. Out there, without it, you will never survive.", BedCam),
        Say("Simone", "Come outside. Meet my kids.", RoomCam),
    };

    // [MenuItem("Tools/Journey To The End/Set Up Simone Wake Cutscene")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Set up Simone's wake-up", "Leave Play mode first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var report = new List<string>();
        Build(report);
        var text = string.Join("\n", report);
        Debug.Log("Set Up Simone Wake Cutscene:\n" + text);
        EditorUtility.DisplayDialog("Set Up Simone Wake Cutscene", text, "OK");
    }

    [MenuItem("Tools/Journey To The End/Play Simone Wake Cutscene (Play mode)")]
    static void PlayNow()
    {
        var engine = EngineBootstrap.Engine;
        if (!Application.isPlaying || engine == null)
        {
            EditorUtility.DisplayDialog("Play Simone's wake-up", "Press Play from Bootstrap, travel to Simone's, then use this.", "OK");
            return;
        }
        engine.PlayCutscene(J.CutsceneIds.SimoneWake);
    }

    static void Build(List<string> report)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        var id = J.CutsceneIds.SimoneWake;
        if (InScene<CutsceneGraph>(scene).Any(g => g.name == id || g.graphName == id))
        {
            report.Add("A graph named '" + id + "' already exists; nothing changed.");
            return;
        }

        var bed = InScene<SpawnPoint>(scene).FirstOrDefault(p => p.id == SpawnId.Default);
        var simone = InScene<TalkAuthoring>(scene).FirstOrDefault(t => t.id == J.Who.Simone.Value);
        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (bed == null || simone == null || manager == null)
        {
            report.Add("ERROR: SimoneProperty needs its arrival SpawnPoint, Simone and the Cutscene Graph Editor. Nothing changed.");
            return;
        }

        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (root == null)
        {
            root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            var head = bed.transform.position;
            var her = simone.transform.position;
            her.y = head.y;
            var toHer = her - head;
            toHer = toHer.sqrMagnitude > 0.01f ? toHer.normalized : Vector3.forward;
            var side = Vector3.Cross(Vector3.up, toHer);

            // Over his shoulder at Simone, then wide from the side with both in frame.
            MakeCamera(BedCam, root.transform, head - toHer * 1.5f + side * 0.8f + Vector3.up * 1.6f, her + Vector3.up * 1.2f);
            MakeCamera(RoomCam, root.transform, (head + her) * 0.5f + side * 6f + Vector3.up * 2.5f, (head + her) * 0.5f + Vector3.up);

            var shot = new GameObject("OpeningShot_" + id).AddComponent<CutsceneOpeningShot>();
            shot.transform.SetParent(root.transform, false);
            shot.cutsceneId = id;
            shot.shotCamera = root.transform.Find(BedCam).GetComponent<Camera>();
            shot.blendSeconds = 0f;     // straight after the fade-in, so cut rather than glide
        }

        var bedCam = root.transform.Find(BedCam);
        var roomCam = root.transform.Find(RoomCam);
        if (bedCam == null || roomCam == null)
        {
            report.Add("ERROR: '" + RootName + "' is missing a camera. Delete it and run this again.");
            return;
        }

        if (!InScene<FantacodeCutsceneBridge>(scene).Any())
        {
            var go = new GameObject("FantacodeCutsceneBridge");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<FantacodeCutsceneBridge>();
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

            // The camera node hangs off the same parent as the line, so it switches when the line starts.
            if (line.camera != null)
            {
                var cut = (CutSceneNode)manager.CreateNode(graph, NodeType.Cutscene, new Vector2(x, 220f));
                var action = new ChangeCameraAction(null);
                action.newCam = (line.camera == BedCam ? bedCam : roomCam).GetComponent<Camera>();
                action.blendTime = 0f;
                cut.currentAction = action;
                spine.output.CreateConnection(cut.input);
            }

            spine = dialogue;
            x += 280f;
        }

        EditorUtility.SetDirty(graph);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report.Add("Built the cutscene graph '" + id + "' (" + Script.Length + " lines) and two cameras.");
    }

    static void MakeCamera(string name, Transform root, Vector3 at, Vector3 lookAt)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = at;
        go.transform.LookAt(lookAt);
        go.AddComponent<Camera>().fieldOfView = 50f;    // no AudioListener: the game camera keeps that
        go.SetActive(false);                            // the graph switches it on
    }

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }
}
