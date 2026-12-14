using UnityEngine;

/// <summary>Conditions that read the Animator, for transitions like "go back to Idle when the attack clip is over".</summary>
public static class AnimPredicates
{
    /// <summary>
    /// True once the given state has played to its end (the Animator's "has exit time"). It is false while the clip is still
    /// blending in, so a transition cannot fire off the previous clip's time. Use it for one-shot clips; a looping clip passes
    /// 1.0 every loop.
    /// </summary>
    public static IPredicate Finished(Animator animator, AnimState state, float normalizedTime = 1f)
    {
        return new FuncPredicate(() =>
        {
            if (animator.IsInTransition(state.Layer)) return false;
            var info = animator.GetCurrentAnimatorStateInfo(state.Layer);
            return info.shortNameHash == state.Hash && info.normalizedTime >= normalizedTime;
        });
    }
}
