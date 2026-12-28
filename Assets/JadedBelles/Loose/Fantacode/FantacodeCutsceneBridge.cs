using System;
using System.Collections;
using System.Collections.Generic;
using FC_CutsceneSystem;
using GameCore;
using GameModel;
using GameUnity;
using Quests;
using UnityEngine;

/// <summary>
/// Plays Fantacode Studios cutscenes for the engine, in place of EngineCutsceneBridge (use one per scene).
///
///   gameplay -> engine.PlayCutscene("intro") -> this starts the CutscenePlayer "intro" -> engine.CutsceneFinished
///
/// Lives outside the JadedBelles asmdefs because the Fantacode scripts compile into Assembly-CSharp.
/// </summary>
public sealed class FantacodeCutsceneBridge : MonoBehaviour, ICutsceneLibrary {
  [Serializable]
  public sealed class Entry {
    [Tooltip("The id gameplay uses, e.g. \"intro\".")]
    public string id;
    public CutscenePlayer cutscene;
  }

  [Serializable]
  public sealed class QuestTrigger {
    [Tooltip("The quest step's id, as text: Unity can't store a QuestId, so the Inspector holds the text and Hook turns it into a QuestId.")]
    public string questNodeId;
    public NodeState when = NodeState.Completed;
    public string cutsceneId;
    public bool onlyOnce = true;
  }

  [Header("Library (optional: a graph whose name equals the id is found on its own)")]
  [SerializeField] List<Entry> library = new List<Entry>();

  [Header("Quest triggers (optional)")]
  [SerializeField] List<QuestTrigger> questTriggers = new List<QuestTrigger>();

  [Header("Camera blend")]
  [Tooltip("Seconds the camera takes to glide from the cutscene's last shot back to the player's follow camera.")]
  [SerializeField, Min(0f)] float blendOutSeconds = 1f;

  // A cutscene whose branches all fail their conditions stops without raising an end event.
  const float StallSeconds = 1f;

  // Every scene that has its own bridge (Journey3D, SimoneProperty) can be loaded at the same moment during a scene change.
  static readonly List<FantacodeCutsceneBridge> all = new List<FantacodeCutsceneBridge>();

  GameEngine engine;
  CutsceneManager manager;
  CutscenePlayer player;
  CutsceneGraph graph;
  string playing;
  float stalled;
  Coroutine blend;
  bool blending;   // true while the camera glides to the opening shot, before the graph has started

  // What to put back afterwards.
  readonly List<Camera> cameras = new List<Camera>();
  Behaviour follow;
  bool canvasWasActive, menuWasOpen;
  CursorLockMode cursorWas;

  public bool Has ( string id ) { return Find(id) != null; }

  /// <summary>Ends this cutscene early, if this bridge is the one playing it.</summary>
  public bool Skip ( string id ) {
    if(playing == null || playing != id) return false;
    Halt();
    Finish(true);
    return true;
  }

  void OnEnable () { all.Add(this); }
  void OnDisable () { all.Remove(this); }

  void Start () {
    if(FindAnyObjectByType<EngineCutsceneBridge>() != null) {
      Debug.LogError("Both EngineCutsceneBridge and FantacodeCutsceneBridge are in the scene. Keep one; this one is switching off.", this);
      enabled = false;
    }
  }

  void Update () {
    var latest = EngineBootstrap.Engine;
    if(latest != engine) {
      Abort();
      Unhook();
      if(latest != null) Hook(latest);
    }
    if(playing == null) return;

    if(!engine.CutsceneActive) { Abort(); return; }   // a save was loaded under us
    if(blending) return;                               // the graph hasn't started yet

    stalled = AnyNodeWorking() ? 0f : stalled + Time.unscaledDeltaTime;
    if(!graph.IsExecuting) Finish(false);
    else if(stalled > StallSeconds) {
      Debug.LogWarning("Cutscene '" + playing + "' has nothing left to run but never ended (check its conditions). Ending it.", player);
      Halt();
      Finish(false);
    }
  }

  void OnDestroy () {
    Abort();
    Unhook();
  }

  void Hook ( GameEngine e ) {
    engine = e;
    e.CutsceneRequested += OnRequested;
    foreach(var t in questTriggers) {
      if(string.IsNullOrEmpty(t.questNodeId) || string.IsNullOrEmpty(t.cutsceneId)) continue;
      var step = new QuestId(t.questNodeId);   // the one place the Inspector's text becomes a QuestId
      if(e.Quests.Get(step) == null)
        Debug.LogError("FantacodeCutsceneBridge: there is no quest node '" + step + "'.", this);
      e.PlayCutsceneWhen(step, t.when, t.cutsceneId, t.onlyOnce);
    }
  }

  void Unhook () {
    if(engine != null) engine.CutsceneRequested -= OnRequested;
    engine = null;
  }

  void OnRequested ( string id ) {
    var found = Find(id);
    if(found == null) {
      // Another loaded bridge may own this cutscene; if so it plays it. Otherwise only the first bridge reports the miss.
      foreach(var other in all) if(other != this && other.Find(id) != null) return;
      if(all.Count > 0 && all[0] != this) return;
    }
    if(found == null || CutsceneManager.instance == null || !found.isActiveAndEnabled) {
      Debug.LogWarning("FantacodeCutsceneBridge: can't play '" + id + "' (no such graph, or no Cutscene Manager in the scene). Skipping it.", this);
      engine.CutsceneFinished(id, true);
      return;
    }

    player = found;
    graph = found.GetComponent<CutsceneGraph>();
    manager = CutsceneManager.instance;
    playing = id;
    stalled = 0f;
    TakeOver();
    manager.OnCutsceneEnd += OnEnded;

    var shot = CutsceneOpeningShot.For(id);
    var cam = Camera.main;
    if(shot != null && cam != null && shot.blendSeconds > 0f) {
      blending = true;
      blend = StartCoroutine(BlendToShot(cam, shot));
    } else {
      if(shot != null && cam != null) SnapToShot(cam, shot);
      StartPlayer();
    }
  }

