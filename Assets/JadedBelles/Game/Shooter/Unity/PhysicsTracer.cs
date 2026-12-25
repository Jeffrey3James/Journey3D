using System.Collections.Generic;
using Game.Shooter;
using UnityEngine;

namespace GameUnity.Shooter
{
    /// <summary>
    /// The shooter's "what does this shot cross?", answered with real 3D physics casts. Walls are any solid collider that is
    /// not a target. Triggers are ignored unless they are hitboxes. The shooter's own colliders and its allies are skipped.
    /// </summary>
    public sealed class PhysicsTracer : ITracer
    {
        readonly Transform self;
        public LayerMask mask = Physics.DefaultRaycastLayers;

        public PhysicsTracer(Transform self) { this.self = self; }

        public void Trace(Vec3 from, Vec3 to, float radius, List<TraceHit> results)
        {
            Vector3 a = from.ToUnity(), b = to.ToUnity();
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.0001f) return;
            var dir = d / len;

            var hits = radius > 0f
                ? Physics.SphereCastAll(a, radius, dir, len, mask, QueryTriggerInteraction.Collide)
                : Physics.RaycastAll(a, dir, len, mask, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));

            foreach (var h in hits)
            {
                var col = h.collider;
                if (col.transform.IsChildOf(self)) continue;
                var box = col.GetComponent<Hitbox>();
                if (col.isTrigger && box == null) continue;

                var body = col.GetComponentInParent<DamageableBehaviour>();
                var target = body != null ? body.Damageable : null;
                if (target == null && col.isTrigger) continue;
                if (target != null && (!target.IsAlive || target.Team == CombatWorld.TeamPlayer)) continue;
                if (target != null && results.Exists(r => r.Target == target)) continue;   // one entry per target

                // A cast that starts inside a collider reports distance 0 and no point.
                var point = h.distance <= 0f ? a : h.point;
                results.Add(new TraceHit
                {
                    Distance = h.distance,
                    Point = point.ToShooter(),
                    Target = target,
                    Multiplier = target != null ? BestMultiplier(body, col, new Ray(a, dir), len) : 1f,
                    Anchor = col
                });
            }
        }

        // The body capsule surrounds the head, so it is crossed first. Look for a hitbox further along the same line.
        static float BestMultiplier(DamageableBehaviour body, Collider first, Ray ray, float length)
        {
            var own = first.GetComponent<Hitbox>();
            float best = own != null ? own.multiplier : 1f;
            foreach (var box in body.GetComponentsInChildren<Hitbox>())
            {
                var c = box.GetComponent<Collider>();
                RaycastHit unused;
                if (c != null && c.enabled && box.multiplier > best && c.Raycast(ray, out unused, length + 1f)) best = box.multiplier;
            }
            return best;
        }
    }

    public static class Vec3Unity
    {
        public static Vector3 ToUnity(this Vec3 v) { return new Vector3(v.X, v.Y, v.Z); }
        public static Vec3 ToShooter(this Vector3 v) { return new Vec3(v.x, v.y, v.z); }
    }
}
