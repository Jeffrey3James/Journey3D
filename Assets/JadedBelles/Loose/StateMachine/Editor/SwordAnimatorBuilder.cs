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
        Add(machine, "Jump", Move + "InAir/A_Jump_Idle_Masc.fbx", false);
        Add(machine, "Fall", Move + "InAir/A_InAir_FallShort_Masc.fbx", true);

        foreach (var step in new[] { "A", "B", "C" })
        {
            var clips = Sword + "Attack/LightCombo01/A_Attack_LightCombo01" + step;
            var attack = Add(machine, "Attack" + step, clips + "_Sword.fbx", false);
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;
            Add(machine, "Attack" + step + "Return", clips + "_ReturnToIdle_Sword.fbx", false);
        }

        var roll = Add(machine, "Roll", Sword + "Dodge/A_DodgeRoll_F_Sword.fbx", false);
        roll.speed = ((AnimationClip)roll.motion).length / RollSeconds;   // fit the clip into the roll
        Add(machine, "Hurt", Sword + "Hit/HitReact/A_Hit_F_React_Sword.fbx", false);
        Add(machine, "Death", Sword + "Death/A_Death_F_01_Sword.fbx", false);

        machine.defaultState = machine.states.First(s => s.state.name == "Idle").state;
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Built " + Output, controller);
    }

    private static AnimatorState Add(AnimatorStateMachine machine, string name, string path, bool loop)
    {
        if (loop) MakeLoop(path);
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null) throw new System.InvalidOperationException("No animation clip at " + path);
        var state = machine.AddState(name);
        state.motion = clip;
        return state;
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
