using System.Collections.Generic;
using System.IO;
using System.Linq;
using FC_CutsceneSystem;
using GameUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using J = GameModel.JourneyToTheEndModel;

/// <summary>
/// Tools > Journey To The End > Set Up Simone Cinematics
///
/// Run after Set Up Orbs Cutscene and Set Up Simone Wake Cutscene. In SimoneProperty it:
///   1. copies the walk / fall clips it needs into Assets/Animations/Cutscenes and imports the copies as Humanoid,
///   2. gives the orb stage its clips,
///   3. adds a SimoneCinematics object (staging for simone_wake and kids_beat_you, building that graph if it is missing),
///   4. rewrites the lines that called the player "him" (only lines still worded as generated),
///   5. makes the player reach out when touching an orb in gameplay.
/// Safe to run again.
/// </summary>
public static class SimoneCinematicsSetup
{
    const string ScenePath = "Assets/Scenes/SimoneProperty.unity";
    const string CopyFolder = "Assets/Animations/Cutscenes";
    const string Locomotion = "Assets/Animations/Locomotion/Polygon/";
    const string RigPath = "Assets/Synty/PolygonGeneric/Models/Generic_Characters.fbx";

    // old line, new line
    static readonly string[,] Rewrites =
    {
        { "Still can't believe he lost to us.", "Still can't believe they lost to us." },
        { "He touches the first orb. Its glow dulls, and it hardens like stone.", "You touch the first orb. Its glow dulls, and it hardens like stone." },
        { "The third orb bursts and throws him back onto the grass.", "The third orb bursts and throws you back onto the grass." },
        { "He gets back up. Cracks spread across the fourth orb.", "You get back up. Cracks spread across the fourth orb." },
        { "The last orb pulls away from his hand, as if it wants nothing to do with him.", "The last orb pulls away from your hand, as if it wants nothing to do with you." },
        { "Mom, what's wrong with him?", "Mom, what's wrong with them?" },
        { "Most people can only reach their primary branch and the two next to it. He has no branch of his own, so he can reach all five.", "Most people can only reach their primary branch and the two next to it. You have no branch of your own, so you can reach all five." },
        { "That explains why we could beat him.", "That explains why we could beat them." },
        { "He turns back to Carter and Carson. This time, they look more careful than confident.", "You turn back to Carter and Carson. This time, they look more careful than confident." },
        { "He never touched either of us.", "Never laid a finger on either of us." },
    };

    static readonly (string speaker, string text)[] BeatenScript =
    {
        ("",       "You hit the dirt. You don't get back up."),
        ("Carter", "That's it? I was just warming up."),
        ("Carson", "Never laid a finger on either of us."),
        ("Simone", "See? Without your Aura, the road will finish you."),
        ("Simone", "Get up. Round the back there are five orbs. Let's find out what you are."),
    };

    // [MenuItem("Tools/Journey To The End/Set Up Simone Cinematics")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var report = new List<string>();
        var clips = LoadClips(report);                 // imports first: a reimport after opening the scene is avoidable
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        var stage = InScene<OrbsCutsceneStage>(scene).FirstOrDefault();
        var simone = InScene<TalkAuthoring>(scene).FirstOrDefault(t => t.id == J.Who.Simone.Value);
        var manager = InScene<CutsceneEditorManager>(scene).FirstOrDefault();
        if (stage == null || simone == null || manager == null)
        {
            Show("Nothing changed: SimoneProperty needs the OrbsCutscene object (run Set Up Orbs Cutscene), Simone and the Cutscene Graph Editor.");
            return;
        }

        stage.clips = clips;
        EditorUtility.SetDirty(stage);

