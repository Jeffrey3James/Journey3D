using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds the Animator Controller that SwordAnimationDriver plays: one state per clip and no transitions.
/// Uses the Polygon masculine clips. Safe to run again; it rebuilds the same asset.
/// </summary>
public static class SwordAnimatorBuilder
{
    private const string Output = "Assets/Animations/SwordPlayer.controller";
    private const string Sword = "Assets/Animations/SwordAttack/Polygon/";
    private const string Move = "Assets/Animations/Locomotion/Polygon/Masculine/";
    // The swing set. HeavyCombo01 is the wider chop for the axe; "LightCombo01" is the old sword set.
    private const string Combo = "HeavyCombo01";
    private const float SwingSeconds = 0.45f;  // every swing clip is sped up or slowed down to last this long
    private const float ReturnSpeed = 1.6f;    // recovery back to idle
    private const float RollSeconds = 0.4f;   // PlayerCore3D.RollDuration

    [MenuItem("Tools/Journey3D/Build Sword Animator")]
    public static void Build()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(Output);
        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states) machine.RemoveState(child.state);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);

        // PlayerController3D and CombatPuppet set these. With them present, CombatPuppet leaves the pose to the clips.
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });

        Add(machine, "Idle", Sword + "Idle/Base/A_Idle_Base_Sword.fbx", true);
        Add(machine, "Run", Move + "Locomotion/Run/A_Run_F_Masc.fbx", true);
        Add(machine, "Sprint", Move + "Locomotion/Sprint/A_Sprint_F_Masc.fbx", true);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "MoveRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });

        // Locked-on movement: one looping state per direction. The body stays facing the target.
        foreach (var gait in new[] { "Walk", "Run" })
            foreach (var (suffix, clipName) in new[] { ("F", "FwdStrafeF"), ("B", "BckStrafeB"), ("L", "FwdStrafeL"), ("R", "FwdStrafeR") })
            {
                var strafe = Add(machine, gait + suffix, $"{Move}Locomotion/{gait}/A_{gait}_{clipName}_Masc.fbx", true);
                strafe.speedParameter = "MoveRate";
                strafe.speedParameterActive = true;
            }

        Add(machine, "Jump", Move + "InAir/A_Jump_Idle_Masc.fbx", false);
        Add(machine, "Fall", Move + "InAir/A_InAir_FallShort_Masc.fbx", true);

        foreach (var step in new[] { "A", "B", "C" })
        {
            var clips = Sword + "Attack/" + Combo + "/A_Attack_" + Combo + step;
            var attack = Add(machine, "Attack" + step, clips + "_Sword.fbx", false);
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;
            attack.speed = ((AnimationClip)attack.motion).length / SwingSeconds;
            Add(machine, "Attack" + step + "Return", clips + "_ReturnToIdle_Sword.fbx", false).speed = ReturnSpeed;
        }

        var roll = Add(machine, "Roll", Sword + "Dodge/A_DodgeRoll_F_Sword.fbx", false);
        roll.speed = ((AnimationClip)roll.motion).length / RollSeconds;   // fit the clip into the roll
        // "Roll" is the forward roll; these are the other three directions.
        foreach (var dir in new[] { "B", "L", "R" })
        {
            var sideRoll = Add(machine, "Roll" + dir, $"{Sword}Dodge/A_DodgeRoll_{dir}_Sword.fbx", false);
            sideRoll.speed = ((AnimationClip)sideRoll.motion).length / RollSeconds;
        }

        Add(machine, "Hurt", Sword + "Hit/HitReact/A_Hit_F_React_Sword.fbx", false);
        Add(machine, "Death", Sword + "Death/A_Death_F_01_Sword.fbx", false);

        machine.defaultState = machine.states.First(s => s.state.name == "Idle").state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Built " + Output, controller);
    }

    private static AnimatorState Add(AnimatorStateMachine machine, string name, string path, bool loop)
    {
        MakeHumanoid(path);   // many Synty clips import as Generic, which cannot retarget onto the character
        if (loop) MakeLoop(path);
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) throw new System.InvalidOperationException("No animation clip at " + path);
        var state = machine.AddState(name);
        state.motion = clip;
        return state;
    }

    private static void MakeHumanoid(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null || importer.animationType == ModelImporterAnimationType.Human) return;
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
    }

    private static void MakeLoop(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
        if (clips.All(c => c.loopTime)) return;
        foreach (var c in clips) c.loopTime = true;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }
}
