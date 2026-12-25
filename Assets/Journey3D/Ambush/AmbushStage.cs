using System.Collections;
using System.Collections.Generic;
using GameCore;
using GameUnity;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// Acts out the bandit ambush. Lives on BanditAmbush; the cutscene graph calls Beat(0..5) as each line starts.
/// Everything is measured from this object: the player is walked to it, and +z is the way he was travelling.
/// A new beat snaps the last one's moves to their end, so clicking through quickly stays in step.
/// </summary>
public sealed class AmbushStage : MonoBehaviour {
  public string cutsceneId = "bandit_ambush";

  [Header("Cast")]
  public GameObject cast;
  public Transform lead, second, rear;

  [Header("Clips")]
  public AnimationClip idle, walk, leadSwing, secondSwing, playerSwing, finalSwing, hitFront, hitSide, hitBack, fall;

  [Header("Weapons (tune the grip if they sit wrong)")]
  public GameObject leadWeapon, secondWeapon, rearWeapon, playerWeapon;
  public Vector3 gripPosition;
  public Vector3 gripEuler;

  [Tooltip("Seconds into a swing when it lands.")]
  public float contactTime = 0.4f;

  class Actor {
    public Transform body, turn;          // body moves, turn rotates (the same object except for the player)
    public Animator animator;
    public PlayableGraph graph;
    public AnimationMixerPlayable mixer;
    public GameObject weapon, weaponPrefab;
    public bool rootMotion;
    public Vector3 homePos;
    public Quaternion homeRot;
  }

  Actor hero, a, b, c;
  CharacterController cc;
  PlayerController3D controller;
  GameEngine engine;
  readonly List<System.Action> finishers = new List<System.Action>();
  bool running;

  void Update () {
    if (EngineBootstrap.Engine == engine) return;
    Unhook();
    engine = EngineBootstrap.Engine;
    if (engine == null) return;
    engine.CutsceneRequested += Began;
    engine.CutsceneEnded += Ended;
  }

  void OnDisable () {
    Unhook();
    finishers.Clear();     // nothing may start a coroutine while we are being switched off
    End();
    Clear();
  }

  void Unhook () {
    if (engine == null) return;
    engine.CutsceneRequested -= Began;
    engine.CutsceneEnded -= Ended;
    engine = null;
  }

  void Began (string id) {
    if (id != cutsceneId) return;
    End();
    Clear();
    var player = EngineBootstrap.Instance != null ? EngineBootstrap.Instance.player : null;
    if (player == null) { Debug.LogWarning("AmbushStage: no player, so nothing will move.", this); return; }

    // Take the player over, or his controller would fight the moves.
    controller = player.GetComponent<PlayerController3D>();
    cc = player.GetComponent<CharacterController>();
    if (controller != null) controller.enabled = false;
    if (cc != null) cc.enabled = false;
    var model = player.Find("Model");

    hero = Make(player, model != null ? model : player, playerWeapon);
    a = Make(lead, lead, leadWeapon);
    b = Make(second, second, secondWeapon);
    c = Make(rear, rear, rearWeapon);
    running = true;
  }

  void Ended (string id, bool skipped) {
    if (id != cutsceneId) return;
    End();
    StartCoroutine(ClearLater(skipped ? 0f : 2f));     // hold the fallen pose while the screen fades
  }

  // Hands control back. The poses stay until Clear.
  void End () {
    if (!running) return;
    running = false;
    Snap();
    if (cc != null) cc.enabled = true;
    if (controller != null) controller.enabled = true;
  }

  IEnumerator ClearLater (float seconds) {
    if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
    Clear();
  }

  void Clear () {
    StopAllCoroutines();
    finishers.Clear();
    foreach (var x in new[] { hero, a, b, c }) {
      if (x == null) continue;
      if (x.graph.IsValid()) x.graph.Destroy();
      if (x.weapon != null) Destroy(x.weapon);
      if (x.animator != null) x.animator.applyRootMotion = x.rootMotion;
      if (x != hero && x.body != null) x.body.SetPositionAndRotation(x.homePos, x.homeRot);
    }
    if (hero != null && cast != null) cast.SetActive(false);
    hero = a = b = c = null;
  }

