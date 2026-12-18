using System.Collections.Generic;
using UnityEngine;

namespace JadedBelles.Trail
{
    /// <summary>
    /// Leaves a fading trail behind this object (the player, a carried item, anything that should be trackable).
    /// Everything that can follow trails finds them through TrailEmitter.Active.
    /// </summary>
    public class TrailEmitter : MonoBehaviour
    {
        [SerializeField] int capacity = 128;
        [Tooltip("Seconds a point of the trail lasts.")]
        [SerializeField] float lifetime = 20f;
        [Tooltip("Least distance between two points of the trail.")]
        [SerializeField] float spacing = 0.5f;
        [Tooltip("Lifts the trail off the ground, measured up from this object's pivot.")]
        [SerializeField] float heightOffset = 0.1f;
        [SerializeField] bool emitting = true;

        static readonly List<TrailEmitter> active = new List<TrailEmitter>();
        public static IReadOnlyList<TrailEmitter> Active { get { return active; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { active.Clear(); }

        /// <summary>The trail itself: query it to follow it.</summary>
        public TrailPath Path { get; private set; }

        /// <summary>Switch the trail on and off (for example only while sprinting, or while carrying something that smells).</summary>
        public bool Emitting { get { return emitting; } set { emitting = value; } }

        void Awake() { Path = new TrailPath(capacity, lifetime, spacing); }
        void OnEnable() { active.Add(this); }
        void OnDisable() { active.Remove(this); }

        void Update()
        {
            float now = Time.time;
            if (emitting)
            {
                Vector3 p = transform.position;
                Path.Record(p.x, p.y + heightOffset, p.z, now);
            }
            Path.Prune(now);
        }

        void OnDrawGizmosSelected()
        {
            if (Path == null) return;
            float now = Time.time;
            for (int i = 0; i < Path.Count; i++)
            {
                TrailPoint p = Path[i];
                float s = Path.Strength(i, now);
                Gizmos.color = new Color(1f, 0.85f, 0.2f, s);
                Gizmos.DrawSphere(new Vector3(p.X, p.Y, p.Z), 0.08f);
            }
        }
    }
}
