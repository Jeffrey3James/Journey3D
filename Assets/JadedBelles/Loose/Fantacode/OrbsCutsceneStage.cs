using System.Collections;
using FC_CutsceneSystem;
using GameUnity;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The props, cast and direction of the "orb_reveal" cutscene. Trigger Event nodes in the graph call the actions; the
/// camera follows the dialogue line by line. The player walks up to each orb and reaches for it.
///
/// Orb order (index 0..4): Dawnward, Dawnshift, Dawnreach, Dawnforge, Dawnbind.
///
/// While the cutscene runs, PlayerController3D is switched off so it can't turn or move him; it comes back when the graph
/// stops (finished or skipped).
/// </summary>
public class OrbsCutsceneStage : MonoBehaviour
{
    [Header("Ring")]
    public Transform ringCenter;
    [Tooltip("Dawnward, Dawnshift, Dawnreach, Dawnforge, Dawnbind")]
    public Renderer[] orbs = new Renderer[5];
    public Color[] orbColors =
    {
        new Color(0.45f, 0.62f, 0.95f),   // Dawnward
        new Color(0.72f, 0.42f, 0.95f),   // Dawnshift
        new Color(1.00f, 0.70f, 0.22f),   // Dawnreach
        new Color(1.00f, 0.38f, 0.16f),   // Dawnforge
        new Color(0.32f, 0.90f, 0.52f),   // Dawnbind
    };

    [Header("Cast")]
    public Transform simone;
    public Transform carter;
    public Transform carson;
    public Animator simoneAnimator;
    public Animator carterAnimator;
    public Animator carsonAnimator;

    [Header("When it is over (hook the rematch, the skill tree and the mana bar here)")]
    public UnityEvent onFinished = new UnityEvent();

    [Header("Animation (filled by Set Up Simone Cinematics)")]
    public CineClips clips = new CineClips();
    public float walkSpeed = 1.35f;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");
    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    Material[] mats;
    Vector3[] orbHomePos;
    Vector3[] orbHomeScale;
    Transform[] cast;
    Vector3[] castHomePos;
    Quaternion[] castHomeRot;

    Transform player;
    PlayerController3D controller;
    CharacterController playerCc;
    bool ccWasEnabled, controllerWasEnabled;
    bool running;
    bool lying;
    bool busy;                  // the walk-up owns the camera
    Quaternion standRot;

    CineActor hero, simoneActor;
    CineReach reach;
    CineCamera cine;
    CutsceneGraph graph;
    int touching = -1;
    int shownLine = -1;

    // ------------------------------------------------------------------ setup