  // ------------------------------------------------------------------ the fight

  public void Beat (int line) {
    if (!running) return;
    Snap();
    if (cast != null) cast.SetActive(true);
    foreach (var x in new[] { hero, a, b, c }) { Arm(x); Play(x, idle); }

    switch (line) {
      case 0:   // he walks into the middle; the leader steps out
        Walk(hero, Spot(0, 0), Spot(0, 6), 1.4f);
        Walk(a, Spot(0, 3.4f), Spot(0, 0), 1.6f);
        break;
      case 1:   // the other two close the circle
        Walk(b, Spot(2.1f, 1.2f), Spot(0, 0), 1.3f);
        Walk(c, Spot(-1.6f, -2.6f), Spot(0, 0), 1.6f);
        break;
      case 2:   // the leader swings to make his point; the player gives ground
        Move(a, Spot(0, 1.8f), 0.3f);
        Play(a, leadSwing);
        After(contactTime, () => { Face(hero, a.body.position); Move(hero, Spot(0, -0.7f), 0.25f); });
        break;
      case 3:   // the second one actually hits
        Face(b, hero.body.position);
        Move(b, Spot(1.2f, -0.1f), 0.3f);
        Play(b, secondSwing);
        After(contactTime, () => { Face(hero, b.body.position); Play(hero, hitSide); });
        break;
      case 4:   // he fights back, and the third comes up behind
        Face(hero, a.body.position);
        Move(hero, Spot(0, 0.5f), 0.3f);
        Play(hero, playerSwing);
        After(contactTime, () => { Play(a, hitFront); Move(a, Spot(0, 3f), 0.35f); });
        Walk(c, Spot(-0.3f, -0.8f), hero.body.position, 0.9f);
        break;
      default:  // lights out
        Face(c, hero.body.position);
        Play(c, finalSwing);
        After(contactTime, () => {
          Play(hero, hitBack);
          if (hero.weapon != null) hero.weapon.SetActive(false);
        });
        After(contactTime + 0.45f, () => Play(hero, fall, true));
        break;
    }
  }

  // ------------------------------------------------------------------ pieces

  Vector3 Spot (float x, float z) {
    var p = transform.TransformPoint(new Vector3(x, 0f, z));
    if (hero != null) p.y = hero.body.position.y;
    return p;
  }

  Actor Make (Transform body, Transform turn, GameObject weapon) {
    if (body == null) return null;
    var x = new Actor { body = body, turn = turn, homePos = body.position, homeRot = body.rotation, weaponPrefab = weapon };
    // The cast may still be hidden, so look at inactive ones too, but skip the player's switched-off forms.
    foreach (var found in body.GetComponentsInChildren<Animator>(true))
      if (found.avatar != null && found.gameObject.activeSelf) { x.animator = found; break; }
    if (x.animator == null) return x;
    x.rootMotion = x.animator.applyRootMotion;
    x.animator.applyRootMotion = false;

    return x;
  }

  // Needs an active animator to find the hand, so this waits for the cast to be shown.
  void Arm (Actor x) {
    if (x == null || x.weapon != null || x.weaponPrefab == null || x.animator == null || !x.animator.isHuman) return;
    var hand = x.animator.GetBoneTransform(HumanBodyBones.RightHand);
    if (hand == null) return;
    x.weapon = Instantiate(x.weaponPrefab, hand);
    x.weapon.transform.localPosition = gripPosition;
    x.weapon.transform.localRotation = Quaternion.Euler(gripEuler);
    foreach (var col in x.weapon.GetComponentsInChildren<Collider>()) col.enabled = false;
  }

