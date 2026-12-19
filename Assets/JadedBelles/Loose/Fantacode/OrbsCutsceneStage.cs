using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The props and cast of the "orbs" cutscene (Fantacode graph "orbs"), driven by Trigger Event nodes in that graph.
/// Everything here is code-driven (colour, scale, small moves), so it works with placeholder models and needs no animation clips
/// for the orbs.
///
/// Orb order (index 0..4): Dawnward, Dawnshift, Dawnreach, Dawnforge, Dawnbind.
///
/// The player stands in the middle of the ring. His body is the child called "Model" (the builder's player has one); if there is
/// none, the player root is moved and its CharacterController is switched off until the cutscene ends.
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
    CharacterController playerCc;
    bool ccWasEnabled;
    bool ccSwitchedOff;
    bool lying;
    Quaternion standRot;
    Quaternion lyingRot;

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
        RestorePlayer();
    }

    // ------------------------------------------------------------------ graph entry points (Trigger Event nodes)

    /// <summary>First thing in the cutscene: everything back to its starting state, the player in the middle of the ring.</summary>
    public void Begin()
    {
        StopAllCoroutines();
        RestorePlayer();
        ResetOrbs();
        ResetCast();

        var go = GameObject.FindGameObjectWithTag("Player");
        player = go != null ? go.transform : null;
        if (player == null)
        {
            Debug.LogWarning("OrbsCutsceneStage: no object tagged Player, so the player won't be moved.", this);
            return;
        }

        playerCc = player.GetComponent<CharacterController>();
        if (playerCc != null)
        {
            ccWasEnabled = playerCc.enabled;
            playerCc.enabled = false;                        // lets us place him; back on below unless we move the root itself
        }

        var spot = ringCenter != null ? ringCenter.position : transform.position;
        player.position = spot;
        FaceYaw(player, orbs.Length > 2 && orbs[2] != null ? orbs[2].transform.position : spot + transform.forward);

        if (playerCc != null && Body() != player) playerCc.enabled = ccWasEnabled;
        else ccSwitchedOff = playerCc != null;               // moving the root, so the controller stays off until the end
    }

    /// <summary>He turns to orb i and touches it; the orb reacts.</summary>
    public void TouchOrb(int i)
    {
        if (i < 0 || i >= orbs.Length || orbs[i] == null) return;
        StartCoroutine(TouchRoutine(i));
    }

    public void TwinsGlance()
    {
        Play(carterAnimator, "GlanceRight");                 // Carter is on the left, so he looks right, towards Carson
        Play(carsonAnimator, "GlanceLeft");
    }

    public void SimoneCloser()
    {
        if (simone != null) StartCoroutine(Step(simone, simone.forward * 1.3f, 0.9f));
    }

    public void CarsonStepBack()
    {
        if (carson != null) StartCoroutine(Step(carson, -carson.forward * 0.45f, 0.5f));
        Play(carsonAnimator, "Wary");
    }

    public void PlaySimone(string state) { Play(simoneAnimator, state); }
    public void PlayCarter(string state) { Play(carterAnimator, state); }
    public void PlayCarson(string state) { Play(carsonAnimator, state); }

    /// <summary>Last line: he faces the twins, they look careful, and the hook fires. Set directly (not tweened) so it holds when the cutscene closes.</summary>
    public void Finish()
    {
        StopAllCoroutines();
        if (lying) { var b = Body(); if (b != null) b.rotation = standRot; lying = false; }

        var body = Body();
        if (body != null && carter != null && carson != null)
            FaceYaw(body, (carter.position + carson.position) * 0.5f);

        Play(carterAnimator, "Wary");
        Play(carsonAnimator, "Wary");

        RestorePlayer();
        onFinished.Invoke();
    }

    // ------------------------------------------------------------------ the orbs

    IEnumerator TouchRoutine(int i)
    {
        if (lying) yield return StandUp();
        yield return TurnTo(orbs[i].transform.position, 0.4f);

        switch (i)
        {
            case 0: yield return Dawnward(i); break;
            case 1: yield return Dawnshift(i); break;
            case 2: yield return Dawnreach(i); break;
            case 3: yield return Dawnforge(i); break;
            default: yield return Dawnbind(i); break;
        }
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
        StartCoroutine(KnockPlayerBack());
        StartCoroutine(Flinch(carter));
        StartCoroutine(Flinch(carson));
        Play(carterAnimator, "ScaredRight");                 // mirrored: Carter on the left, Carson on the right
        Play(carsonAnimator, "ScaredLeft");

        var t = orbs[i].transform;
        yield return Run(0.15f, k =>
        {
            Paint(i, Color.Lerp(orbColors[i], Color.white, k), Mathf.Lerp(2f, 9f, k));
            t.localScale = orbHomeScale[i] * Mathf.Lerp(1f, 1.9f, k);
        });
        orbs[i].enabled = false;                             // gone
    }

    // Goes dark and shakes, shrinking as if it is splitting.
    IEnumerator Dawnforge(int i)
    {
        var t = orbs[i].transform;
        var home = orbHomePos[i];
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

    // Slides away from his hand, outward from the ring centre, dimming.
    IEnumerator Dawnbind(int i)
    {
        var t = orbs[i].transform;
        var home = orbHomePos[i];
        var centre = ringCenter != null ? ringCenter.position : transform.position;
        var away = home - centre;
        away.y = 0f;
        away = away.sqrMagnitude > 0.001f ? away.normalized * 1.6f : Vector3.forward * 1.6f;
        yield return Run(1.5f, k =>
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            t.position = home + away * e;
            Paint(i, orbColors[i], Mathf.Lerp(2f, 0.5f, e));
        });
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

    Transform Body()
    {
        if (player == null) return null;
        var model = player.Find("Model");
        return model != null ? model : player;
    }

    IEnumerator KnockPlayerBack()
    {
        var b = Body();
        if (b == null || lying) yield break;

        standRot = b.rotation;
        var from = b.position;
        var to = from - b.forward * 1.6f;
        lyingRot = standRot * Quaternion.Euler(-80f, 0f, 0f);   // head goes backwards, he ends up on his back
        lying = true;

        yield return Run(0.3f, k =>
        {
            float e = 1f - (1f - k) * (1f - k);
            b.position = Vector3.Lerp(from, to, e);
            b.rotation = Quaternion.Slerp(standRot, lyingRot, e);
        });
    }

    IEnumerator StandUp()
    {
        var b = Body();
        if (b == null) { lying = false; yield break; }
        var from = b.rotation;
        yield return Run(0.8f, k => b.rotation = Quaternion.Slerp(from, standRot, Mathf.SmoothStep(0f, 1f, k)));
        lying = false;
    }

    IEnumerator TurnTo(Vector3 worldTarget, float seconds)
    {
        var b = Body();
        if (b == null) yield break;
        var d = worldTarget - b.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) yield break;
        var from = b.rotation;
        var to = Quaternion.LookRotation(d);
        yield return Run(seconds, k => b.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k)));
    }

    static void FaceYaw(Transform t, Vector3 worldTarget)
    {
        var d = worldTarget - t.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f) t.rotation = Quaternion.LookRotation(d);
    }

    // Puts the player back the way gameplay expects (upright, controller on).
    void RestorePlayer()
    {
        if (lying)
        {
            var b = Body();
            if (b != null) b.rotation = standRot;
            lying = false;
        }
        if (ccSwitchedOff && playerCc != null) playerCc.enabled = ccWasEnabled;
        ccSwitchedOff = false;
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
