using UnityEngine;

/// <summary>
/// Puts a Humanoid character's right hand on a world point, on top of whatever clip is playing (two-bone IK done after
/// animation, so no authored reach clip and no IK pass on the controller are needed). Weight 0 = leave the arm alone.
/// </summary>
public sealed class CineReach : MonoBehaviour
{
    public Vector3 target;
    [Range(0f, 1f)] public float weight;

    Animator animator;

    void LateUpdate()
    {
        if (weight <= 0f) return;
        if (animator == null) animator = GetComponent<Animator>();
        if (animator == null || !animator.isHuman) return;

        var upper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (upper == null || lower == null || hand == null) return;

        var goal = Vector3.Lerp(hand.position, target, weight);
        var ab = lower.position - upper.position;
        var bc = hand.position - lower.position;
        float a = ab.magnitude, b = bc.magnitude;
        float d = Mathf.Clamp(Vector3.Distance(upper.position, goal), Mathf.Abs(a - b) + 0.001f, (a + b) * 0.999f);

        var axis = Vector3.Cross(ab, bc);
        if (axis.sqrMagnitude < 0.000001f) axis = Vector3.Cross(ab, Vector3.up);
        float wanted = 180f - Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
        lower.rotation = Quaternion.AngleAxis(wanted - Vector3.Angle(ab, bc), axis.normalized) * lower.rotation;
        upper.rotation = Quaternion.FromToRotation(hand.position - upper.position, goal - upper.position) * upper.rotation;
    }
}
