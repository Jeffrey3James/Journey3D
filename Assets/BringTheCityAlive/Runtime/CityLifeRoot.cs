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

  void Awake () { Ensure(); }
  void Start () { Ensure(); }

  GameEngine Ensure () {
    var e = EngineBootstrap.Engine;
    if (e == null || e == registered) return e;
    if (content == null) content = new CityContent(CityMatcher.Plan(cityName, JourneyToTheEndQuest.JourneyToTheCapital()));   // same as the builder
    content.Register(e);
    registered = e;
    return e;
  }

  void Update () {
    var e = Ensure();
    if (e == null) return;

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
