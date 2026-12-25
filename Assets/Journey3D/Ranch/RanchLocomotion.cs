using UnityEngine;

/// <summary>Feeds an Animator's "Speed" from how fast the object is really moving, so walkers walk and standers idle.</summary>
public sealed class RanchLocomotion : MonoBehaviour {
  public Animator animator;
  static readonly int Speed = Animator.StringToHash("Speed");
  Vector3 last;

  void OnEnable () {
    last = transform.position;
    if (animator == null) animator = GetComponentInChildren<Animator>();
  }

  void LateUpdate () {
    if (animator == null || Time.deltaTime <= 0f) return;
    var moved = transform.position - last;
    moved.y = 0f;
    last = transform.position;
    animator.SetFloat(Speed, moved.magnitude / Time.deltaTime, 0.1f, Time.deltaTime);
  }
}
