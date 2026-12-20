using Game.Abilities;
using Game.Core;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// "Can I see it?" for abilities: a line from caster to target that only walls and props block.
    /// Characters (anything with a DamageableBehaviour above the collider) and trigger volumes never block, so an enemy
    /// standing in front of another does not hide it. Works in 2D and 3D by CombatWorld.Is3D.
    /// </summary>
    public sealed class PhysicsLineOfSight : ILineOfSight
    {
        /// <summary>3D only: height above the ground plane the line is drawn at (roughly eye level).</summary>
        public float Height = 1f;
        public LayerMask BlockingLayers = ~0;

        public bool HasLine(Vec2 from, Vec2 to)
        {
            return CombatWorld.Is3D ? Clear3D(from, to) : Clear2D(from, to);
        }

        bool Clear2D(Vec2 from, Vec2 to)
        {
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            var hits = Physics2D.LinecastAll(a, b, BlockingLayers);
            for (int i = 0; i < hits.Length; i++)
                if (Blocks(hits[i].collider)) return false;
            return true;
        }

        bool Clear3D(Vec2 from, Vec2 to)
        {
            var a = new Vector3(from.X, Height, from.Y);
            var b = new Vector3(to.X, Height, to.Y);
            var d = b - a;
            float dist = d.magnitude;
            if (dist < 0.001f) return true;
            var hits = Physics.RaycastAll(a, d / dist, dist, BlockingLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
                if (Blocks(hits[i].collider)) return false;
            return true;
        }

        static bool Blocks(Collider2D c)
        {
            return c != null && !c.isTrigger && c.GetComponentInParent<DamageableBehaviour>() == null;
        }

        static bool Blocks(Collider c)
        {
            return c != null && !c.isTrigger && c.GetComponentInParent<DamageableBehaviour>() == null;
        }
    }
}
