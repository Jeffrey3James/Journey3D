using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds the Animator Controller that SwordAnimationDriver plays: a copy of Synty's controller with our fight states added.
/// Uses the Polygon masculine clips. Safe to run again; it rebuilds the same asset.
/// </summary>
public static class SwordAnimatorBuilder
{
    private const string Output = "Assets/Animations/SwordPlayer.controller";
    private const string Sword = "Assets/Animations/SwordAttack/Polygon/";
    private const string Move = "Assets/Animations/Locomotion/Polygon/Masculine/";
    // Synty's own controller. Its locomotion blend tree is copied from here, so their values are never retyped.
    private const string Synty = "Assets/Animations/Locomotion/Polygon/AC_Polygon_Masculine.controller";
    // The swing set. HeavyCombo01 is the wider chop for the axe; "LightCombo01" is the old sword set.
    private const string Combo = "HeavyCombo01";
    private const float SwingSeconds = 0.75f;  // every swing clip is sped up or slowed down to last this long
    private const float ReturnSpeed = 1.6f;    // recovery back to idle
    private const float RollSeconds = 0.4f;   // PlayerCore3D.RollDuration

    [MenuItem("Tools/Journey3D/Build Sword Animator")]
    public static void Build()
    {
        // Start from a fresh copy of Synty's controller. Only the contents are copied, so the .meta (and every
        // scene reference to our controller) stays the same.
        if (!System.IO.File.Exists(Output)) AnimatorController.CreateAnimatorControllerAtPath(Output);
        System.IO.File.Copy(Synty, Output, true);
        AssetDatabase.ImportAsset(Output, ImportAssetOptions.ForceUpdate);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Output);
        controller.name = "SwordPlayer";
        var machine = controller.layers[0].stateMachine;
        PrepareSyntyClips(controller);

        // PlayerController3D and CombatPuppet set these. With them present, CombatPuppet leaves the pose to the clips.
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });

        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "MoveRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f
        });
        var locomotion = FindState(machine, "LocomotionBlendTree");
        locomotion.speedParameter = "MoveRate";
        locomotion.speedParameterActive = true;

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

        // Synty Sword Combat user guide, "Adding a sword to existing Synty Base Locomotion Animations".
        const string idle = Sword + "Idle/Base/A_Idle_Base_Sword.fbx";
        MakeHumanoid(idle);
        MakeLoop(idle);
        var carry = AssetDatabase.LoadAllAssetsAtPath(idle).OfType<AnimationClip>()
                                 .First(c => !c.name.StartsWith("__preview__"));
        AddSwordLayer(controller, "SwordArm", carry,
                      AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.RightFingers, AvatarMaskBodyPart.RightHandIK);
        AddSwordLayer(controller, "SwordHand", carry,
                      AvatarMaskBodyPart.RightFingers, AvatarMaskBodyPart.RightHandIK);
        // Held block: the upper body plays the block loop while the legs keep walking.
        const string block = Sword + "Block/A_Block_Loop_Sword.fbx";
        MakeHumanoid(block);
        MakeLoop(block);
        AddSwordLayer(controller, "Guard", AssetDatabase.LoadAllAssetsAtPath(block).OfType<AnimationClip>()
                          .First(c => !c.name.StartsWith("__preview__")),
                      AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head,
                      AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.LeftHandIK,
                      AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.RightFingers, AvatarMaskBodyPart.RightHandIK);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Built " + Output, controller);
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string name)
    {
        foreach (var child in machine.states)
            if (child.state.name == name) return child.state;
        foreach (var sub in machine.stateMachines)
        {
            var found = FindState(sub.stateMachine, name);
            if (found != null) return found;
        }
        return null;
    }

    // Synty's clips must be Humanoid to retarget onto our character, with their height baked so feet stay down.
    private static void PrepareSyntyClips(AnimatorController controller)
    {
        foreach (var path in controller.animationClips.Select(AssetDatabase.GetAssetPath).Distinct().ToArray())
        {
            MakeHumanoid(path);
            BakeHeight(path);
            if (path.Contains("Idle") || path.Contains("/Walk/") || path.Contains("/Run/") || path.Contains("/Sprint/"))
                if (!path.Contains("Start") && !path.Contains("Stop") && !path.Contains("Land")) MakeLoop(path);
        }
    }

  private static void BakeHeight ( string path ) {
    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
    if(importer == null) return;
    var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
    foreach(var c in clips) {
      c.lockRootHeightY = true;        // Bake Into Pose
      c.keepOriginalPositionY = false;
      c.heightFromFeet = true;         // Based Upon: Feet
    }
    importer.clipAnimations = clips;
    importer.SaveAndReimport();
  }

  // An override layer limited to some body parts. SwordAnimationDriver sets its weight.
  private static void AddSwordLayer(AnimatorController controller, string name, AnimationClip clip,
                                      params AvatarMaskBodyPart[] parts)
    {
        var mask = new AvatarMask { name = "Mask_" + name, hideFlags = HideFlags.HideInHierarchy };
        for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            mask.SetHumanoidBodyPartActive(part, parts.Contains(part));
        AssetDatabase.AddObjectToAsset(mask, controller);

        var machine = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(machine, controller);
        machine.defaultState = machine.AddState("Carry");
        machine.defaultState.motion = clip;

        controller.AddLayer(new AnimatorControllerLayer
        {
            name = name, stateMachine = machine, avatarMask = mask,
            blendingMode = AnimatorLayerBlendingMode.Override, defaultWeight = 0f
        });
    }

    private static AnimatorState Add(AnimatorStateMachine machine, string name, string path, bool loop)
    {
        MakeHumanoid(path);   // many Synty clips import as Generic, which cannot retarget onto the character
        BakeHeight(path);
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
