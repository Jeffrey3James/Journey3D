using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Builds Animator Controllers from the Synty clips. The characters are Humanoid and the Synty walk clips import as
/// Generic, so any clip that is not Humanoid and looping is copied into Generated/ and the copy is changed. Originals
/// are left alone.
/// </summary>
static class CityAnimations {
  const string Folder = "Assets/BringTheCityAlive/Generated";
  const string Idles = "Assets/Synty/AnimationIdles/Animations/Polygon/";
  const string Loco = "Assets/Animations/Locomotion/Polygon/";

  public static readonly List<string> Problems = new List<string>();

  public static RuntimeAnimatorController Controller (CityLife.Behaviour behaviour, bool female, int variant) {
    string sex = female ? "Feminine" : "Masculine", s = female ? "Femn" : "Masc";
    string idle;
    switch (behaviour) {
      case CityLife.Behaviour.Lean: idle = "Lean/Stances/Base/A_POLY_IDL_Lean_B_Base_Loop_"; break;
      case CityLife.Behaviour.Drink: idle = "Drink/Stances/A_POLY_IDL_Drink_Hold_Loop_"; break;
      case CityLife.Behaviour.Eat: idle = "Eat/Stances/A_POLY_IDL_Eat_Hold_Loop_"; break;
      case CityLife.Behaviour.Grumpy: idle = "ArmsFolded/Stances/A_POLY_IDL_ArmsFolded_Grumpy_Loop_"; break;
      default: idle = "Base/Stances/A_POLY_IDL_Base_"; break;
    }
    var fidgets = new[] { "Look/Actions/A_POLY_IDL_Look_L_", "Look/Actions/A_POLY_IDL_Look_R_", "Stretch/Actions/A_POLY_IDL_Stretch_Arms_", "Inspect/Actions/A_POLY_IDL_Inspect_Hands_" };
    int f = variant % fidgets.Length;
    bool plain = behaviour != CityLife.Behaviour.Lean && behaviour != CityLife.Behaviour.Drink && behaviour != CityLife.Behaviour.Eat;

    string path = Folder + "/City_" + s + "_" + behaviour + "_" + f + ".controller";
    var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
    if (existing != null) return existing;

    var idleClip = Clip(Idles + sex + "/" + idle + s + ".fbx", true);
    var walkClip = Clip(Loco + sex + "/Locomotion/Walk/A_Walk_F_" + s + ".fbx", true);
    if (idleClip == null || walkClip == null) return null;

    Directory.CreateDirectory(Folder);
    var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
    controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
    controller.AddParameter("Fidget", AnimatorControllerParameterType.Trigger);
    var machine = controller.layers[0].stateMachine;
    var still = machine.AddState("Idle"); still.motion = idleClip;
    var walk = machine.AddState("Walk"); walk.motion = walkClip;
    machine.defaultState = still;
    Link(still, walk, "Speed", AnimatorConditionMode.Greater, 0.15f);
    Link(walk, still, "Speed", AnimatorConditionMode.Less, 0.1f);

    // A one-off action now and then, only for people standing normally.
    var action = plain ? Clip(Idles + sex + "/" + fidgets[f] + s + ".fbx", false) : null;
    if (action != null) {
      var fidget = machine.AddState("Fidget"); fidget.motion = action;
      Link(still, fidget, "Fidget", AnimatorConditionMode.If, 0f);
      var back = fidget.AddTransition(still);
      back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.25f;
      Link(fidget, walk, "Speed", AnimatorConditionMode.Greater, 0.15f);
    }
    return controller;
  }

  static void Link (AnimatorState from, AnimatorState to, string parameter, AnimatorConditionMode mode, float value) {
    var t = from.AddTransition(to);
    t.hasExitTime = false;
    t.duration = 0.2f;
    t.AddCondition(mode, value, parameter);
  }

  static AnimationClip Clip (string path, bool loop) {
    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
    if (importer == null) { Problems.Add("Missing clip " + path); return null; }
    bool looping = importer.clipAnimations.Length > 0 && importer.clipAnimations[0].loopTime;
    if (importer.animationType != ModelImporterAnimationType.Human || (loop && !looping)) {
      string copy = Folder + "/" + Path.GetFileName(path);
      if (AssetImporter.GetAtPath(copy) == null) {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        AssetDatabase.CopyAsset(path, copy);
      }
      var mine = (ModelImporter)AssetImporter.GetAtPath(copy);
      mine.animationType = ModelImporterAnimationType.Human;
      mine.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
      var clips = mine.clipAnimations.Length > 0 ? mine.clipAnimations : mine.defaultClipAnimations;
      foreach (var c in clips) { c.loopTime = loop; c.lockRootRotation = true; c.lockRootHeightY = true; c.keepOriginalPositionY = true; }
      mine.clipAnimations = clips;
      mine.SaveAndReimport();
      path = copy;
    }
    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    if (clip == null || !clip.humanMotion) { Problems.Add("Clip is not usable on a humanoid: " + path); return null; }
    return clip;
  }
}
