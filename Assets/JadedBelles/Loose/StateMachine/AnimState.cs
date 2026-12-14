using UnityEngine;

/// <summary>
/// One state per animation clip, so the state machine replaces the transition lines in the Animator window.
/// Keep an Animator Controller with one state per clip and NO transitions between them; this plays the clip when the state is entered.
///
///   var idle = new AnimState(animator, "Idle");
///   var run  = new AnimState(animator, "Run");
///   var hit  = new AnimState(animator, "Hit");
///   machine.AddTransition(idle, run, new FuncPredicate(() => speed > 0.1f));
///   machine.AddTransition(run, idle, new FuncPredicate(() => speed <= 0.1f));
///   machine.AddAnyTransition(hit, new FuncPredicate(() => tookHit));
///   machine.AddTransition(hit, idle, AnimPredicates.Finished(animator, hit));
///   machine.SetState(idle);
///
/// Call machine.Update() / FixedUpdate() from your MonoBehaviour.
/// </summary>
public class AnimState : IState
{
    private readonly Animator animator;
    private readonly int hash;
    private readonly float fade;
    private readonly int layer;

    public string StateName { get; }

    /// <summary>The Animator state's name hash (what AnimPredicates.Finished compares against).</summary>
    public int Hash => hash;
    public int Layer => layer;

    /// <param name="clip">The name of the state in the Animator Controller.</param>
    /// <param name="fade">Seconds to blend from the previous clip.</param>
    public AnimState(Animator animator, string clip, float fade = 0.1f, int layer = 0)
    {
        this.animator = animator;
        StateName = clip;
        hash = Animator.StringToHash(clip);
        this.fade = fade;
        this.layer = layer;
    }

    public void OnEnter() => animator.CrossFadeInFixedTime(hash, fade, layer);
    public void Update() { }
    public void FixedUpdate() { }
    public void OnExit() { }
}