  void StartPlayer () {
    try { player.StartCutscene(); } catch(Exception ex) {
      Debug.LogException(ex, player);
      Halt();
      Finish(true);
    }
  }

  static void SnapToShot ( Camera cam, CutsceneOpeningShot shot ) {
    cam.transform.SetPositionAndRotation(shot.Position, shot.Rotation);
    cam.fieldOfView = shot.Fov;
  }

  // Glides the Main Camera from where the player had it to the opening shot, then starts the graph.
  IEnumerator BlendToShot ( Camera cam, CutsceneOpeningShot shot ) {
    var t = cam.transform;
    Vector3 fromPos = t.position;
    Quaternion fromRot = t.rotation;
    float fromFov = cam.fieldOfView;

    float time = 0f;
    while(time < shot.blendSeconds && cam != null && shot != null) {
      time += Time.unscaledDeltaTime;
      float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / shot.blendSeconds));
      t.SetPositionAndRotation(Vector3.Lerp(fromPos, shot.Position, k), Quaternion.Slerp(fromRot, shot.Rotation, k));
      cam.fieldOfView = Mathf.Lerp(fromFov, shot.Fov, k);
      yield return null;
    }
    if(cam != null && shot != null) SnapToShot(cam, shot);

    blending = false;
    blend = null;
    StartPlayer();
  }

  // Raised for any graph, so only act when ours is the one that stopped.
  void OnEnded () {
    if(playing != null && !graph.IsExecuting) Finish(false);
  }

  void Finish ( bool skipped ) {
    string id = playing;
    HandBack();
    if(engine != null) engine.CutsceneFinished(id, skipped);
  }

  // Stops without telling the engine: it has already moved on.
  void Abort () {
    if(playing == null) return;
    Halt();
    HandBack();
  }

  void Halt () {
    if(blend != null) { StopCoroutine(blend); blend = null; }
    blending = false;
    if(player != null) player.StopAllCoroutines();
    if(graph == null) return;
    graph.IsExecuting = false;
    if(graph.nodes != null)
      foreach(var n in graph.nodes) n.working = false;
  }

  bool AnyNodeWorking () {
    if(graph.nodes != null)
      foreach(var n in graph.nodes)
        if(n.working) return true;
    return false;
  }

  // Fantacode moves and swaps cameras, which the follow camera would overwrite, and its choices need a mouse.
  void TakeOver () {
    cameras.Clear();
    cameras.AddRange(Camera.allCameras);

    follow = null;
    var main = Camera.main;
    if(main != null) {
      follow = main.GetComponent<ThirdPersonCamera>();
      if(follow == null) follow = main.GetComponent<CameraFollow2D>();
      if(follow != null && follow.enabled) follow.enabled = false;
      else follow = null;
    }

    canvasWasActive = manager.canvas != null && manager.canvas.gameObject.activeSelf;

    menuWasOpen = PlayerInputSource3D.MenuOpen;
    cursorWas = Cursor.lockState;
    PlayerInputSource3D.MenuOpen = true;
    PlayerInputSource3D.ApplyCursor(false);
  }

  void HandBack () {
    playing = null;
    if(manager != null) {
      manager.OnCutsceneEnd -= OnEnded;
      if(manager.canvas != null) manager.canvas.gameObject.SetActive(canvasWasActive);
    }

    // Where the camera ended up, so the follow camera can glide back from there.
    Camera live = null;
    foreach(var c in Camera.allCameras)
      if(live == null || c.depth >= live.depth) live = c;
    bool haveLive = live != null;
    Vector3 livePos = haveLive ? live.transform.position : Vector3.zero;
    Quaternion liveRot = haveLive ? live.transform.rotation : Quaternion.identity;
    float liveFov = haveLive ? live.fieldOfView : 60f;

    foreach(var c in Camera.allCameras)
      if(!cameras.Contains(c)) c.gameObject.SetActive(false);
    foreach(var c in cameras)
      if(c != null) c.gameObject.SetActive(true);
    if(follow != null) {
      var tpc = follow as ThirdPersonCamera;
      if(tpc != null && haveLive) tpc.BeginBlendFrom(livePos, liveRot, liveFov, blendOutSeconds);
      follow.enabled = true;
    }

    PlayerInputSource3D.MenuOpen = menuWasOpen;
    PlayerInputSource3D.ApplyCursor(cursorWas == CursorLockMode.Locked);
  }

  CutscenePlayer Find ( string id ) {
    if(string.IsNullOrEmpty(id)) return null;
    foreach(var e in library)
      if(e != null && e.id == id && e.cutscene != null) return e.cutscene;
    foreach(var p in FindObjectsByType<CutscenePlayer>(FindObjectsSortMode.None)) {
      var g = p.GetComponent<CutsceneGraph>();
      if(g != null && (g.graphName == id || p.name == id)) return p;
    }
    return null;
  }
}