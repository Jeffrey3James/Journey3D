using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Smoothly follows a target on X/Y and keeps the camera's own Z. Put it on your camera.
    /// With no target set it uses EngineBootstrap.player.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset;

        [Tooltip("Higher = tighter follow. 0 snaps exactly to the target.")]
        [Range(0f, 30f)] public float smoothing = 8f;

        public bool snapOnStart = true;

        float z;

        void Start()
        {
            z = transform.position.z;
            if (target == null)
            {
#if UNITY_2023_1_OR_NEWER
                var boot = FindFirstObjectByType<EngineBootstrap>();
#else
                var boot = FindObjectOfType<EngineBootstrap>();
#endif
                if (boot != null) target = boot.player;
            }
            if (snapOnStart) Snap();
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector2 want = (Vector2)target.position + offset;
            Vector2 cur = transform.position;
            Vector2 next = smoothing <= 0f ? want : Vector2.Lerp(cur, want, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
            transform.position = new Vector3(next.x, next.y, z);
        }

        public void Snap()
        {
            if (target == null) return;
            Vector2 p = (Vector2)target.position + offset;
            transform.position = new Vector3(p.x, p.y, z);
        }
    }
}
