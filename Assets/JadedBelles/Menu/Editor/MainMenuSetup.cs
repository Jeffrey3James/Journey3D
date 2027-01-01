using System.Collections.Generic;
using System.IO;
using System.Linq;
using CharacterCreation;
using GameMenus;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Creates the character catalog and the MainMenu scene and puts it first in Build Settings. Safe to run again.</summary>
public static class MainMenuSetup
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string Dir = "Assets/JadedBelles/Menu";
    const string CatalogPath = Dir + "/Resources/CharacterCatalog.asset";
    const string Dark = "Assets/PolygonDarkFantasy/Prefabs/Characters/";
    const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";
    const string Idles = "Assets/Synty/AnimationIdles/Animations/Polygon/";

    // [MenuItem("JadedBelles/Menu/Set Up Main Menu")]
    static void SetUp()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Dir + "/Resources");
        AssetDatabase.Refresh();
        BuildCatalog();
        BuildScene();

        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("[Menu] MainMenu is ready and first in Build Settings. Press Play.");
    }

    /// <summary>An existing catalog is kept, so your edits survive.</summary>
    static void BuildCatalog()
    {
        if (AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CatalogPath) != null) return;
        var c = ScriptableObject.CreateInstance<CharacterCatalog>();
        var dark = Materials("Assets/PolygonDarkFantasy/Materials/Alts");
        var generic = Materials("Assets/Synty/PolygonGeneric/Materials/Alts");

        Outfit(c, "m_peasant", "Peasant", Sex.Male, Generic + "SM_Gen_Chr_Peasent_Male_01.prefab", generic);
        Outfit(c, "m_hunter", "Hunter", Sex.Male, Dark + "SM_Chr_Hunter_Male_01.prefab", dark);
        Outfit(c, "m_gravedigger", "Gravedigger", Sex.Male, Dark + "SM_Chr_Gravedigger_Male_01.prefab", dark);
        Outfit(c, "f_peasant", "Peasant", Sex.Female, Generic + "SM_Gen_Chr_Peasent_Female_01.prefab", generic);
        Outfit(c, "f_hunter", "Hunter", Sex.Female, Dark + "SM_Chr_Hunter_Female_01.prefab", dark);
        Outfit(c, "f_witch", "Witch", Sex.Female, Dark + "SM_Chr_Witch_Female_01.prefab", dark);
        Outfit(c, "f_priest", "Priestess", Sex.Female, Dark + "SM_Chr_Priest_Female_01.prefab", dark);

        Hair(c, "m_hair", "Hunter hair", Sex.Male, "SM_Chr_Attach_Hunter_Hair_Male_01");
        Hair(c, "m_hat", "Hunter hat", Sex.Male, "SM_Chr_Attach_Hunter_Hat_Male_01");
        Hair(c, "f_hair", "Hunter hair", Sex.Female, "SM_Chr_Attach_Hunter_Hair_Female_01");
        Hair(c, "f_witchhair", "Witch hair", Sex.Female, "SM_Chr_Attach_Witch_Hair_01");
        Hair(c, "f_hat", "Hunter hat", Sex.Female, "SM_Chr_Attach_Hunter_Hat_Female_01");

        // Three voices each. Drop your recordings into the clips of each one.
        foreach (var sex in new[] { Sex.Male, Sex.Female })
        {
            var names = new[] { "Steady", "Bright", "Low" };
            var pitch = new[] { 1f, 1.12f, 0.9f };
            for (int i = 0; i < names.Length; i++)
                c.voices.Add(new CharacterCatalog.Voice { id = sex + "_" + i, label = names[i], sex = sex, pitch = pitch[i], clips = new AudioClip[0] });
        }

        c.maleIdle = Idle(Idles + "Masculine/Base/Stances/A_POLY_IDL_Base_Masc.fbx", "MenuIdleMale");
        c.femaleIdle = Idle(Idles + "Feminine/Base/Stances/A_POLY_IDL_Base_Femn.fbx", "MenuIdleFemale");
        AssetDatabase.CreateAsset(c, CatalogPath);
    }

    static List<Material> Materials(string folder)
    {
        // One colour set per family (_01_A, _01_B, _01_C) keeps the picker short.
        return AssetDatabase.FindAssets("t:Material", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p).Contains("_01_")).OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<Material>).ToList();
    }

    static T Need<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogWarning("[Menu] Not found, assign it in CharacterCatalog: " + path);
        return asset;
    }

    static void Outfit(CharacterCatalog c, string id, string label, Sex sex, string path, List<Material> colors)
    {
        var prefab = Need<GameObject>(path);
        if (prefab != null) c.outfits.Add(new CharacterCatalog.Outfit { id = id, label = label, sex = sex, prefab = prefab, colors = new List<Material>(colors) });
    }

    static void Hair(CharacterCatalog c, string id, string label, Sex sex, string name)
    {
        var prefab = Need<GameObject>(Dark + "Attachments/" + name + ".prefab");
        if (prefab != null) c.hairs.Add(new CharacterCatalog.Hair { id = id, label = label, sex = sex, prefab = prefab });
    }

    static RuntimeAnimatorController Idle(string fbx, string name)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(a => !a.name.StartsWith("__"));
        if (clip == null) { Debug.LogWarning("[Menu] No idle clip in " + fbx); return null; }
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(Dir + "/Resources/" + name + ".controller", clip);
    }

    static void BuildScene()
    {
        if (File.Exists(ScenePath)) return;   // your own dressing of the scene is kept
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.transform.position = new Vector3(0f, 1.3f, -3.6f);
        cam.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.09f);

        var stand = new GameObject("PreviewStand").transform;
        stand.position = new Vector3(0.9f, 0f, 0f);
        new GameObject("MainMenu").AddComponent<MainMenu>().previewStand = stand;
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
