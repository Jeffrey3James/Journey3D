using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Orbit camera for the 3D controller. Put it on your camera (not parented to the player).
    /// Look input turns it around the target; Yaw is what PlayerController3D uses to make movement camera-relative.
    /// A sphere cast pulls the camera in front of walls. With no target set it uses EngineBootstrap.player.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public PlayerInputSource3D input;
        public Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Orbit")]
        public float distance = 5f;
        public float minPitch = -25f;
        public float maxPitch = 70f;
        public float startYaw = 0f;
        public float startPitch = 20f;

        [Header("Feel")]
        [Range(0f, 30f)] public float followSmoothing = 14f;
        public float collisionRadius = 0.3f;
        public LayerMask obstructions = ~0;

        public float Yaw { get { return yaw; } }

        float yaw, pitch;
        Vector3 focus;

        void Start()
        {
            yaw = startYaw;
            pitch = startPitch;

            if (target == null)
            {
#if UNITY_2023_1_OR_NEWER
                var boot = FindFirstObjectByType<EngineBootstrap>();
#else
                var boot = FindObjectOfType<EngineBootstrap>();
#endif
                if (boot != null) target = boot.player;
            }
            if (input == null && target != null) input = target.GetComponentInParent<PlayerInputSource3D>();
            if (target != null) focus = target.position + targetOffset;
        }

        void LateUpdate()
        {
            if (target == null) return;

            if (input != null)
            {
                Vector2 look = input.ReadLook();
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            }

            Vector3 want = target.position + targetOffset;
            focus = followSmoothing <= 0f ? want : Vector3.Lerp(focus, want, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            float dist = distance;
            RaycastHit hit;
            if (Physics.SphereCast(focus, collisionRadius, back, out hit, distance, obstructions, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.3f, hit.distance);

            transform.SetPositionAndRotation(focus + back * dist, rot);
        }
    }
}
