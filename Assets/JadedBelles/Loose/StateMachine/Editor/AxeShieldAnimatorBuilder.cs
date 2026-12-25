using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds the controller for the axe and shield enemy. CombatPuppet drives it, so no extra component is needed.
/// Safe to run again; it rebuilds the same asset.
/// </summary>
public static class AxeShieldAnimatorBuilder
{
    private const string Folder = "Assets/Animations/Enemies";
    private const string Output = Folder + "/AxeShieldEnemy.controller";
    private const string Clips = "Assets/Brutal_axe_shieldSet/Animation/Humanoid/";

    [MenuItem("Tools/Journey3D/Build Axe Shield Enemy Animator")]
    public static void Build()
    {
        // Load every clip first, so a missing folder fails before anything is changed.
        var idle = Clip("idle", true);
        var walk = Clip("move_walk_front", true);
        var run = Clip("move_run_front", true);
        var swings = new[] { Clip("combo01_1", false), Clip("combo01_2", false), Clip("combo01_3", false) };
        var hit = Clip("hit_body_front", false);
        var dead = Clip("dead01", false);
        var guard = Clip("defense_loop", true);
        var guardWalk = Clip("move_defense_walk_front", true);
        var guardRun = Clip("move_defense_run_front", true);
        var stun = Clip("stun", true);

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Animations", "Enemies");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output)
                         ?? AnimatorController.CreateAnimatorControllerAtPath(Output);
        var machine = controller.layers[0].stateMachine;
        foreach (var t in machine.anyStateTransitions) machine.RemoveAnyStateTransition(t);
        foreach (var child in machine.states) machine.RemoveState(child.state);
        while (controller.parameters.Length > 0) controller.RemoveParameter(0);
        foreach (var old in AssetDatabase.LoadAllAssetsAtPath(Output).OfType<BlendTree>().ToArray())
            Object.DestroyImmediate(old, true);

        // The names CombatPuppet looks for.
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("ComboIndex", AnimatorControllerParameterType.Int);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Blocking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("GuardBroken", AnimatorControllerParameterType.Trigger);

        var move = machine.AddState("Move");
        move.motion = SpeedTree(controller, "Move", idle, walk, run);
        machine.defaultState = move;
        var block = machine.AddState("Block");
        block.motion = SpeedTree(controller, "Block", guard, guardWalk, guardRun);
        When(move, block, AnimatorConditionMode.If, "Blocking");
        When(block, move, AnimatorConditionMode.IfNot, "Blocking");

        var broken = machine.AddState("GuardBroken");
        broken.motion = stun;
        var toBroken = Any(machine, broken);
        toBroken.AddCondition(AnimatorConditionMode.If, 0f, "GuardBroken");
        var recover = broken.AddTransition(move);   // after 1.5 s, ShieldGuard.BreakSeconds
        recover.hasExitTime = true;
        recover.exitTime = 1.5f / stun.length;
        recover.duration = 0.1f;

        var death = machine.AddState("Death");
        death.motion = dead;
        var toDeath = Any(machine, death);
        toDeath.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
        death.AddTransition(move).AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");   // pooled enemies respawn

        for (int i = 0; i < swings.Length; i++)
        {
            var attack = machine.AddState("Attack" + (i + 1));
            attack.motion = swings[i];
            attack.tag = "Attack";
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;
            var start = Any(machine, attack);
            start.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            start.AddCondition(AnimatorConditionMode.Equals, i, "ComboIndex");
            Back(attack, move, 0.92f);
        }

        var hurt = machine.AddState("Hurt");
        hurt.motion = hit;
        When(move, hurt, AnimatorConditionMode.If, "Hurt");
        When(block, hurt, AnimatorConditionMode.If, "Hurt");   // hit from the side or behind
        Back(hurt, move, 0.85f);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Built " + Output, controller);
    }

    private static BlendTree SpeedTree(AnimatorController controller, string name,
                                       AnimationClip still, AnimationClip walk, AnimationClip run)
    {
        var tree = new BlendTree
        {
            name = name, blendParameter = "Speed", useAutomaticThresholds = false,
            hideFlags = HideFlags.HideInHierarchy
        };
        AssetDatabase.AddObjectToAsset(tree, controller);
        tree.AddChild(still, 0f);
        tree.AddChild(walk, 1.2f);   // BrainHost's default walk and run speeds
        tree.AddChild(run, 2.5f);
        return tree;
    }

    private static void When(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.08f;
        t.AddCondition(mode, 0f, parameter);
    }

    private static AnimatorStateTransition Any(AnimatorStateMachine machine, AnimatorState to)
    {
        var t = machine.AddAnyStateTransition(to);
        t.hasExitTime = false;
        t.duration = 0.08f;
        t.canTransitionToSelf = false;
        return t;
    }

    private static void Back(AnimatorState from, AnimatorState to, float exitTime)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.duration = 0.1f;
    }

    private static AnimationClip Clip(string name, bool loop)
    {
        string path = Clips + name + ".fbx";
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new System.InvalidOperationException("Missing " + path);
        if (loop)
        {
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            if (clips.Any(c => !c.loopTime))
            {
                foreach (var c in clips) c.loopTime = true;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                            .First(c => !c.name.StartsWith("__preview__"));
    }
}
