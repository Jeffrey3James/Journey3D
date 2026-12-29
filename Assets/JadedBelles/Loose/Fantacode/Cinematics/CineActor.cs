using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// One performer in a cutscene. Clips are played with Playables over whatever the Animator Controller is doing, so no
/// controller states are needed. Position is moved on "mover", facing on "facer" (the player keeps those apart).
/// The owner calls Tick every frame and Release when the cutscene is over.
/// </summary>
public sealed class CineActor
{
    public readonly Transform mover;
    public readonly Transform facer;
    public readonly Animator animator;

    readonly bool hadRootMotion;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationPlayableOutput output;
    AnimationClipPlayable current, previous;
    bool loopCurrent, loopPrevious;
    float fade = 1f, fadeSeconds = 0.25f, weight;

    bool walking;
    Vector3 homePosition;
    Quaternion homeRotation;

    public CineActor(Transform mover, Transform facer, Animator animator)
    {
        this.mover = mover;
        this.facer = facer != null ? facer : mover;
        this.animator = animator;
        if (animator != null)
        {
            hadRootMotion = animator.applyRootMotion;
            animator.applyRootMotion = false;
        }
        homePosition = mover.position;
        homeRotation = this.facer.rotation;
    }

    /// <summary>Uses the character's Animator, adding one (with the avatar given) if the model has none.</summary>
    public static CineActor For(Transform root, Avatar fallback)
    {
        var a = root.GetComponentInChildren<Animator>(true);
        if (a == null)
        {
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var holder = skin != null ? skin.transform : root;
            while (holder != root && holder.parent != root) holder = holder.parent;
            a = holder.gameObject.AddComponent<Animator>();
        }
        if (a.avatar == null) a.avatar = fallback;
        return new CineActor(root, root, a);
    }

    public void Play(AnimationClip clip, bool loop, float blend = 0.25f)
    {
        if (clip == null || animator == null) return;
        if (!graph.IsValid())
        {
            graph = PlayableGraph.Create("Cine " + mover.name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            output = AnimationPlayableOutput.Create(graph, "Actor", animator);
            output.SetSourcePlayable(mixer);
            output.SetWeight(0f);
            graph.Play();
        }

        graph.Disconnect(mixer, 0);
        graph.Disconnect(mixer, 1);
        if (previous.IsValid()) previous.Destroy();
        previous = current;
        loopPrevious = loopCurrent;
        current = AnimationClipPlayable.Create(graph, clip);
        loopCurrent = loop;

        if (previous.IsValid()) graph.Connect(previous, 0, mixer, 0);
        graph.Connect(current, 0, mixer, 1);
        fadeSeconds = Mathf.Max(0.001f, blend);
        fade = previous.IsValid() ? 0f : 1f;
        Weights();
    }

    public void Tick(float dt)
    {
        if (!graph.IsValid()) return;
        fade = Mathf.Min(1f, fade + dt / fadeSeconds);
        weight = Mathf.Min(1f, weight + dt / 0.25f);
        output.SetWeight(weight);
        Weights();
        Wrap(current, loopCurrent);
        Wrap(previous, loopPrevious);
    }

    void Weights()
    {
        mixer.SetInputWeight(0, previous.IsValid() ? 1f - fade : 0f);
        mixer.SetInputWeight(1, previous.IsValid() ? fade : 1f);
    }

    static void Wrap(AnimationClipPlayable p, bool loop)
    {
        if (!p.IsValid()) return;
        var clip = p.GetAnimationClip();
        if (clip == null || clip.length <= 0f || p.GetTime() < clip.length) return;
        p.SetTime(loop ? p.GetTime() % clip.length : clip.length);
    }

    /// <summary>Hands the body back to the Animator Controller.</summary>
    public void StopClips()
    {
        if (graph.IsValid()) graph.Destroy();
        current = default(AnimationClipPlayable);
        previous = default(AnimationClipPlayable);
        weight = 0f;
    }

    public void Release(bool goHome)
    {
        StopClips();
        if (animator != null) animator.applyRootMotion = hadRootMotion;
        if (!goHome || mover == null) return;
        mover.position = homePosition;
        facer.rotation = homeRotation;
    }

    public void Face(Vector3 target)
    {
        var d = target - mover.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f) facer.rotation = Quaternion.LookRotation(d);
    }

    public IEnumerator Turn(Vector3 target, float seconds)
    {
        var d = target - mover.position;
        d.y = 0f;
        if (d.sqrMagnitude < 0.001f) yield break;
        var from = facer.rotation;
        var to = Quaternion.LookRotation(d);
        yield return Run(seconds, k => facer.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, k)));
    }

    /// <summary>Walks in a straight line at the current height, then settles into "idle" (or back to the controller).</summary>
    public IEnumerator Walk(Vector3 target, float speed, AnimationClip walk, AnimationClip idle)
    {
        target.y = mover.position.y;
        float distance = Vector3.Distance(mover.position, target);
        if (distance < 0.05f) yield break;
        yield return Turn(target, 0.25f);
        walking = true;
        Play(walk, true);
        var from = mover.position;
        yield return Run(distance / Mathf.Max(0.1f, speed), k => mover.position = Vector3.Lerp(from, target, k));
        Settle(idle);
    }

    /// <summary>Ends a walk that was cut off (or has arrived), so the walk clip doesn't keep looping on the spot.</summary>
    public void Settle(AnimationClip idle)
    {
        if (!walking) return;
        walking = false;
        if (idle != null) Play(idle, true); else StopClips();
    }

    public static IEnumerator Run(float seconds, System.Action<float> step)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            step(t / seconds);
            yield return null;
        }
        step(1f);
    }
}
