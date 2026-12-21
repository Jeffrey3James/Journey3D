using System.Collections.Generic;
using Characters;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Ocarina of Time style lock-on. Press to mark an enemy, press again to let go, cycle to change.
    /// The choice of target lives in LockOnSelector and the facing rule in PlayerCore3D; this finds enemies,
    /// draws the marker and points the camera. PlayerController3D adds it by itself.
    /// </summary>
    [DefaultExecutionOrder(-50)]   // sets the facing before PlayerController3D updates the core
    [RequireComponent(typeof(PlayerController3D))]
    public sealed class PlayerTargeting3D : MonoBehaviour
    {
        public float acquireRange = 15f;
        [Tooltip("Lock drops past this. Keep it above Acquire Range so it does not flicker at the edge.")]
        public float breakRange = 19f;
        [Range(10f, 180f)] public float acquireHalfAngle = 75f;
        public LayerMask sightBlockers = ~0;

        [Header("Marker")]
        public Color markerColor = new Color(1f, 0.82f, 0.15f);
        public float markerSize = 28f;
        public float markerHeight = 0.35f;

        public EnemyController3D Target { get; private set; }

        PlayerController3D player;
        Collider targetCollider;
        Texture2D marker;
        readonly List<EnemyController3D> enemies = new List<EnemyController3D>();
        readonly List<LockCandidate> candidates = new List<LockCandidate>();

        void Awake()
        {
            player = GetComponent<PlayerController3D>();
        }

        void Update()
        {
            var input = player.input;
            bool lockPressed = input != null && input.ConsumeLockOn();
            bool cyclePressed = input != null && input.ConsumeCycleTarget();

            var engine = EngineBootstrap.Engine;
            if (player.Core.State == PlayerState.Dead || (engine != null && engine.Conversation.Active)) { Release(); return; }
            bool menu = PlayerInputSource3D.MenuOpen || (engine != null && (engine.UiBlocking || engine.InteractionBusy));

            // The target died, was pooled, or got too far away. A death moves on to another enemy.
            if (!ReferenceEquals(Target, null))
            {
                if (Target == null || Target.Dead || !Target.isActiveAndEnabled) { Release(); Acquire(180f); }
                else if (FlatDistance(Target) > breakRange) Release();
            }

            if (!menu)
            {
                if (lockPressed)
                {
                    if (Target != null) Release();
                    else Acquire(acquireHalfAngle);
                }
                else if (cyclePressed && Target != null) Cycle();
            }

            if (Target != null)
            {
                Vector3 to = Target.transform.position - transform.position;
                player.Core.SetFocus(to.x, to.z);
            }
        }

        void Acquire(float halfAngle)
        {
            Gather();
            float yaw = player.cameraRig != null ? player.cameraRig.Yaw : Rig() != null ? Rig().Yaw : player.Core.YawDegrees;
            int i = LockOnSelector.PickInitial(candidates, transform.position.x, transform.position.z, yaw, acquireRange, halfAngle);
            if (i >= 0) Lock(enemies[i]);
        }

        void Cycle()
        {
            Gather();
            // The current target stays in the list even if it has ducked behind something, so the order holds.
            int current = enemies.IndexOf(Target);
            if (current < 0) { current = enemies.Count; Add(Target); }
            int i = LockOnSelector.Next(candidates, transform.position.x, transform.position.z, current);
            Lock(enemies[i]);
        }

        // Only runs on a button press or a kill, so a scene search is cheap enough.
        void Gather()
        {
            enemies.Clear();
            candidates.Clear();
#if UNITY_2023_1_OR_NEWER
            var all = FindObjectsByType<EnemyController3D>(FindObjectsSortMode.None);
#else
            var all = FindObjectsOfType<EnemyController3D>();
#endif
            foreach (var e in all)
                if (!e.Dead && e.isActiveAndEnabled && FlatDistance(e) <= acquireRange && CanSee(e)) Add(e);
        }

        void Add(EnemyController3D e)
        {
            enemies.Add(e);
            candidates.Add(new LockCandidate(e.transform.position.x, e.transform.position.z));
        }

        // Walls block the lock; the player and other enemies do not.
        bool CanSee(EnemyController3D e)
        {
            Vector3 from = transform.position + Vector3.up * 1.4f;
            var col = e.GetComponentInChildren<Collider>();
            Vector3 to = col != null ? col.bounds.center : e.transform.position + Vector3.up;
            Vector3 dir = to - from;
            foreach (var hit in Physics.RaycastAll(from, dir.normalized, dir.magnitude, sightBlockers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit.collider.GetComponentInParent<EnemyController3D>() != null) continue;
                return false;
            }
            return true;
        }

        float FlatDistance(EnemyController3D e)
        {
            Vector3 d = e.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        ThirdPersonCamera Rig()
        {
            if (player.cameraRig != null) return player.cameraRig;
            return Camera.main != null ? Camera.main.GetComponent<ThirdPersonCamera>() : null;
        }

        void Lock(EnemyController3D e)
        {
            Target = e;
            targetCollider = e.GetComponentInChildren<Collider>();
            var rig = Rig();
            if (rig != null) rig.lockTarget = e.transform;
        }

        public void Release()
        {
            Target = null;
            targetCollider = null;
            if (player == null) return;
            player.Core.ClearFocus();
            var rig = Rig();
            if (rig != null) rig.lockTarget = null;
        }

        void OnDisable() { Release(); }

        void OnDestroy() { if (marker != null) Destroy(marker); }

        // A bobbing downward arrow over the target's head.
        void OnGUI()
        {
            if (Target == null || Event.current.type != EventType.Repaint || PlayerInputSource3D.MenuOpen) return;
            var engine = EngineBootstrap.Engine;
            var cam = Camera.main;
            if (cam == null || (engine != null && engine.UiBlocking)) return;

            Vector3 head = Target.transform.position;
            head.y = (targetCollider != null ? targetCollider.bounds.max.y : head.y + 1.8f) + markerHeight;
            Vector3 screen = cam.WorldToScreenPoint(head);
            if (screen.z <= 0f) return;

            if (marker == null) marker = MakeArrow(32);
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 4f;
            var rect = new Rect(screen.x - markerSize * 0.5f, Screen.height - screen.y - markerSize + bob, markerSize, markerSize);
            var old = GUI.color;
            GUI.color = markerColor;
            GUI.DrawTexture(rect, marker);
            GUI.color = old;
        }

        static Texture2D MakeArrow(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)          // y = 0 is the bottom: the tip
                for (int x = 0; x < size; x++)
                {
                    bool inside = Mathf.Abs(x - (size - 1) * 0.5f) <= y * 0.5f;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            tex.Apply();
            return tex;
        }
    }
}
