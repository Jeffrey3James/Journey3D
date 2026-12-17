using StroTheGoat.Senses;
using UnityEngine;

namespace StroTheGoat.Vision
{
    /// <summary>
    /// The eyes. Put it on anything that should see (guards, enemies), next to its BrainHost. Every frame it asks CanSee(target):
    /// in range, inside the view cone (it looks along the object's forward), and no obstacle in between. While the answer is yes
    /// it reports a Sight stimulus at the target.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class VisionSensor : SensorBase, ILineOfSight
    {
        [SerializeField] VisionProfile profile = new VisionProfile();
        [Tooltip("Layers that block sight (walls, doors, crates). Not the player's layer.")]
        [SerializeField] LayerMask obstacleMask;
        [SerializeField] float eyeHeight = 1.5f;
        [Tooltip("Where on the target it looks at, measured up from the target's pivot.")]
        [SerializeField] float targetEyeHeight = 1.6f;

        public VisionProfile Profile => profile;
        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

        public override StimulusKind Kind => StimulusKind.Sight;

        protected override void Sense()
        {
            Transform t = Target;
            if (t == null || !CanSee(t)) return;
            Vector3 aim = t.position + Vector3.up * targetEyeHeight;
            Emit(new Stimulus(StimulusKind.Sight, aim.x, aim.y, aim.z, 1f));
        }

        public bool CanSee(Transform target)
        {
            if (target == null) return false;
            Vector3 eye = EyePosition;
            Vector3 aim = target.position + Vector3.up * targetEyeHeight;
            Vector3 f = transform.forward;
            return Sight.Sees(profile, this, eye.x, eye.y, eye.z, f.x, f.y, f.z, aim.x, aim.y, aim.z);
        }

        public bool IsBlocked(float fx, float fy, float fz, float tx, float ty, float tz)
        {
            return Physics.Linecast(new Vector3(fx, fy, fz), new Vector3(tx, ty, tz), obstacleMask, QueryTriggerInteraction.Ignore);
        }

        void OnDrawGizmosSelected()
        {
            Vector3 eye = EyePosition;
            float half = profile.ViewAngle * 0.5f;
            Gizmos.color = Color.cyan;
            Vector3 prev = eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * profile.ViewDistance;
            Gizmos.DrawLine(eye, prev);
            const int segments = 24;
            for (int i = 1; i <= segments; i++)
            {
                float a = -half + profile.ViewAngle * i / segments;
                Vector3 next = eye + Quaternion.Euler(0f, a, 0f) * transform.forward * profile.ViewDistance;
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
            Gizmos.DrawLine(eye, prev);
        }
    }
}
