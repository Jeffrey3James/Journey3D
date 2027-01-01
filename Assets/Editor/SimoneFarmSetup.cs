using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameCore;
using GameCore.Ui;
using Interactions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey To The End > Set Up Simone's Farm
/// Edits the built ranch in place: the campfire becomes a cooking spit, the side table a milling table, the rock nook
/// a well, and the plants give wheat. Safe to run again. Build Simone's Ranch runs it too.
/// </summary>
public static class SimoneFarmSetup {
  const string ScenePath = "Assets/Scenes/SimoneProperty.unity";
  const string Props = "Assets/PolygonDarkFantasy/Prefabs/Props/";
  const string MaterialDir = "Assets/Journey3D/Ranch/Materials";
  static readonly Color Gold = new Color(1f, 0.78f, 0.25f);
  const float RegrowSeconds = 90f;

  // [MenuItem("Tools/Journey To The End/Set Up Simone's Farm")]
  public static void Run () {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
    var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    if (!Apply(scene)) return;
    EditorSceneManager.MarkSceneDirty(scene);
    EditorSceneManager.SaveScene(scene);
    AssetDatabase.SaveAssets();
    Debug.Log("Simone's Farm set up and saved.");
  }

  public static bool Apply (Scene scene) {
    var ranch = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "RanchLife");
    if (ranch == null) { Debug.LogError("Simone's Farm: no 'RanchLife' object. Run Build Simone's Ranch first."); return false; }
    Spit(ranch);
    MillTable(ranch);
    Well(ranch);
    Wheat(ranch.Find("Garden"), "WheatDrops", true);
    Wheat(ranch.Find("Scatter"), "WheatDrops", false);
    return true;
  }

  static void Spit (Transform ranch) {
    var yard = ranch.Find("Yard");
    if (yard == null || yard.Find("Cooking Spit") != null) return;
    var fire = yard.Find("SM_Prop_Campfire_Setup_01");
    if (fire == null) { Debug.LogWarning("Simone's Farm: campfire not found."); return; }

    // The fire and light already there stay; only the logs are swapped for the pit and rotisserie.
    var spit = Child(yard, "Cooking Spit", new Vector3(fire.position.x, ranch.position.y, fire.position.z));
    Spawn("SM_Prop_Fire_Pit_01", spit);
    Spawn("SM_Prop_Fire_Pit_01_Rotisserie_01", spit);
    Object.DestroyImmediate(fire.gameObject);
    Table(spit.gameObject, "simone_spit", "Cook", CraftStationDefaults.Spit, 2.4f);
  }

  static void MillTable (Transform ranch) {
    var table = ranch.Find("Yard/SM_Prop_Table_Small_01");
    if (table == null) { Debug.LogWarning("Simone's Farm: milling table not found."); return; }
    Table(table.gameObject, "simone_mill", "Mill", CraftStationDefaults.Workbench, 1.5f);
  }

  static void Table (GameObject go, string id, string prompt, string station, float range) {
    var open = go.GetComponent<OpenAuthoring>();
    if (open == null) open = go.AddComponent<OpenAuthoring>();
    open.id = id;
    open.kind = InteractableKind.Stove;
    open.panel = UiPanel.Craft;
    open.stationId = station;
    open.prompt = prompt;
    open.range = range;
    open.once = false;
    open.autoBrain = false;
  }

  // The ring of cliffs goes; the chest, book and lantern that were inside stay.
  static void Well (Transform ranch) {
    var nook = ranch.Find("Rock Nook");
    if (nook == null || nook.Find("Back Well") != null) return;
    var cliffs = nook.Cast<Transform>().Where(t => t.name.StartsWith("SM_Env_Rock_Cliff")).ToList();
    foreach (var c in cliffs) Object.DestroyImmediate(c.gameObject);

    var well = Child(nook, "Back Well", ranch.position + new Vector3(52f, 0f, 10f));
    Spawn("SM_Prop_Well_01", well);
    var source = well.gameObject.AddComponent<ReservoirAuthoring>();
    source.id = "simone_well";
    source.kind = InteractableKind.LiquidReservoir;
    source.prompt = "Draw water";
    source.liquidId = "water";
    source.range = 2.2f;
    source.autoBrain = false;
  }

  static void Wheat (Transform group, string lootTable, bool golden) {
    if (group == null) return;
    var golds = new Dictionary<Material, Material>();
    int n = 0;
    foreach (var plant in group.Cast<Transform>().Where(t => t.name.StartsWith("SM_Env_Plant_")).ToList()) {
      var h = plant.GetComponent<HarvestAuthoring>();
      if (h == null) h = plant.gameObject.AddComponent<HarvestAuthoring>();
      if (golden) Gild(plant, golds);
      h.id = "simone_wheat_" + group.name.ToLowerInvariant() + "_" + n++;
      h.kind = InteractableKind.Plant;
      h.prompt = "Harvest wheat";
      h.range = 1.4f;
      h.once = true;
      h.autoBrain = false;
      h.lootTable = lootTable;
      h.regrowSeconds = RegrowSeconds;
      // Static batching would keep drawing a harvested plant.
      foreach (var t in plant.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
    }
  }

  // There is no wheat model in the packs: stand the grass taller and tint a copy of its material.
  static void Gild (Transform plant, Dictionary<Material, Material> golds) {
    var renderers = plant.GetComponentsInChildren<Renderer>(true);
    if (renderers.Any(r => r.sharedMaterials.Any(m => m != null && m.name.StartsWith("Wheat_")))) return;   // already done
    plant.localScale = Vector3.Scale(plant.localScale, new Vector3(1f, 1.6f, 1f));
    foreach (var r in renderers)
      r.sharedMaterials = r.sharedMaterials.Select(m => Golden(m, golds)).ToArray();
  }

  static Material Golden (Material source, Dictionary<Material, Material> golds) {
    if (source == null || source.name.StartsWith("Wheat_")) return source;
    if (golds.TryGetValue(source, out var gold)) return gold;
    Directory.CreateDirectory(MaterialDir);
    AssetDatabase.Refresh();
    var path = MaterialDir + "/Wheat_" + source.name + ".mat";
    gold = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (gold == null) {
      gold = new Material(source) { name = "Wheat_" + source.name };
      foreach (var property in new[] { "_BaseColor", "_Color", "_Color_Tint" })
        if (gold.HasProperty(property)) gold.SetColor(property, Gold);
      AssetDatabase.CreateAsset(gold, path);
    }
    golds[source] = gold;
    return gold;
  }

  static Transform Child (Transform parent, string name, Vector3 at) {
    var t = new GameObject(name).transform;
    t.SetParent(parent, false);
    t.position = at;
    return t;
  }

  static void Spawn (string prefab, Transform parent) {
    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Props + prefab + ".prefab");
    if (asset == null) { Debug.LogError("Simone's Farm: not found: " + prefab); return; }
    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
    go.transform.localPosition = Vector3.zero;
  }
}
