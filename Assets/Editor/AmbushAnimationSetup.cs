using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > Journey To The End > Set Up Ambush Animations. Run after Set Up Ambush Cutscene. Safe to run again.</summary>
public static class AmbushAnimationSetup
{
    const string Sword = "Assets/Animations/SwordAttack/Polygon/";

    // [MenuItem("Tools/Journey To The End/Set Up Ambush Animations")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/OpenWorld.unity", OpenSceneMode.Single);
        var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "BanditAmbush");
        var cast = root != null ? root.transform.Find("Cast") : null;
        if (cast == null)
        {
            Debug.LogError("Set Up Ambush Animations: no BanditAmbush/Cast. Run Set Up Ambush Cutscene first.");
            return;
        }

        var director = root.GetComponent<AmbushCinematics>();
        if (director == null) director = root.AddComponent<AmbushCinematics>();
        director.cast = cast;
        director.walk = Clip("Assets/Animations/Cutscenes/A_Walk_F_Masc_Humanoid.fbx");
        director.idle = Find("A_POLY_IDL_Base_Masc");
        director.threaten = Find("A_POLY_IDL_PointHand_Index_F_Masc");
        director.strike = Clip(Sword + "Attack/HeavyCombo01/A_Attack_HeavyCombo01A_Sword.fbx");
        director.fall = Clip(Sword + "Death/A_Death_F_01_Sword.fbx");

        EditorUtility.SetDirty(director);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Set Up Ambush Animations: done.");
    }

    static AnimationClip Clip(string path)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) Debug.LogWarning("Set Up Ambush Animations: missing clip " + path);
        return clip;
    }

    static AnimationClip Find(string name)
    {
        var path = AssetDatabase.FindAssets(name + " t:Model").Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
        if (path != null) return Clip(path);
        Debug.LogWarning("Set Up Ambush Animations: missing clip " + name);
        return null;
    }
}
