using System.Collections;
using System.Collections.Generic;
using FC_CutsceneSystem;
using GameUnity;
using UnityEngine;

/// <summary>
/// Stages "simone_wake" and "kids_beat_you" in SimoneProperty: actors move and the camera changes with each dialogue line.
/// Lines are counted from the start of the graph, so editing their words is safe; adding or removing one shifts the staging.
/// Everyone is put back where they were when the graph stops. ("orb_reveal" is staged by OrbsCutsceneStage.)
/// </summary>
public sealed class SimoneCinematics : MonoBehaviour
{
    const string Wake = "simone_wake";
    const string Beaten = "kids_beat_you";

    public OrbsCutsceneStage stage;          // for the clips and the twins
    public Transform simone;                 // the Simone already standing in the scene
    [Tooltip("Where Simone walks to on 'Come outside'. Move it to the doorway.")]
    public Transform simoneExit;
    public Avatar fallbackAvatar;

    CutsceneGraph graph;
    string playing;
    int shownLine = -1;

    CineActor hero, woman, carter, carson;
    readonly List<CineActor> actors = new List<CineActor>();
    CineCamera cine;
    PlayerController3D controller;
    CharacterController cc;
    bool controllerWasEnabled, ccWasEnabled, lying, wantDown;
    readonly Dictionary<string, CutsceneGraph> graphs = new Dictionary<string, CutsceneGraph>();
    Quaternion standRot;

    CineClips Clips { get { return stage.clips; } }

    void Update()
    {
        if (playing == null) { Watch(); return; }
        float dt = Time.unscaledDeltaTime;
        foreach (var a in actors) a.Tick(dt);
        cine.Tick(dt);

        int line = CineGraph.Line(graph);
        if (line < 0 || line == shownLine) return;
        shownLine = line;
        StopAllCoroutines();
        // A line clicked past mid-move: finish the fall or get-up, and stop any walk.
        if (lying) { hero.facer.rotation = wantDown ? Flat : standRot; lying = wantDown; }
        foreach (var a in actors) a.Settle(Clips.idle);
        if (playing == Wake) WakeLine(line); else BeatenLine(line);
    }

    void LateUpdate()
    {
        if (playing != null && (graph == null || !graph.IsExecuting)) End();
    }

    void OnDisable() { End(); }

    void Watch()
    {
        if (stage == null || simone == null) return;
        foreach (var id in new[] { Wake, Beaten })
        {
            CutsceneGraph g;
            if (!graphs.TryGetValue(id, out g) || g == null) graphs[id] = g = CineGraph.Find(id);
            if (g != null && g.IsExecuting) { Begin(id, g); return; }
        }
    }

    void Begin(string id, CutsceneGraph g)
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        if (go == null) return;
        var player = go.transform;
        graph = g;
        playing = id;
        shownLine = -1;

        controller = player.GetComponent<PlayerController3D>();
        if (controller != null) { controllerWasEnabled = controller.enabled; controller.enabled = false; }
        cc = player.GetComponent<CharacterController>();
        if (cc != null) { ccWasEnabled = cc.enabled; cc.enabled = false; }
        var body = controller != null && controller.modelRoot != null ? controller.modelRoot : player;
        hero = Add(new CineActor(player, body, player.GetComponentInChildren<Animator>()));
        woman = Add(CineActor.For(simone, fallbackAvatar));
        cine = new CineCamera();
        standRot = body.rotation;

