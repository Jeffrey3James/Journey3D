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

        [Header("Target lock")]
        public float lockPitch = 18f;
        [Range(1f, 30f)] public float lockSmoothing = 8f;
        /// <summary>Set by PlayerTargeting3D. While set, the camera swings behind the player to look at it.</summary>
        [System.NonSerialized] public Transform lockTarget;

        /// <summary>Set by LocalCoop to frame everyone. Zero in single player.</summary>
        [System.NonSerialized] public Vector3 groupOffset;
        [System.NonSerialized] public float groupDistance;

        [Header("Party view (set by LocalCoop)")]
        public float partyDistance = 11f;
        public float partyPitch = 48f;
        /// <summary>High fixed-angle view: it can be turned, not tilted, and lock-on does not swing it.</summary>
        [System.NonSerialized] public bool partyView;

        public float Yaw { get { return yaw; } }

        float yaw, pitch;
        Vector3 focus;

        // Blend-in after a cutscene: starts at the cutscene's last shot and eases into the normal follow pose.
        Camera cam;
        float baseFov;
        bool blending;
        Vector3 blendFromPos;
        Quaternion blendFromRot;
        float blendFromFov, blendTime, blendLength;

        /// <summary>
        /// Call right before re-enabling this component: the camera starts at the given pose and eases back to the
        /// normal follow pose over <paramref name="seconds"/>. Used by FantacodeCutsceneBridge after a cutscene.
        /// </summary>
        public void BeginBlendFrom(Vector3 position, Quaternion rotation, float fov, float seconds)
        {
            if (seconds <= 0f) { blending = false; if (cam != null) cam.fieldOfView = baseFov; return; }
            blending = true;
            blendFromPos = position;
            blendFromRot = rotation;
            blendFromFov = fov;
            blendTime = 0f;
            blendLength = seconds;
        }

        void Start()
        {
            yaw = startYaw;
            pitch = startPitch;
            cam = GetComponent<Camera>();
            if (cam != null) baseFov = cam.fieldOfView;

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

            if (partyView)
            {
                if (input != null) yaw += input.ReadLook().x;
                pitch = partyPitch;
            }
            else if (lockTarget != null)
            {
                Vector3 to = lockTarget.position - target.position;
                float k = 1f - Mathf.Exp(-lockSmoothing * Time.deltaTime);
                if (to.x * to.x + to.z * to.z > 0.25f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, k);
                pitch = Mathf.Lerp(pitch, lockPitch, k);
            }
            else if (input != null)
            {
                Vector2 look = input.ReadLook();
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
            }

            Vector3 want = target.position + targetOffset + groupOffset;
            focus = followSmoothing <= 0f ? want : Vector3.Lerp(focus, want, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            float dist = (partyView ? partyDistance : distance) + groupDistance;
            RaycastHit hit;
            if (Physics.SphereCast(focus, collisionRadius, back, out hit, dist, obstructions, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(partyView ? 6f : 0.3f, hit.distance);   // party view never crowds the heroes

            Vector3 pos = focus + back * dist;

            if (blending)
            {
                blendTime += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(blendTime / blendLength));
                pos = Vector3.Lerp(blendFromPos, pos, k);
                rot = Quaternion.Slerp(blendFromRot, rot, k);
                if (cam != null) cam.fieldOfView = Mathf.Lerp(blendFromFov, baseFov, k);
                if (k >= 1f) blending = false;
            }

            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
