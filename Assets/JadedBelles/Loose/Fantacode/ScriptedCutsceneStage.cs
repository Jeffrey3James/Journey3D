using System;
using System.Collections;
using System.Collections.Generic;
using GameUnity;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The set and cast of a cutscene built from a script file, driven by Trigger Event nodes in its graph.
/// The set stays switched off until the cutscene starts. Hold Backspace to skip.
/// </summary>
public sealed class ScriptedCutsceneStage : MonoBehaviour
{
    [Serializable] public sealed class Named { public string name; public Transform transform; }

    public string cutsceneId;
    public GameObject set;
    public List<Named> actors = new List<Named>();
    public List<Named> marks = new List<Named>();

    [Min(0.1f)] public float walkSpeed = 1.8f;
    [Min(0.1f)] public float skipHoldSeconds = 1.2f;

    readonly Dictionary<Transform, Coroutine> walking = new Dictionary<Transform, Coroutine>();
    CanvasGroup black;
    Coroutine fading;
    bool running, fromEngine;
    float held;

    // ------------------------------------------------------------------ graph entry points

    public void Begin()
    {
        StopAllCoroutines();
        walking.Clear();
        running = true;
        held = 0f;
        var engine = EngineBootstrap.Engine;
        fromEngine = engine != null && engine.CurrentCutscene == cutsceneId;
        if (set != null) set.SetActive(true);
        foreach (var a in actors) if (a.transform != null) a.transform.gameObject.SetActive(false);
    }

    /// <summary>"Actor Mark"</summary>
    public void Show(string actorAndMark)
    {
        Transform actor, mark;
        if (!Pair(actorAndMark, marks, out actor, out mark)) return;
        StopWalking(actor);
        actor.SetPositionAndRotation(mark.position, mark.rotation);
        actor.gameObject.SetActive(true);
    }

    public void Hide(string actorName)
    {
        var actor = Find(actors, actorName);
        if (actor == null) return;
        StopWalking(actor);
        actor.gameObject.SetActive(false);
    }

    /// <summary>"Actor Mark"</summary>
    public void Walk(string actorAndMark)
    {
        Transform actor, mark;
        if (!Pair(actorAndMark, marks, out actor, out mark)) return;
        StopWalking(actor);
        actor.gameObject.SetActive(true);
        walking[actor] = StartCoroutine(WalkRoutine(actor, mark));
    }

    /// <summary>"Actor OtherActor"</summary>
    public void Face(string actorAndOther)
    {
        Transform actor, other;
        if (!Pair(actorAndOther, actors, out actor, out other)) return;
        StopWalking(actor);
        Turn(actor, other.position - actor.position);
    }

    /// <summary>"Actor State"</summary>
    public void Gesture(string actorAndState)
    {
        var words = actorAndState.Split(' ');
        if (words.Length == 2) Play(Find(actors, words[0]), words[1]);
    }

    /// <summary>On cuts to black at once (it hides actors being moved); off fades back in.</summary>
    public void Black(bool on)
    {
        if (!on) { Fade(0f, 0f); return; }
        if (black == null) MakeBlack();
        if (fading != null) StopCoroutine(fading);
        fading = null;
        black.alpha = 1f;
    }

    // ------------------------------------------------------------------ ending and skipping

    void Update()
    {
        if (!running) return;
        var engine = EngineBootstrap.Engine;
        if (fromEngine && (engine == null || engine.CurrentCutscene != cutsceneId)) { End(); return; }

        held = Input.GetKey(KeyCode.Backspace) ? held + Time.unscaledDeltaTime : 0f;
        if (held < skipHoldSeconds) return;
        held = 0f;
        foreach (var bridge in FindObjectsByType<FantacodeCutsceneBridge>(FindObjectsSortMode.None))
            if (bridge.Skip(cutsceneId)) break;
    }

    void End()
    {
        running = false;
        StopAllCoroutines();
        walking.Clear();
        fading = null;
        if (set != null) set.SetActive(false);
        if (black != null && black.alpha > 0f) Fade(0f, 1f);   // stays dark while the follow camera glides home
    }

    void OnDisable()
    {
        running = false;
        walking.Clear();
        fading = null;
        if (black != null) black.alpha = 0f;
        if (set != null) set.SetActive(false);
    }

    void OnGUI()
    {
        if (!running) return;
        var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight };
        var text = held > 0f ? "Skipping " + Mathf.RoundToInt(100f * held / skipHoldSeconds) + "%" : "Hold Backspace to skip";
        GUI.Label(new Rect(Screen.width - 260, 12, 248, 24), text, style);
    }

    // ------------------------------------------------------------------ helpers

    void Fade(float to, float wait)
    {
        if (black == null) MakeBlack();
        if (fading != null) StopCoroutine(fading);
        fading = StartCoroutine(FadeRoutine(to, wait));
    }

    IEnumerator FadeRoutine(float to, float wait)
    {
        if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
        while (!Mathf.Approximately(black.alpha, to))
        {
            black.alpha = Mathf.MoveTowards(black.alpha, to, Time.unscaledDeltaTime / 0.7f);
            yield return null;
        }
        fading = null;
    }

    // Drawn over the 3D picture but under every other canvas, so the dialogue box stays readable.
    void MakeBlack()
    {
        var go = new GameObject("CutsceneBlack", typeof(Canvas), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1;
        black = go.GetComponent<CanvasGroup>();
        black.alpha = 0f;
        black.blocksRaycasts = false;

        var image = new GameObject("Image", typeof(Image));
        image.transform.SetParent(go.transform, false);
        image.GetComponent<Image>().color = Color.black;
        var rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    IEnumerator WalkRoutine(Transform actor, Transform mark)
    {
        Play(actor, "Walk");
        while ((actor.position - mark.position).sqrMagnitude > 0.0025f)
        {
            Turn(actor, mark.position - actor.position);
            actor.position = Vector3.MoveTowards(actor.position, mark.position, walkSpeed * Time.unscaledDeltaTime);
            yield return null;
        }
        actor.SetPositionAndRotation(mark.position, mark.rotation);
        Play(actor, "Idle");
        walking.Remove(actor);
    }

    void StopWalking(Transform actor)
    {
        Coroutine routine;
        if (!walking.TryGetValue(actor, out routine)) return;
        if (routine != null) StopCoroutine(routine);
        walking.Remove(actor);
        Play(actor, "Idle");
    }

    static void Turn(Transform actor, Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) actor.rotation = Quaternion.LookRotation(direction);
    }

    static void Play(Transform actor, string state)
    {
        if (actor == null || !actor.gameObject.activeInHierarchy) return;
        var animator = actor.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(state)))
            animator.CrossFadeInFixedTime(state, 0.2f);
    }

    bool Pair(string text, List<Named> second, out Transform actor, out Transform other)
    {
        var words = text.Split(' ');
        actor = words.Length == 2 ? Find(actors, words[0]) : null;
        other = words.Length == 2 ? Find(second, words[1]) : null;
        if (actor != null && other != null) return true;
        Debug.LogWarning("ScriptedCutsceneStage: can't find '" + text + "'. Rebuild the cutscene from its script.", this);
        return false;
    }

    static Transform Find(List<Named> list, string name)
    {
        foreach (var n in list) if (n.name == name) return n.transform;
        return null;
    }
}
