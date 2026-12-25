using UnityEngine;

/// <summary>Plays idle or walk from how fast the object is really moving, so it works with any mover.</summary>
public sealed class CityAnimator : MonoBehaviour {
  public Animator animator;
  [Tooltip("Ground speed the walk clip was made for.")]
  public float walkClipSpeed = 1.4f;
  public bool fidgets = true;

  Vector3 last;
  float speed, nextFidget;

  void OnEnable () {
    last = transform.position;
    nextFidget = Time.time + Random.Range(4f, 14f);
    if (animator == null) animator = GetComponentInChildren<Animator>();
    if (animator != null) {
      animator.applyRootMotion = false;
      animator.Play("Idle", 0, Random.value);   // so a crowd does not breathe in step
    }
  }

  void Update () {
    if (animator == null || Time.deltaTime <= 0f) return;
    var move = transform.position - last;
    last = transform.position;
    move.y = 0f;
    speed = Mathf.Lerp(speed, move.magnitude / Time.deltaTime, 10f * Time.deltaTime);
    animator.SetFloat("Speed", speed);
    animator.speed = speed > 0.15f ? Mathf.Clamp(speed / walkClipSpeed, 0.6f, 1.8f) : 1f;

    if (fidgets && speed <= 0.15f && Time.time >= nextFidget) {
      nextFidget = Time.time + Random.Range(8f, 20f);
      animator.SetTrigger("Fidget");
    }
  }
}
