using System.Collections.Generic;
using CityLife;
using GameCore;
using GameUnity;
using Quests;
using UnityEngine;

/// <summary>
/// Sits on a built city. At play time it registers the city's conversations (rebuilt from the city name, so nothing is
/// stored in the scene), hides things that are used up, pays side quests and draws the small side quest tracker.
/// </summary>
[DefaultExecutionOrder(-500)]   // after EngineBootstrap creates the engine, before anything is registered against it
public sealed class CityLifeRoot : MonoBehaviour {
  [System.Serializable]
  public struct Hidden { public GameObject target; public string flag; }

  public string cityName;
  public string missionId;                 // first story step for this city, for "Skip to this city's story"
  public float trackerRange = 70f;
  public List<Hidden> hideWhenFlag = new List<Hidden>();

  CityContent content;
  GameEngine registered;

  void Awake () { HideSpareChristian(); Ensure(); }

  // Ids must be unique, and only the first object with one gets a Talk prompt. The tower talk is staged in
  // Hrafnsby, so switch off the leftover Christian in any other city before the scene's people are registered.
  void HideSpareChristian () {
    if (name == "CityLife_hrafsnby_village") return;
    foreach (var t in GetComponentsInChildren<CityTalkAuthoring>(true))
      if (t.id == "christian") t.gameObject.SetActive(false);
  }
  void Start () { Ensure(); }

  GameEngine Ensure () {
    var e = EngineBootstrap.Engine;
    if (e == null || e == registered) return e;
    if (content == null) content = new CityContent(CityMatcher.Plan(cityName, JourneyToTheEndQuest.JourneyToTheCapital()));   // same as the builder
    content.Register(e);
    AddTowerFights();
    registered = e;
    return e;
  }

  bool towersAdded;

  // The built city has the tower puzzles but not every officer fight. Add the missing ones beside each tower's entry.
  // A city rebuilt with its own officers keeps those, so nothing spawns twice.
  void AddTowerFights () {
    if (towersAdded) return;
    towersAdded = true;

    var enemies = GetComponentsInChildren<EnemyController3D>(true);
    var talks = GetComponentsInChildren<CityTalkAuthoring>(true);

    for (int i = 0; i < 4; i++) {
      string key = GameModel.SkojoldborgModel.EnemyKeys.Squad(i);
      if (System.Array.Exists(enemies, x => x.key == key)) continue;

      string propId = "_prop_tower_" + (i + 1) + "_in";
      var entry = System.Array.Find(talks, t => t.id.EndsWith(propId));
      if (entry == null) continue;   // not the city with the towers

      var gate = new GameObject("While tower " + (i + 1) + " officers");
      gate.transform.SetParent(transform, false);
      // A few steps from the entry, toward the middle of the city.
      var at = entry.transform.position;
      var middle = new Vector3(transform.position.x, at.y, transform.position.z);
      gate.transform.position = Vector3.MoveTowards(at, middle, 4f);

      var fight = new GameObject("Tower " + (i + 1) + " officers");
      fight.SetActive(false);
      fight.transform.SetParent(gate.transform, false);
      fight.AddComponent<TowerSquadFight>().tower = i;

      var sleeper = gate.AddComponent<ActivateWhileStep>();
      sleeper.stepId = GameModel.SkojoldborgModel.Steps.TowerElites[i].Value;
      sleeper.target = fight;
    }
  }

  bool libraryAdded;

