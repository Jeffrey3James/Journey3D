using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Put this in the cutscene scene, where the cutscene's first shot is. When FantacodeCutsceneBridge starts that
/// cutscene, the Bootstrap Main Camera glides from wherever the player had it to this pose, then the cutscene runs.
///
/// The pose comes from "Shot Camera" if you assign one (e.g. the camera the cutscene's first action uses),
/// otherwise from this object's own Transform (the camera looks along its blue/forward arrow).
/// </summary>
public sealed class CutsceneOpeningShot : MonoBehaviour {
  [Tooltip("The cutscene id this shot belongs to (same id gameplay uses, e.g. \"intro\"). Leave empty to use it for every cutscene in the scene.")]
  public string cutsceneId;

  [Tooltip("Optional. Take the pose and field of view from this camera instead of from this Transform.")]
  public Camera shotCamera;

  [Tooltip("Field of view at the shot. Ignored when Shot Camera is set.")]
  public float fieldOfView = 60f;

  [Tooltip("Seconds to glide from the player's camera to this shot. 0 cuts straight to it.")]
  [Min(0f)] public float blendSeconds = 1.5f;

  static readonly List<CutsceneOpeningShot> all = new List<CutsceneOpeningShot>();

  void OnEnable () { all.Add(this); }
  void OnDisable () { all.Remove(this); }

  public Vector3 Position { get { return shotCamera != null ? shotCamera.transform.position : transform.position; } }
  public Quaternion Rotation { get { return shotCamera != null ? shotCamera.transform.rotation : transform.rotation; } }
  public float Fov { get { return shotCamera != null ? shotCamera.fieldOfView : fieldOfView; } }

  /// <summary>The shot for this cutscene id: an exact id match first, then a shot with no id, else null.</summary>
  public static CutsceneOpeningShot For ( string id ) {
    CutsceneOpeningShot any = null;
    foreach(var s in all) {
      if(s == null) continue;
      if(s.cutsceneId == id) return s;
      if(string.IsNullOrEmpty(s.cutsceneId) && any == null) any = s;
    }
    return any;
  }

  void OnDrawGizmos () {
    Gizmos.color = new Color(1f, 0.8f, 0.2f);
    Gizmos.matrix = Matrix4x4.TRS(Position, Rotation, Vector3.one);
    Gizmos.DrawFrustum(Vector3.zero, Fov, 2f, 0.3f, 16f / 9f);
  }
}
