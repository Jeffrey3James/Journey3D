using System.Collections.Generic;
using System.Linq;
using FC_CutsceneSystem;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Journey To The End > Add Ambush Action
/// Adds movement and fighting to the bandit_ambush cutscene that Set Up Ambush Cutscene made: an AmbushStage on
/// BanditAmbush, and one Trigger Event node per line. Your dialogue and cameras are left alone. Safe to run again.
/// </summary>
public static class AmbushActionSetup {
  const string ScenePath = "Assets/Scenes/OpenWorld.unity";
  const string Fight = "Assets/Animations/SwordAttack/Polygon/";
  const string Weapons = "Assets/PolygonDarkFantasy/Prefabs/Weapons/";
  static List<string> missing;

  // [MenuItem("Tools/Journey To The End/Add Ambush Action")]
  public static void Run () {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    missing = new List<string>();

    var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
    var root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "BanditAmbush");
    var cast = root != null ? root.transform.Find("Cast") : null;
    var graph = all.Select(t => t.GetComponent<CutsceneGraph>()).FirstOrDefault(g => g != null && g.graphName == "bandit_ambush");
    var manager = all.Select(t => t.GetComponent<CutsceneEditorManager>()).FirstOrDefault(m => m != null);
    if (cast == null || cast.childCount < 3 || graph == null || manager == null) {
      Debug.LogError("Add Ambush Action: run Set Up Ambush Cutscene first (needs BanditAmbush with three bandits, the bandit_ambush graph and its editor). Nothing changed.");
      return;
    }

    var stage = root.GetComponent<AmbushStage>();
    if (stage == null) stage = root.AddComponent<AmbushStage>();
    var bandits = cast.Cast<Transform>().ToList();
    var rear = bandits.OrderBy(t => t.localPosition.z).First();
    var front = bandits.Where(t => t != rear).OrderBy(t => Mathf.Abs(t.localPosition.x)).ToList();
    stage.cast = cast.gameObject;
    stage.lead = front[0];
    stage.second = front[1];
    stage.rear = rear;

    stage.idle = Idle();
    stage.walk = Clip("Assets/Animations/Locomotion/Polygon/Masculine/Locomotion/Walk/A_Walk_FwdStrafeF_Masc.fbx");
    stage.leadSwing = Clip(Fight + "Attack/LightCombo01/A_Attack_LightCombo01A_Sword.fbx");
    stage.secondSwing = Clip(Fight + "Attack/LightCombo01/A_Attack_LightCombo01B_Sword.fbx");
    stage.playerSwing = Clip(Fight + "Attack/HeavyCombo01/A_Attack_HeavyCombo01A_Sword.fbx");
    stage.finalSwing = Clip(Fight + "Attack/HeavyStab01/A_Attack_HeavyStab01_Sword.fbx");
    stage.hitFront = Clip(Fight + "Hit/HitReact/A_Hit_F_React_Sword.fbx");
    stage.hitSide = Clip(Fight + "Hit/HitReact/A_Hit_R_React_Sword.fbx");
    stage.hitBack = Clip(Fight + "Hit/HitReact/A_Hit_B_React_Sword.fbx");
    stage.fall = Clip(Fight + "Death/A_Death_B_01_Sword.fbx");

    stage.leadWeapon = Weapon("SM_Wep_Cleaver_01");
    stage.secondWeapon = Weapon("SM_Wep_Mace_01");
    stage.rearWeapon = Weapon("SM_Wep_Hammer_01");
    stage.playerWeapon = Weapon("SM_Wep_Axe_01");
    EditorUtility.SetDirty(stage);

    AddBeats(manager, graph, stage, cast.gameObject);

    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    if (missing.Count > 0) Debug.LogWarning("Add Ambush Action: not found: " + string.Join(", ", missing));
    Debug.Log("Ambush action added and OpenWorld saved.");
  }

  static void AddBeats (CutsceneEditorManager manager, CutsceneGraph graph, AmbushStage stage, GameObject cast) {
    // Walk the dialogue chain. Side nodes for a line hang off the node before it.
    var lines = new List<(NodeBase parent, DialogueNode line)>();
    NodeBase at = graph.nodes.First(n => n.nodeType == NodeType.Start);
    while (at != null && lines.Count < 100) {
      var next = Children(at).OfType<DialogueNode>().FirstOrDefault();
      if (next != null) lines.Add((at, next));
      at = next;
    }
    if (lines.Count == 0) { missing.Add("dialogue lines in the bandit_ambush graph"); return; }

    // The last line used to hide the bandits; they are busy now, and the stage hides them at the end.
    foreach (var trigger in Children(lines[lines.Count - 1].parent).OfType<TriggerEventNode>())
      for (int i = trigger.Event.GetPersistentEventCount() - 1; i >= 0; i--)
        if (trigger.Event.GetPersistentTarget(i) == cast) UnityEventTools.RemovePersistentListener(trigger.Event, i);

    bool already = graph.nodes.OfType<TriggerEventNode>().Any(t =>
      Enumerable.Range(0, t.Event.GetPersistentEventCount()).Any(i => t.Event.GetPersistentTarget(i) == stage));
    if (!already) {
      for (int i = 0; i < lines.Count; i++) {
        int beat = i == lines.Count - 1 ? 5 : Mathf.Min(i, 4);   // the last line is always the knockout
        var trigger = (TriggerEventNode)manager.CreateNode(graph, NodeType.TriggerEvent, new Vector2(300f + i * 280f, 500f));
        UnityEventTools.AddIntPersistentListener(trigger.Event, stage.Beat, beat);
        lines[i].parent.output.CreateConnection(trigger.input);
      }
    }
    EditorUtility.SetDirty(graph);
  }

  static List<NodeBase> Children (NodeBase node) {
    return node.output.connections.Select(c => c.Port.Node).Where(n => n != null).ToList();
  }

  static AnimationClip Clip (string path) {
    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
    if (clip == null) missing.Add(path);
    return clip;
  }

  static AnimationClip Idle () {
    const string name = "A_POLY_IDL_Base_Masc";
    var path = AssetDatabase.FindAssets(name + " t:Model").Select(AssetDatabase.GUIDToAssetPath)
      .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
    if (path == null) { missing.Add(name); return null; }
    return Clip(path);
  }

  static GameObject Weapon (string name) {
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Weapons + name + ".prefab");
    if (prefab == null) missing.Add(name);
    return prefab;
  }
}