  // The city builder's stand-in for the library is three crate stacks. Swap them for the real puzzles.
  // Only Hrafnsby has these crates, so every other city is left alone.
  void AddLibraryPuzzles () {
    if (libraryAdded) return;
    libraryAdded = true;

    var crates = System.Array.FindAll(GetComponentsInChildren<CityTalkAuthoring>(true),
      t => t.id.StartsWith("city_hrafsnby_village_cache_"));
    if (crates.Length == 0) return;
    foreach (var c in crates) c.gameObject.SetActive(false);

    var gate = new GameObject("While library puzzles");
    gate.transform.SetParent(transform, false);
    var puzzles = new GameObject("Library puzzles");
    puzzles.SetActive(false);
    puzzles.transform.SetParent(gate.transform, false);

    var kinds = new[] { ReachPuzzle.Books, ReachPuzzle.Stacks, ReachPuzzle.Lamps };
    var taken = new List<Vector3>();
    for (int i = 0; i < kinds.Length; i++) {
      var go = new GameObject(kinds[i].ToString());
      go.transform.SetParent(puzzles.transform, false);
      go.transform.SetPositionAndRotation(ClearSpot(crates[i % crates.Length].transform.position, taken), Quaternion.identity);
      taken.Add(go.transform.position);
      var puzzle = go.AddComponent<SkojoldborgPuzzle>();
      puzzle.kind = kinds[i];
      puzzle.eventKey = "library";
    }

    var sleeper = gate.AddComponent<ActivateWhileStep>();
    sleeper.stepId = GameModel.SkojoldborgModel.Steps.LibraryPuzzles.Value;
    sleeper.target = puzzles;
  }

  // The nearest open patch to a crate that a whole puzzle fits in. Falls back to the crate's own spot.
  static Vector3 ClearSpot (Vector3 from, List<Vector3> taken) {
    for (float radius = 0f; radius <= 30f; radius += 3f)
      for (int step = 0; step < 16; step++) {
        var at = from + Quaternion.Euler(0f, step * 22.5f, 0f) * Vector3.forward * radius;
        if (taken.Exists(t => Vector3.Distance(t, at) < 13f)) continue;
        // The box starts above the ground and covers the plates, bookcases and door.
        var hits = Physics.OverlapBox(at + new Vector3(0f, 1.6f, 1f), new Vector3(6f, 1f, 5f), Quaternion.identity,
          Physics.AllLayers, QueryTriggerInteraction.Ignore);
        if (System.Array.TrueForAll(hits, h => h.GetComponentInParent<Animator>() != null || h.GetComponentInParent<CharacterController>() != null))
          return at;
      }
    Debug.LogWarning("[Library] No clear space near " + from + "; the puzzle is on the crate's spot.");
    return from;
  }

  void Update () {
    var e = Ensure();
    if (e == null) return;
    AddLibraryPuzzles();

    foreach (var h in hideWhenFlag)
      if (h.target != null && h.target.activeSelf && e.Facts.HasFlag(new GameModel.Flag(h.flag))) h.target.SetActive(false);

    foreach (var q in content.SideQuests) {
      if (!e.Facts.HasFlag(q.Done) || e.Facts.HasFlag(q.Paid)) continue;
      e.Facts.SetFlag(q.Paid);
      e.Inventory.AddGold(q.Gold);
      e.ShowToast(q.Title + " done. " + q.Gold + " gold.");
    }
  }

  void OnGUI () {
    var e = registered;
    if (e == null || e.UiBlocking || e.Conversation.Active) return;
    var player = EngineBootstrap.Instance != null ? EngineBootstrap.Instance.player : null;
    if (player == null || Vector3.Distance(player.position, transform.position) > trackerRange) return;

    float y = Screen.height * 0.35f;
    foreach (var q in content.SideQuests) {
      if (!e.Facts.HasFlag(q.On) || e.Facts.HasFlag(q.Done)) continue;
      GUI.Box(new Rect(Screen.width - 330, y, 320, 44), q.Title + "\n" + q.Objective(e.Facts));
      y += 50f;
    }
  }

  [ContextMenu("Skip to this city's story (Play mode)")]
  public void SkipToStory () {
    var e = EngineBootstrap.Engine;
    if (e == null) { Debug.LogWarning("Enter Play mode from Bootstrap first."); return; }
    if (string.IsNullOrEmpty(missionId)) { Debug.Log(cityName + " has no story mission."); return; }
    var mission = e.Quests.Get(missionId);
    if (mission == null) return;
    var first = mission;
    while (!first.IsLeaf) first = first.Children[0];
    e.SkipTo(first.Id);
  }
}
