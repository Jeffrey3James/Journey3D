using GameUnity;
using UnityEngine;

/// <summary>
/// Walks a smooth closed loop (Catmull-Rom) through its points. Stops to face the player when they come close, and during
/// conversations and menus. The points are in the parent's space, so the city can be moved.
/// </summary>
public sealed class SplineWalker : MonoBehaviour {
  public Vector3[] points;
  public float speed = 1.2f;
  [Tooltip("Wait here for Pause Seconds after every this many points. 0 = never stop.")]
  public int pauseEvery = 0;
  public float pauseSeconds = 2.5f;
  public float noticeRange = 2.2f;
  public float turnSpeed = 360f;

  int segment;
  float t, waiting;

  Vector3 World (int i) {
    var p = points[((i % points.Length) + points.Length) % points.Length];
    return transform.parent != null ? transform.parent.TransformPoint(p) : p;
  }

  static Vector3 Curve (Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) {
    return 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u * u + (3f * b - a - 3f * c + d) * u * u * u);
  }

  Vector3 At (int s, float u) { return Curve(World(s - 1), World(s), World(s + 1), World(s + 2), u); }

  void Update () {
    if (points == null || points.Length < 3) return;
    var e = EngineBootstrap.Engine;
    if (e != null && (e.UiBlocking || e.Conversation.Active)) return;

    var player = EngineBootstrap.Instance != null ? EngineBootstrap.Instance.player : null;
    if (player != null) {
      var to = player.position - transform.position;
      to.y = 0f;
      if (to.sqrMagnitude < noticeRange * noticeRange) { Face(to); return; }
    }
    if (waiting > 0f) { waiting -= Time.deltaTime; return; }

    // Advance by distance: the curve's local length per unit of t turns metres into t.
    float per = Mathf.Max(0.5f, Vector3.Distance(At(segment, t), At(segment, t + 0.01f)) * 100f);
    t += speed * Time.deltaTime / per;
    if (t >= 1f) {
      t -= 1f;
      segment = (segment + 1) % points.Length;
      if (pauseEvery > 0 && segment % pauseEvery == 0) waiting = pauseSeconds;
    }
    var next = At(segment, t);
    var dir = next - transform.position;
    dir.y = 0f;
    transform.position = next;
    Face(dir);
  }

  void Face (Vector3 dir) {
    if (dir.sqrMagnitude < 0.000001f) return;
    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
  }

  void OnDrawGizmos () {
    if (points == null || points.Length < 3) return;
    Gizmos.color = Color.cyan;
    var from = At(0, 0f);
    for (int s = 0; s < points.Length; s++)
      for (int i = 1; i <= 10; i++) {
        var to = At(s, i / 10f);
        Gizmos.DrawLine(from, to);
        from = to;
      }
  }
}
