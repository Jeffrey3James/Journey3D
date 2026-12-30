using System.Collections;
using FC_CutsceneSystem;
using GameUnity;
using UnityEngine;

/// <summary>
/// Animates "bandit_ambush" line by line: two bandits close in, a third creeps up behind, the player reaches for the axe,
/// takes a blow and drops. Set up with Tools > Journey To The End > Set Up Ambush Animations.
/// Lines are counted from the start of the graph, so adding or removing one shifts the staging.
/// </summary>
public sealed class AmbushCinematics : MonoBehaviour
{
    public Transform cast;          // children in order: front bandit, side bandit, the one behind
    public AnimationClip walk, idle, threaten, strike, fall;
    [Tooltip("Seconds between the swing starting and the player going down.")]
    public float hitDelay = 0.45f;

    CutsceneGraph graph;
    CineActor hero, front, side, rear;
    CineReach reach;
    PlayerController3D controller;
    CharacterController cc;
    bool playing, controllerWasEnabled, ccWasEnabled;
    int shownLine = -1;

    void Update()
    {
        if (graph == null) graph = CineGraph.Find("bandit_ambush");
        if (!playing)
        {
            // Wait for the graph to have shown the bandits.
            if (graph != null && graph.IsExecuting && cast != null && cast.gameObject.activeInHierarchy) Begin();
            return;
        }

        float dt = Time.unscaledDeltaTime;
        hero?.Tick(dt);
        front?.Tick(dt);
        side?.Tick(dt);
        rear?.Tick(dt);

        int line = CineGraph.Line(graph);
        if (line < 0 || line == shownLine) return;
        shownLine = line;
        StopAllCoroutines();
        front.Settle(idle);
        side.Settle(idle);
        rear.Settle(idle);
        Stage(line);
    }

    void LateUpdate()
    {
        if (!playing) return;
        if (graph == null || !graph.IsExecuting) { End(); return; }
        // The graph hides the bandits as the last line starts; keep them up so the blow is seen.
        if (shownLine >= 5 && !cast.gameObject.activeSelf) cast.gameObject.SetActive(true);
    }

    void OnDisable() { End(); }

    void Begin()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || cast.childCount < 3) return;

        controller = player.GetComponent<PlayerController3D>();
        if (controller != null) { controllerWasEnabled = controller.enabled; controller.enabled = false; }
        cc = player.GetComponent<CharacterController>();
        if (cc != null) { ccWasEnabled = cc.enabled; cc.enabled = false; }

        var body = controller != null && controller.modelRoot != null ? controller.modelRoot : player.transform;
        var animator = player.GetComponentInChildren<Animator>();
        hero = new CineActor(player.transform, body, animator);
        if (animator != null)
        {
            reach = animator.GetComponent<CineReach>();
            if (reach == null) reach = animator.gameObject.AddComponent<CineReach>();
            reach.weight = 0f;
        }

        front = CineActor.For(cast.GetChild(0), null);
        side = CineActor.For(cast.GetChild(1), null);
        rear = CineActor.For(cast.GetChild(2), null);
        hero.Face(front.mover.position);
        if (idle != null) hero.Play(idle, true);
        shownLine = -1;
        playing = true;
    }

    void Stage(int line)
    {
        var p = hero.mover.position;
        var f = hero.facer.forward;
        var r = hero.facer.right;

        switch (line)
        {
            case 0:     // they step out onto the road
                StartCoroutine(front.Walk(p + f * 3.5f, 1.2f, walk, idle));
                StartCoroutine(side.Walk(p + f * 3f + r * 2f, 1.2f, walk, idle));
                break;
            case 1:
                front.Face(p);
                side.Face(p);
                front.Play(threaten, false);
                break;
            case 2:
                StartCoroutine(front.Walk(p + f * 2.2f, 0.8f, walk, idle));
                break;
            case 3:
                side.Play(threaten, false);
                StartCoroutine(rear.Walk(p - f * 3f, 0.8f, walk, idle));
                break;
            case 4:     // the reach, and the boot behind
                StartCoroutine(rear.Walk(p - f * 1.1f, 1.4f, walk, idle));
                StartCoroutine(ReachForAxe());
                break;
            case 5:
                StartCoroutine(Blow());
                break;
        }
    }

    IEnumerator ReachForAxe()
    {
        if (reach == null) yield break;
        var shoulder = hero.animator.GetBoneTransform(HumanBodyBones.RightShoulder);
        if (shoulder == null) yield break;
        reach.target = shoulder.position - hero.facer.forward * 0.2f + Vector3.up * 0.2f;
        yield return CineActor.Run(0.9f, k => reach.weight = Mathf.SmoothStep(0f, 1f, k));
    }

    IEnumerator Blow()
    {
        var at = hero.mover.position - hero.facer.forward * 1.1f;
        at.y = rear.mover.position.y;
        rear.mover.position = at;       // in place even if the last line was clicked past
        rear.Face(hero.mover.position);
        rear.Play(strike, false, 0.1f);
        yield return new WaitForSecondsRealtime(hitDelay);
        if (reach != null) reach.weight = 0f;
        hero.Play(fall, false, 0.1f);
    }

    void End()
    {
        if (!playing) return;
        playing = false;
        StopAllCoroutines();
        if (reach != null) reach.weight = 0f;
        hero?.Release(false);
        front?.Release(true);
        side?.Release(true);
        rear?.Release(true);
        hero = front = side = rear = null;
        if (cast != null) cast.gameObject.SetActive(false);
        if (cc != null) cc.enabled = ccWasEnabled;
        if (controller != null) controller.enabled = controllerWasEnabled;
    }
}
