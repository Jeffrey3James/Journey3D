using GameUnity;
using GameCore;
using UnityEngine;

/// <summary>
/// Simone, Carter and Carson each have a cutscene actor and a gameplay character built from the same prefab.
/// This keeps one of each on screen: the actors only while their cutscene plays, the stand-ins the rest of the time.
/// Only renderers are switched, so positions and animators stay as the cutscene stage expects.
/// </summary>
public sealed class RanchCast : MonoBehaviour {
  public string cutsceneId = "orb_reveal";
  public GameObject[] actors = new GameObject[0];
  public GameObject[] standIns = new GameObject[0];

  GameEngine engine;

  void Start () { Show(false); }

  void Update () {
    if (engine != null) return;
    engine = EngineBootstrap.Engine;
    if (engine == null) return;
    engine.CutsceneRequested += Began;
    engine.CutsceneEnded += Ended;
  }

  void OnDestroy () {
    if (engine == null) return;
    engine.CutsceneRequested -= Began;
    engine.CutsceneEnded -= Ended;
  }

  void Began (string id) { if (id == cutsceneId) Show(true); }
  void Ended (string id, bool skipped) { if (id == cutsceneId) Show(false); }

  void Show (bool playing) {
    Set(actors, playing);
    Set(standIns, !playing);
  }

  static void Set (GameObject[] list, bool on) {
    foreach (var go in list)
      if (go != null)
        foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
  }
}