  /// <summary>Crossfades to a clip. A one-shot goes back to idle afterwards unless it should hold its last frame.</summary>
  void Play (Actor x, AnimationClip clip, bool hold = false) {
    if (x == null || x.animator == null || clip == null) return;
    if (!x.graph.IsValid()) {
      x.graph = PlayableGraph.Create("Ambush " + x.body.name);
      x.graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
      x.mixer = AnimationMixerPlayable.Create(x.graph, 2);
      AnimationPlayableOutput.Create(x.graph, "out", x.animator).SetSourcePlayable(x.mixer);
      x.graph.Play();
    }
    var now = x.mixer.GetInput(0);
    if (now.IsValid() && ((AnimationClipPlayable)now).GetAnimationClip() == clip && clip.isLooping) return;

    var old = x.mixer.GetInput(1);
    if (old.IsValid()) { x.mixer.DisconnectInput(1); old.Destroy(); }
    if (now.IsValid()) { x.mixer.DisconnectInput(0); x.graph.Connect(now, 0, x.mixer, 1); }
    var next = AnimationClipPlayable.Create(x.graph, clip);
    x.graph.Connect(next, 0, x.mixer, 0);
    x.mixer.SetInputWeight(0, now.IsValid() ? 0f : 1f);
    x.mixer.SetInputWeight(1, now.IsValid() ? 1f : 0f);
    StartCoroutine(Fade(x, next, clip, hold, now.IsValid()));
  }

  IEnumerator Fade (Actor x, AnimationClipPlayable playing, AnimationClip clip, bool hold, bool blend) {
    for (float t = 0f; blend && t < 0.15f; t += Time.unscaledDeltaTime) {
      if (!playing.IsValid() || !x.mixer.GetInput(0).Equals((Playable)playing)) yield break;
      x.mixer.SetInputWeight(0, t / 0.15f);
      x.mixer.SetInputWeight(1, 1f - t / 0.15f);
      yield return null;
    }
    if (!playing.IsValid()) yield break;
    x.mixer.SetInputWeight(0, 1f);
    x.mixer.SetInputWeight(1, 0f);
    if (clip.isLooping) yield break;

    while (playing.IsValid() && playing.GetTime() < clip.length - 0.05f) yield return null;
    if (!playing.IsValid() || !x.mixer.GetInput(0).Equals((Playable)playing)) yield break;
    if (hold) { playing.SetTime(clip.length - 0.01f); playing.SetSpeed(0); }
    else Play(x, idle);
  }

  static void Face (Actor x, Vector3 point) {
    if (x == null) return;
    var d = point - x.body.position;
    d.y = 0f;
    if (d.sqrMagnitude > 0.001f) x.turn.rotation = Quaternion.LookRotation(d);
  }

  void Walk (Actor x, Vector3 to, Vector3 lookAt, float seconds) {
    if (x == null) return;
    Face(x, to);
    Play(x, walk);
    Move(x, to, seconds, () => { Face(x, lookAt); Play(x, idle); });
  }

  void Move (Actor x, Vector3 to, float seconds, System.Action done = null) {
    if (x == null) return;
    bool finished = false;
    System.Action finish = () => {
      if (finished) return;
      finished = true;
      x.body.position = to;
      if (done != null) done();
    };
    finishers.Add(finish);
    StartCoroutine(MoveOver(x, to, seconds, finish, () => finished));
  }

  static IEnumerator MoveOver (Actor x, Vector3 to, float seconds, System.Action finish, System.Func<bool> over) {
    var from = x.body.position;
    for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) {
      if (over()) yield break;
      x.body.position = Vector3.Lerp(from, to, t / seconds);
      yield return null;
    }
    finish();
  }

  void After (float seconds, System.Action then) {
    bool done = false;
    System.Action run = () => { if (done) return; done = true; then(); };
    finishers.Add(run);
    StartCoroutine(Wait(seconds, run));
  }

  static IEnumerator Wait (float seconds, System.Action run) {
    yield return new WaitForSecondsRealtime(seconds);
    run();
  }

  void Snap () {
    // A finisher can queue another, so walk the list by index.
    for (int i = 0; i < finishers.Count; i++) finishers[i]();
    finishers.Clear();
  }
}