        if (id == Wake)
        {
            hero.Face(woman.mover.position);
            standRot = body.rotation;
            LieDown();
            woman.Face(player.position);
        }
        else
        {
            var p = player.position;
            var f = body.forward;
            var r = body.right;
            if (stage.carter != null && stage.carson != null)
            {
                carter = Add(CineActor.For(stage.carter, fallbackAvatar));
                carson = Add(CineActor.For(stage.carson, fallbackAvatar));
                Place(carter, p + f * 2f - r * 0.9f, p);
                Place(carson, p + f * 2f + r * 0.9f, p);
            }
            Place(woman, p + f * 1.5f + r * 4f, p);
        }
    }

    CineActor Add(CineActor a) { actors.Add(a); return a; }

    static void Place(CineActor a, Vector3 at, Vector3 lookAt)
    {
        at.y = a.mover.position.y;
        a.mover.position = at;
        a.Face(lookAt);
    }

    // PLACEHOLDER (see the TODO list): the body is tipped flat instead of playing lying / falling clips.
    void LieDown()
    {
        lying = wantDown = true;
        hero.facer.rotation = Flat;
    }

    Quaternion Flat { get { return standRot * Quaternion.Euler(-85f, 0f, 0f); } }

    IEnumerator Tip(bool down, float seconds)
    {
        var from = hero.facer.rotation;
        var to = down ? Flat : standRot;
        lying = true;
        wantDown = down;
        yield return CineActor.Run(seconds, k => hero.facer.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k)));
        lying = down;
    }

    static Vector3 Head(CineActor a) { return a.mover.position + Vector3.up * 1.6f; }

    void CloseUp(CineActor a, float distance, float side, float seconds = 4f)
    {
        var at = Head(a) + a.facer.forward * distance + a.facer.right * side;
        cine.Move(at, at - a.facer.forward * 0.3f, Head(a), Head(a), 40f, 35f, seconds);
    }

    void WakeLine(int line)
    {
        var p = hero.mover.position;
        var up = Vector3.up;
        var toHer = woman.mover.position - p;
        toHer.y = 0f;
        toHer = toHer.sqrMagnitude > 0.01f ? toHer.normalized : Vector3.forward;
        var side = Vector3.Cross(up, toHer);

        switch (line)
        {
            case 0:     // drifting down onto the bed
                cine.Move(p + up * 4f - toHer * 0.5f, p + up * 2f + side * 0.6f, p, p, 50f, 40f, 6f);
                break;
            case 1:
                woman.Play(Clips.headShake, false);
                cine.Cut(p - toHer * 1.8f + side * 0.6f + up * 0.7f, Head(woman), 40f);       // from his pillow, looking up at her
                break;
            case 2:
                woman.Play(Clips.nod, false);
                CloseUp(woman, 1.5f, 0.4f);
                break;
            case 3:
                cine.Move(p + side * 4f + up * 1.4f, p + side * 3.2f + up * 1.5f, p + up * 0.6f, p + up * 1.2f, 45f, 42f, 3f);
                StartCoroutine(GetUpAndStagger(toHer));
                break;
            case 4:
                woman.Play(Clips.armsFolded, true);
                CloseUp(woman, 1.4f, -0.4f, 5f);
                break;
            case 5:
                hero.Play(Clips.inspectHands, false);
                cine.Move(hero.mover.position + toHer * 2f + side * 0.5f + up * 1.6f, hero.mover.position + toHer * 1.1f + up * 1.5f,
                          hero.mover.position + up * 1.3f, hero.mover.position + up * 1.3f, 40f, 32f, 7f);
                break;
            case 6:
                StartCoroutine(LeadOutside());
                var mid = (hero.mover.position + woman.mover.position) * 0.5f;
                cine.Move(mid + side * 4f + up * 1.6f, mid + side * 6f + up * 3f, mid + up, mid + up, 45f, 50f, 6f);
                break;
        }
    }

    IEnumerator GetUpAndStagger(Vector3 toHer)
    {
        yield return Tip(false, 1.4f);
        yield return hero.Walk(hero.mover.position + toHer * 0.6f, 0.6f, Clips.walk, null);
        hero.Play(Clips.hardLanding, false);        // his legs give
    }

    IEnumerator LeadOutside()
    {
        if (lying) yield return Tip(false, 0.6f);
        var target = simoneExit != null ? simoneExit.position : woman.mover.position;
        yield return woman.Walk(target, 1.1f, Clips.walkFeminine, Clips.idle);
        yield return woman.Turn(hero.mover.position, 0.5f);
        woman.Play(Clips.wave, false);
        yield return hero.Walk(Vector3.Lerp(hero.mover.position, target, 0.4f), 0.9f, Clips.walk, Clips.idle);
    }

    void BeatenLine(int line)
    {
        var p = hero.mover.position;
        var f = standRot * Vector3.forward;
        var r = standRot * Vector3.right;
        var up = Vector3.up;

        switch (line)
        {
            case 0:     // ground level as he goes down
                StartCoroutine(Tip(true, 0.55f));
                cine.Move(p + r * 2.6f + up * 0.35f, p + r * 2f + up * 0.3f, p + up * 0.9f, p + up * 0.2f, 45f, 40f, 2.5f);
                cine.Shake(0.08f);
                break;
            case 1:
                if (carter == null) break;
                carter.Play(Clips.handsOnHips, true);
                var low = p + up * 0.4f - f * 0.8f;
                cine.Cut(low, Head(carter), 40f);    // from where he lies
                break;
            case 2:
                if (carson == null) break;
                carson.Play(Clips.headShake, false);
                CloseUp(carson, 1.8f, -0.5f);
                break;
            case 3:
                StartCoroutine(StepIn(p + f * 0.6f + r * 1.4f));
                cine.Move(p - f * 3f + up * 1.2f, p - f * 2.4f + r + up * 1.5f, p + up, p + r + up * 1.4f, 45f, 42f, 4f);
                break;
            case 4:
                StartCoroutine(GetUpAndPoint());
                var ring = stage.ringCenter != null ? stage.ringCenter.position : p + f * 8f;
                var toRing = ring - p;
                toRing.y = 0f;
                toRing.Normalize();
                cine.Move(p - toRing * 3f + up * 1.6f, p - toRing * 5f + up * 4f, p + up * 1.3f, ring + up, 45f, 50f, 7f);
                break;
        }
    }

    IEnumerator StepIn(Vector3 to)
    {
        yield return woman.Walk(to, 1.6f, Clips.walkFeminine, Clips.idle);
        yield return woman.Turn(hero.mover.position, 0.3f);
        woman.Play(Clips.point, false);
    }

    IEnumerator GetUpAndPoint()
    {
        yield return Tip(false, 1.2f);
        hero.Play(Clips.hardLanding, false);
        var ring = stage.ringCenter != null ? stage.ringCenter.position : woman.mover.position;
        yield return woman.Turn(ring, 0.5f);
        woman.Play(Clips.point, false);
        yield return hero.Turn(ring, 0.8f);
    }

    void End()
    {
        if (playing == null) return;
        playing = null;
        StopAllCoroutines();
        if (lying && hero != null) hero.facer.rotation = standRot;
        lying = false;
        foreach (var a in actors) a.Release(a != hero);     // the player stays where the scene left him
        actors.Clear();
        hero = woman = carter = carson = null;
        cine?.Destroy();
        cine = null;
        if (cc != null) cc.enabled = ccWasEnabled;
        if (controller != null) controller.enabled = controllerWasEnabled;
    }
}