    void Awake()
    {
        mats = new Material[orbs.Length];
        orbHomePos = new Vector3[orbs.Length];
        orbHomeScale = new Vector3[orbs.Length];
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] == null) continue;
            mats[i] = orbs[i].material;                      // our own copy, so other things sharing the asset don't change
            orbHomePos[i] = orbs[i].transform.position;
            orbHomeScale[i] = orbs[i].transform.localScale;
        }

        cast = new[] { simone, carter, carson };
        castHomePos = new Vector3[cast.Length];
        castHomeRot = new Quaternion[cast.Length];
        for (int i = 0; i < cast.Length; i++)
        {
            if (cast[i] == null) continue;
            castHomePos[i] = cast[i].position;
            castHomeRot[i] = cast[i].rotation;
        }
    }

    void OnDisable()
    {
        StopAllCoroutines();
        End();
    }

    void Update()
    {
        if (!running) return;
        float dt = Time.unscaledDeltaTime;
        hero?.Tick(dt);
        simoneActor?.Tick(dt);
        cine?.Tick(dt);

        int line = CineGraph.Line(graph);
        if (line >= 0 && line != shownLine && !busy) { shownLine = line; Shoot(line); }
    }

    // After the bridge's Update, so it has already read the last camera pose before ours is destroyed.
    void LateUpdate()
    {
        if (running && graph != null && !graph.IsExecuting) End();
    }

    // ------------------------------------------------------------------ graph entry points (Trigger Event nodes)

    /// <summary>First thing in the cutscene: everything back to its starting state, and the player walks into the ring.</summary>
    public void Begin()
    {
        StopAllCoroutines();
        End();
        ResetOrbs();
        ResetCast();
        shownLine = -1;
        touching = -1;
        busy = false;

        var go = GameObject.FindGameObjectWithTag("Player");
        player = go != null ? go.transform : null;
        if (player == null)
        {
            Debug.LogWarning("OrbsCutsceneStage: no object tagged Player, so the player won't be moved.", this);
            return;
        }

        graph = CineGraph.Find("orb_reveal");
        controller = player.GetComponent<PlayerController3D>();
        if (controller != null) { controllerWasEnabled = controller.enabled; controller.enabled = false; }
        playerCc = player.GetComponent<CharacterController>();
        if (playerCc != null) { ccWasEnabled = playerCc.enabled; playerCc.enabled = false; }

        var body = controller != null && controller.modelRoot != null ? controller.modelRoot : player;
        var animator = player.GetComponentInChildren<Animator>();
        hero = new CineActor(player, body, animator);
        if (animator != null)
        {
            reach = animator.GetComponent<CineReach>();
            if (reach == null) reach = animator.gameObject.AddComponent<CineReach>();
            reach.weight = 0f;
        }
        if (simone != null) simoneActor = new CineActor(simone, simone, simoneAnimator);
        cine = new CineCamera();
        running = true;

        var centre = Centre();
        var cast0 = carter != null && carson != null ? (carter.position + carson.position) * 0.5f : centre - transform.forward * 6f;
        var entry = Vector3.Lerp(centre, cast0, 0.6f);
        player.position = entry;
        hero.Face(centre);
        StartCoroutine(hero.Walk(centre, walkSpeed, clips.walk, clips.idle));
    }

    /// <summary>He walks up to orb i, reaches out and touches it; the orb reacts.</summary>
    public void TouchOrb(int i)
    {
        if (!running || i < 0 || i >= orbs.Length || orbs[i] == null) return;
        StopAllCoroutines();
        SettleActors();
        if (touching >= 0) Spent(touching);        // the line was clicked past: finish the last orb at once
        if (reach != null) reach.weight = 0f;
        StartCoroutine(TouchRoutine(i));
    }

    public void TwinsGlance()
    {
        Play(carterAnimator, "GlanceRight");                 // Carter is on the left, so he looks right, towards Carson
        Play(carsonAnimator, "GlanceLeft");
    }

    public void SimoneCloser()
    {
        if (simoneActor != null)
            StartCoroutine(simoneActor.Walk(simone.position + simone.forward * 1.3f, 0.9f, clips.walkFeminine, null));
    }

    public void CarsonStepBack()
    {
        if (carson != null) StartCoroutine(Step(carson, -carson.forward * 0.45f, 0.5f));
        Play(carsonAnimator, "Wary");
    }

    public void PlaySimone(string state) { Play(simoneAnimator, state); }
    public void PlayCarter(string state) { Play(carterAnimator, state); }
    public void PlayCarson(string state) { Play(carsonAnimator, state); }

    /// <summary>Last line: the twins look careful and the hook fires. The player is handed back when the graph ends.</summary>
    public void Finish()
    {
        StopAllCoroutines();
        SettleActors();
        if (touching >= 0) Spent(touching);
        busy = false;
        if (reach != null) reach.weight = 0f;
        if (lying) Upright();
        if (hero != null && carter != null && carson != null) hero.Face((carter.position + carson.position) * 0.5f);
        Play(carterAnimator, "Wary");
        Play(carsonAnimator, "Wary");
        onFinished.Invoke();
    }

    void SettleActors()
    {
        hero?.Settle(clips.idle);
        simoneActor?.Settle(null);
    }

    // ------------------------------------------------------------------ the camera, line by line

    Vector3 Centre() { return ringCenter != null ? ringCenter.position : transform.position; }

    static Vector3 Head(Transform t) { return t.position + Vector3.up * 1.6f; }

    // A shot of one person from in front of them, pushing in a little.
    void CloseUp(Transform t, Vector3 facing, float distance, float side, float seconds = 4f)
    {
        var right = Vector3.Cross(Vector3.up, facing);
        var at = Head(t) + facing * distance + right * side;
        cine.Move(at, at - facing * 0.3f, Head(t), Head(t), 40f, 36f, seconds);
    }

    void Shoot(int line)
    {
        if (cine == null || player == null || simone == null || carter == null || carson == null) return;
        var c = Centre();
        var f = transform.forward;
        var r = transform.right;
        var up = Vector3.up;
        var twins = (carter.position + carson.position) * 0.5f;

        switch (line)
        {
            case 0: cine.Move(c - f * 14f + up * 7f, c - f * 10f + up * 2.6f, c + up, c + up, 55f, 48f, 6f); break;   // crane down
            case 1: CloseUp(carter, carter.forward, 1.9f, 0.6f); break;
            case 2: cine.Move(c - r * 7f + up * 2.2f, c + r * 2f - f * 9f + up * 3f, c + up, c + up, 50f, 50f, 8f); break;   // orbit the ring
            case 4: CloseUp(carter, carter.forward, 1.6f, -0.5f); break;
            case 6: cine.Move(twins + f * 3.2f + up * 1.6f, twins + f * 2.4f + up * 1.6f, twins + up * 1.5f, twins + up * 1.5f, 40f, 36f, 4f); break;
            case 8: CloseUp(simone, simone.forward, 1.8f, 0.3f); break;
            case 10: CloseUp(carson, carson.forward, 1.7f, 0.4f); break;
            case 11: CloseUp(carson, carson.forward, 1.2f, -0.2f); break;
            case 13: cine.Move(c - f * 11f + up * 5f, c - f * 11f + up * 6.5f, c + up, c + up, 50f, 55f, 6f); break;   // silence: pull away
            case 14: CloseUp(carter, carter.forward, 1.3f, 0.3f); break;
            case 15: CloseUp(simone, simone.forward, 1.6f, -0.3f, 5f); break;
            case 16: CloseUp(simone, simone.forward, 0.9f, 0f, 2.5f); break;                                          // "Dawnbreak."
            case 17:
                cine.Move(player.position + r * 4f + up * 2.2f, player.position - r * 3f + up * 1.3f,
                          player.position + up * 1.2f, player.position + up * 1.5f, 45f, 38f, 9f);                    // circle him
                break;
            case 18: CloseUp(carson, carson.forward, 1.5f, 0.3f); break;
            case 19:
                var back = (player.position - twins).normalized;
                cine.Move(player.position + back * 1.4f + r * 0.7f + up * 1.7f, player.position + back * 2.8f + r * 1.1f + up * 2.1f,
                          twins + up * 1.4f, twins + up * 1.4f, 38f, 42f, 5f);
                break;
        }
    }

    // ------------------------------------------------------------------ walking up, reaching, the orbs

    IEnumerator TouchRoutine(int i)
    {
        busy = true;
        touching = i;
        if (lying) yield return StandUp();

        var centre = Centre();
        var orb = orbHomePos[i];
        var outward = orb - centre;
        outward.y = 0f;
        outward.Normalize();
        var side = Vector3.Cross(Vector3.up, outward);
        var stand = orb - outward * 0.85f;
        stand.y = player.position.y;

        // The walk up: a low tracking shot beside him.
        float seconds = Vector3.Distance(player.position, stand) / walkSpeed + 0.25f;
        cine.Move(player.position + side * 2.4f - outward * 0.8f + Vector3.up * 1.2f, stand + side * 2f - outward * 0.6f + Vector3.up * 1.4f,
                  player.position + Vector3.up * 1.1f, stand + Vector3.up * 1.3f, 45f, 42f, seconds);
        yield return hero.Walk(stand, walkSpeed, clips.walk, clips.idle);
        yield return hero.Turn(orb, 0.2f);

        // The reach: over the shoulder, pushing in on the hand.
        var shoulder = stand - outward * 1.1f + side * 0.75f + Vector3.up * 1.75f;
        cine.Move(shoulder, shoulder + outward * 0.5f, orb, orb, 42f, 30f, 2.2f);
        var touch = orb - outward * 0.38f;
        if (reach != null)
        {
            reach.target = touch - outward * 0.04f;
            yield return CineActor.Run(1.1f, k => reach.weight = Mathf.SmoothStep(0f, 1f, k));
        }
        yield return new WaitForSecondsRealtime(0.25f);

        switch (i)
        {
            case 0: yield return Dawnward(i); break;
            case 1: yield return Dawnshift(i); break;
            case 2: yield return Dawnreach(i); break;
            case 3: yield return Dawnforge(i); break;
            default: yield return Dawnbind(i); break;
        }

        if (reach != null && reach.weight > 0f)
        {
            float from = reach.weight;
            yield return CineActor.Run(0.6f, k => reach.weight = from * (1f - k));
        }
        touching = -1;
        busy = false;
    }

    // Glow dulls, the colour goes grey-brown: stone.
    IEnumerator Dawnward(int i)
    {
        var stone = new Color(0.36f, 0.34f, 0.33f);
        yield return Run(1.4f, k => Paint(i, Color.Lerp(orbColors[i], stone, k), Mathf.Lerp(2f, 0f, k)));
    }

    // Cycles through colours and flickers, then sputters out and shrinks a little.
    IEnumerator Dawnshift(int i)
    {
        float next = 0f;
        Color c = orbColors[i];
        yield return Run(1.7f, k =>
        {
            if (k >= next)
            {
                c = Color.HSVToRGB(Random.value, 0.7f, 1f);
                next = k + 0.05f;
            }
            float fade = Mathf.Clamp01((k - 0.7f) / 0.3f);
            float flicker = Random.value > 0.35f ? 2.4f : 0.2f;
            Paint(i, Color.Lerp(c, Color.black, fade), flicker * (1f - fade));
            orbs[i].transform.localScale = orbHomeScale[i] * Mathf.Lerp(1f, 0.8f, fade);
        });
        Paint(i, Color.black, 0f);
    }

    // The loud one: flash, burst, throw him back; the twins flinch in the same frame.
    IEnumerator Dawnreach(int i)
    {
        var t = orbs[i].transform;
        yield return Run(0.15f, k =>
        {
            Paint(i, Color.Lerp(orbColors[i], Color.white, k), Mathf.Lerp(2f, 9f, k));
            t.localScale = orbHomeScale[i] * Mathf.Lerp(1f, 1.9f, k);
        });
        orbs[i].enabled = false;                             // gone

        if (reach != null) reach.weight = 0f;
        StartCoroutine(Flinch(carter));
        StartCoroutine(Flinch(carson));
        Play(carterAnimator, "ScaredRight");                 // mirrored: Carter on the left, Carson on the right
        Play(carsonAnimator, "ScaredLeft");

        var side = Vector3.Cross(Vector3.up, player.position - Centre()).normalized;
        var low = player.position + side * 3.5f + Vector3.up * 0.6f;
        cine.Move(low, low + side * 0.8f, player.position + Vector3.up, Centre() + Vector3.up * 0.4f, 55f, 55f, 1.2f);
        cine.Shake(0.18f);
        yield return KnockPlayerBack();
        yield return new WaitForSecondsRealtime(0.8f);
    }

    // Goes dark and shakes, shrinking as if it is splitting.
    IEnumerator Dawnforge(int i)
    {
        var t = orbs[i].transform;
        var home = orbHomePos[i];
        cine.Shake(0.03f);
        yield return Run(1.8f, k =>
        {
            float shake = 0.04f * Mathf.Sin(k * 120f) * (0.4f + k);
            t.position = home + new Vector3(shake, 0f, -shake);
            float pulse = 0.5f + 0.5f * Mathf.Sin(k * 40f);
            Paint(i, Color.Lerp(orbColors[i], new Color(0.12f, 0.05f, 0.04f), k), Mathf.Lerp(2f, 0.1f, k) + pulse * (1f - k));
            t.localScale = orbHomeScale[i] * Mathf.Lerp(1f, 0.88f, k);
        });
        t.position = home;
    }

    // Slides away from his hand; the hand follows it until it is out of reach.
    IEnumerator Dawnbind(int i)
    {
        var t = orbs[i].transform;
        var home = orbHomePos[i];
        var away = Away(i);
        yield return Run(1.5f, k =>
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            t.position = home + away * e;
            Paint(i, orbColors[i], Mathf.Lerp(2f, 0.5f, e));
            if (reach != null) reach.target = t.position - away.normalized * 0.38f;
        });
    }

    Vector3 Away(int i)
    {
        var away = orbHomePos[i] - Centre();
        away.y = 0f;
        return away.sqrMagnitude > 0.001f ? away.normalized * 1.6f : Vector3.forward * 1.6f;
    }

    // The orb's final look, for when a line is clicked past before the walk-up is over.
    void Spent(int i)
    {
        var t = orbs[i].transform;
        t.position = orbHomePos[i];
        switch (i)
        {
            case 0: Paint(i, new Color(0.36f, 0.34f, 0.33f), 0f); break;
            case 1: Paint(i, Color.black, 0f); t.localScale = orbHomeScale[i] * 0.8f; break;
            case 2: orbs[i].enabled = false; break;
            case 3: Paint(i, new Color(0.12f, 0.05f, 0.04f), 0.1f); t.localScale = orbHomeScale[i] * 0.88f; break;
            default: t.position += Away(i); Paint(i, orbColors[i], 0.5f); break;
        }
        touching = -1;
    }

    void ResetOrbs()
    {
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] == null) continue;
            orbs[i].enabled = true;
            orbs[i].transform.position = orbHomePos[i];
            orbs[i].transform.localScale = orbHomeScale[i];
            Paint(i, orbColors[i], 2f);
        }
    }

    void Paint(int i, Color c, float glow)
    {
        var m = mats != null && i < mats.Length ? mats[i] : null;
        if (m == null) return;
        if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
        if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty(EmissionId)) m.SetColor(EmissionId, c * glow);
    }

    // ------------------------------------------------------------------ the player

    // PLACEHOLDER (see the TODO list): tips the body over instead of a real knock-down clip.
    IEnumerator KnockPlayerBack()
    {
        if (hero == null || lying) yield break;
        var body = hero.facer;
        standRot = body.rotation;
        var lyingRot = standRot * Quaternion.Euler(-80f, 0f, 0f);
        var from = player.position;
        var to = from - body.forward * 1.6f;
        lying = true;
        hero.Play(clips.stagger, false, 0.05f);
        yield return Run(0.45f, k =>
        {
            float e = 1f - (1f - k) * (1f - k);
            player.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f;
            body.rotation = Quaternion.Slerp(standRot, lyingRot, e);
        });
    }

    IEnumerator StandUp()
    {
        if (hero == null) { lying = false; yield break; }
        var body = hero.facer;
        var from = body.rotation;
        cine.Cut(player.position + standRot * new Vector3(2.2f, 0.7f, 1.2f), player.position + Vector3.up * 0.7f);
        yield return Run(1.1f, k => body.rotation = Quaternion.Slerp(from, standRot, Mathf.SmoothStep(0f, 1f, k)));
        lying = false;
        hero.Play(clips.hardLanding, false);                 // reads as pushing up off a knee
        yield return new WaitForSecondsRealtime(0.6f);
    }

    void Upright()
    {
        if (hero != null) hero.facer.rotation = standRot;
        lying = false;
    }

    // Puts everything back the way gameplay expects.
    void End()
    {
        if (!running) return;
        running = false;
        busy = false;
        StopAllCoroutines();
        if (touching >= 0) Spent(touching);
        if (lying) Upright();
        if (reach != null) reach.weight = 0f;
        hero?.Release(false);
        simoneActor?.Release(false);
        hero = simoneActor = null;
        cine?.Destroy();
        cine = null;
        if (playerCc != null) playerCc.enabled = ccWasEnabled;
        if (controller != null) controller.enabled = controllerWasEnabled;
    }

    // ------------------------------------------------------------------ the cast

    void ResetCast()
    {
        if (cast == null) return;
        for (int i = 0; i < cast.Length; i++)
        {
            if (cast[i] == null) continue;
            cast[i].position = castHomePos[i];
            cast[i].rotation = castHomeRot[i];
        }
        Play(simoneAnimator, "Idle");
        Play(carterAnimator, "Smug");
        Play(carsonAnimator, "Smug");
    }

    // A quick step back and lean, then a slower return. Both twins use this in the same frame.
    IEnumerator Flinch(Transform t)
    {
        if (t == null) yield break;
        var p = t.position;
        var r = t.rotation;
        var back = -t.forward * 0.25f;
        var leaned = r * Quaternion.Euler(-9f, 0f, 0f);

        yield return Run(0.12f, k =>
        {
            t.position = p + back * k;
            t.rotation = Quaternion.Slerp(r, leaned, k);
        });
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Run(0.5f, k =>
        {
            t.position = Vector3.Lerp(p + back, p, k);
            t.rotation = Quaternion.Slerp(leaned, r, k);
        });
    }

    IEnumerator Step(Transform t, Vector3 delta, float seconds)
    {
        var from = t.position;
        var to = from + delta;
        yield return Run(seconds, k => t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k)));
    }

    static void Play(Animator a, string state)
    {
        if (a != null && a.runtimeAnimatorController != null) a.CrossFadeInFixedTime(state, 0.2f);
    }

    // ------------------------------------------------------------------ tween helper

    static IEnumerator Run(float seconds, System.Action<float> step)
    {
        if (seconds <= 0f) { step(1f); yield break; }
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            step(t / seconds);
            yield return null;
        }
        step(1f);
    }
}
