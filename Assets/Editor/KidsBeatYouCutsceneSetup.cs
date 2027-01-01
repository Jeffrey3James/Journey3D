using System.Collections.Generic;
using System.Linq;
using FC_CutsceneSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using J = GameModel.JourneyToTheEndModel;

/// <summary>
/// Tools > Journey To The End > Set Up Beaten Cutscene
///
/// Adds the Fantacode graph "kids_beat_you" to SimoneProperty. It plays after the scripted loss to the twins.
/// Safe to run again: an existing graph is left alone. The lines are drafts.
/// </summary>
public static class KidsBeatYouCutsceneSetup
{
    const string ScenePath = "Assets/Scenes/SimoneProperty.unity";

    static readonly (string speaker, string text)[] Script =
    {
        ("",       "You hit the dirt. You don't get back up."),
        ("Carter", "That's it? I was just warming up."),
        ("Carson", "Never laid a finger on either of us."),
        ("Simone", "See? Without your Aura, the road will finish you."),
        ("Simone", "Get up. Round the back there are five orbs. Let's find out what you are."),
    };

    // [MenuItem("Tools/Journey To The End/Set Up Beaten Cutscene")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);
        var id = J.CutsceneIds.KidsBeatYou;

        if (InScene<CutsceneGraph>(scene).Any(g => g.name == id || g.graphName == id))
        {
            Debug.Log("A graph named '" + id + "' already exists; nothing changed.");
            return;
        }
        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (manager == null)
        {
            Debug.LogError("SimoneProperty needs the Cutscene Graph Editor. Nothing changed.");
            return;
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
            spine = dialogue;
            x += 280f;
        }

        EditorUtility.SetDirty(graph);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Built the cutscene graph '" + id + "' (" + Script.Length + " lines).");
    }

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }
}
