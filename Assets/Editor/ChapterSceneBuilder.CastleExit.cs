using SceneSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Den = GameModel.DireWolfDenModel;
using Kit = Journey3DSceneBuilder;
using Marker = MapsUnity.BuiltInMarker;

/// <summary>
/// Tools > Journey To The End > Add Castle Exit
/// Adds a way from BanyorpCastle back to the open world, switched on once Banyorp's fate is decided.
/// It only touches BanyorpCastle, under its own "CastleExit" root, so Wire Prologue does not remove it.
/// Running it again replaces that root.
/// </summary>
public static partial class ChapterSceneBuilder
{
    const string ExitRoot = "CastleExit";

    // [MenuItem("Tools/Journey To The End/Add Castle Exit")]
    static void AddCastleExit()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene(ScenesDir + "BanyorpCastle.unity", OpenSceneMode.Single);
        if (Find("CastleDungeon") != null) { Debug.Log("The castle dungeon already has its exit."); return; }
        var keep = Find("Anchor_Door_Keep");
        if (keep == null)
        {
            Debug.LogError("Add Castle Exit: BanyorpCastle has no Anchor_Door_Keep.");
            return;
        }

        foreach (var top in scene.GetRootGameObjects())
            if (top.name == ExitRoot) Object.DestroyImmediate(top);

        padMat = Kit.Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
        var root = new GameObject(ExitRoot).transform;

        // Just inside the keep doorway: the player walks through it on the way out, well clear of where Banyorp fought.
        var door = Door(root, "ToOpenWorld", keep.position - keep.forward * 1.8f, SceneId.OpenWorld, SpawnId.FromEast);
        Marked(door, Marker.Gate);
        Gated(root, Den.Steps.AfterBanyorp, door, false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Castle exit added to BanyorpCastle.");
    }
}