        BuildBeaten(scene, manager, report);
        Reword(scene, report);
        SetUpDirector(scene, stage, simone.transform, report);
        SetUpTouches(scene, clips, report);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        report.Add("Saved " + ScenePath + ".");
        Show(string.Join("\n", report));
    }

    static void Show(string text)
    {
        Debug.Log("Set Up Simone Cinematics:\n" + text);
        EditorUtility.DisplayDialog("Set Up Simone Cinematics", text, "OK");
    }

    // ------------------------------------------------------------------ clips

    static CineClips LoadClips(List<string> report)
    {
        return new CineClips
        {
            idle = Idle("A_POLY_IDL_Base_Masc", report),
            walk = Humanoid(Locomotion + "Masculine/Locomotion/Walk/A_Walk_F_Masc.fbx", true, report),
            walkFeminine = Humanoid(Locomotion + "Feminine/Locomotion/Walk/A_Walk_F_Femn.fbx", true, report),
            stagger = Humanoid(Locomotion + "Masculine/InAir/A_InAir_FallShort_Masc.fbx", false, report),
            hardLanding = Humanoid(Locomotion + "Masculine/InAir/A_Land_IdleHard_Masc.fbx", false, report),
            nod = Idle("A_POLY_IDL_HeadNod_Small_Femn", report),
            headShake = Idle("A_POLY_IDL_HeadShake_Small_Femn", report),
            point = Idle("A_POLY_IDL_PointHand_Index_F_Femn", report),
            armsFolded = Idle("A_POLY_IDL_ArmsFolded_Casual_Loop_Femn", report),
            handsOnHips = Idle("A_POLY_IDL_HandsOnHips_Base_Loop_Masc", report),
            inspectHands = Idle("A_POLY_IDL_Inspect_Hands_Masc", report),
            wave = Idle("A_POLY_IDL_Wave_Small_Loop_Femn", report),
            reachStandIn = Idle("A_POLY_IDL_PointHand_Index_F_Masc", report),
        };
    }

    static AnimationClip Idle(string fileName, List<string> report)
    {
        foreach (var guid in AssetDatabase.FindAssets(fileName + " t:Model"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == fileName) return FirstClip(path);
        }
        report.Add("Missing clip: " + fileName);
        return null;
    }

    // The locomotion pack is imported as Generic (your controllers use it that way), so work on a Humanoid copy.
    static AnimationClip Humanoid(string source, bool loop, List<string> report)
    {
        var copy = CopyFolder + "/" + Path.GetFileNameWithoutExtension(source) + "_Humanoid.fbx";
        if (AssetImporter.GetAtPath(copy) == null)
        {
            if (!AssetDatabase.IsValidFolder(CopyFolder)) AssetDatabase.CreateFolder("Assets/Animations", "Cutscenes");
            if (!AssetDatabase.CopyAsset(source, copy)) { report.Add("Couldn't copy " + source); return null; }

            var importer = (ModelImporter)AssetImporter.GetAtPath(copy);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            var settings = importer.defaultClipAnimations;
            foreach (var s in settings) s.loopTime = loop;
            importer.clipAnimations = settings;
            importer.SaveAndReimport();
        }
        var clip = FirstClip(copy);
        if (clip == null || !clip.isHumanMotion)
            report.Add("CHECK: " + copy + " did not import as Humanoid motion (Rig tab > Configure). The actor will glide until it does.");
        return clip != null && clip.isHumanMotion ? clip : null;
    }

    static AnimationClip FirstClip(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    }

    // ------------------------------------------------------------------ the scene

    static void BuildBeaten(Scene scene, CutsceneEditorManager manager, List<string> report)
    {
        var id = J.CutsceneIds.KidsBeatYou;
        if (InScene<CutsceneGraph>(scene).Any(g => g.name == id || g.graphName == id)) return;

        var graph = manager.CreateNewGraph(id);
        graph.graphName = id;
        NodeBase spine = graph.nodes.First(n => n.nodeType == NodeType.Start);
        float x = 300f;
        foreach (var line in BeatenScript)
        {
            var dialogue = (DialogueNode)manager.CreateNode(graph, NodeType.Dialog, new Vector2(x, 50f));
            dialogue.speaker = line.speaker;
            dialogue.DialogText = line.text;
            spine.output.CreateConnection(dialogue.input);
            spine = dialogue;
            x += 280f;
        }
        EditorUtility.SetDirty(graph);
        report.Add("Built the cutscene graph '" + id + "'.");
    }

    static void Reword(Scene scene, List<string> report)
    {
        int changed = 0;
        foreach (var graph in InScene<CutsceneGraph>(scene))
        {
            foreach (var node in graph.nodes.OfType<DialogueNode>())
                for (int i = 0; i < Rewrites.GetLength(0); i++)
                {
                    if (node.DialogText != Rewrites[i, 0]) continue;
                    node.DialogText = Rewrites[i, 1];
                    changed++;
                    break;
                }
            EditorUtility.SetDirty(graph);
        }
        report.Add("Reworded " + changed + " line(s) so the player isn't called 'him'.");
    }

    static void SetUpDirector(Scene scene, OrbsCutsceneStage stage, Transform simone, List<string> report)
    {
        var director = InScene<SimoneCinematics>(scene).FirstOrDefault();
        if (director == null)
        {
            var go = new GameObject("SimoneCinematics");
            SceneManager.MoveGameObjectToScene(go, scene);
            director = go.AddComponent<SimoneCinematics>();

            var exit = new GameObject("SimoneExit_MoveToDoorway").transform;
            exit.SetParent(go.transform, false);
            exit.position = simone.position + simone.forward * 2f;
            director.simoneExit = exit;
            report.Add("Added SimoneCinematics. Move 'SimoneExit_MoveToDoorway' to where she should walk.");
        }
        director.stage = stage;
        director.simone = simone;
        director.fallbackAvatar = AssetDatabase.LoadAllAssetsAtPath(RigPath).OfType<Avatar>().FirstOrDefault();
        EditorUtility.SetDirty(director);
    }

    static void SetUpTouches(Scene scene, CineClips clips, List<string> report)
    {
        if (clips.reachStandIn == null) return;
        int count = 0;
        foreach (var talk in InScene<TalkAuthoring>(scene).Where(t => t.id != null && t.id.StartsWith("orb_")))
        {
            if (talk.GetComponent<InteractionAnimation>() != null) continue;
            var anim = talk.gameObject.AddComponent<InteractionAnimation>();
            anim.playerClip = clips.reachStandIn;
            anim.contactTime = 0.6f;
            anim.blendSeconds = 0.25f;
            count++;
        }
        report.Add("Orb touch points that now make the player reach out: " + count + " added.");
    }

    static List<T> InScene<T>(Scene scene) where T : Component
    {
        var found = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            found.AddRange(root.GetComponentsInChildren<T>(true));
        return found;
    }
}
