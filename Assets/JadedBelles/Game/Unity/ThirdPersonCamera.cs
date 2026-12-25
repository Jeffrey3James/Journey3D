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

        public float Yaw { get { return yaw; } }

        // ---- set by the shooter module; the defaults leave the orbit camera as it was
        [System.NonSerialized] public bool firstPerson;
        [System.NonSerialized] public bool freeAim;                 // wider up/down range, for aiming
        [System.NonSerialized] public float eyeHeight = 1.62f;
        [System.NonSerialized] public Vector2 shoulderOffset;       // x = right, y = up
        [System.NonSerialized] public float distanceScale = 1f;
        [System.NonSerialized] public float fovOverride;            // 0 = the camera's own
        bool fovChanged;

        /// <summary>Recoil: kicks the view up and sideways, in degrees.</summary>
        public void Kick(float up, float right) { pitch -= up; yaw += right; }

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

            if (lockTarget != null)
            {
                Vector3 to = lockTarget.position - target.position;
                float k = 1f - Mathf.Exp(-lockSmoothing * Time.deltaTime);
                if (to.x * to.x + to.z * to.z > 0.25f) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, k);
                float wantPitch = lockPitch;
                if (firstPerson)   // from the eyes, look right at the target
                {
                    float height = lockTarget.position.y + 1f - (target.position.y + eyeHeight);
                    wantPitch = -Mathf.Atan2(height, Mathf.Sqrt(to.x * to.x + to.z * to.z)) * Mathf.Rad2Deg;
                }
                pitch = Mathf.Lerp(pitch, wantPitch, k);
            }
            else if (input != null)
            {
                Vector2 look = input.ReadLook();
                yaw += look.x;
                float lo = firstPerson ? -80f : freeAim ? Mathf.Min(minPitch, -60f) : minPitch;
                float hi = firstPerson ? 80f : maxPitch;
                pitch = Mathf.Clamp(pitch - look.y, lo, hi);
            }

            Vector3 want = target.position + targetOffset;
            focus = followSmoothing <= 0f ? want : Vector3.Lerp(focus, want, 1f - Mathf.Exp(-followSmoothing * Time.deltaTime));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pos;
            if (firstPerson) pos = target.position + Vector3.up * eyeHeight;
            else
            {
                // Over the shoulder: slide the pivot sideways first (stopping at walls), then pull back from there.
                Vector3 pivot = focus;
                Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right * shoulderOffset.x + Vector3.up * shoulderOffset.y;
                float reach = side.magnitude;
                RaycastHit hit;
                if (reach > 0.001f)
                {
                    if (Physics.SphereCast(focus, collisionRadius, side / reach, out hit, reach, obstructions, QueryTriggerInteraction.Ignore))
                        reach = hit.distance;
                    pivot = focus + side.normalized * reach;
                }

                Vector3 back = rot * Vector3.back;
                float boom = distance * distanceScale;
                float dist = boom;
                if (Physics.SphereCast(pivot, collisionRadius, back, out hit, boom, obstructions, QueryTriggerInteraction.Ignore))
                    dist = Mathf.Max(0.3f, hit.distance);
                pos = pivot + back * dist;
            }

            if (cam != null && !blending && (fovOverride > 0f || fovChanged))
            {
                float goal = fovOverride > 0f ? fovOverride : baseFov;
                cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, goal, 120f * Time.deltaTime);
                fovChanged = fovOverride > 0f || !Mathf.Approximately(cam.fieldOfView, baseFov);
            }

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
