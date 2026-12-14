using System;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>
    /// Base class of every brain. A brain is pure C#: give it a BrainContext each frame, get a BrainCommand back.
    /// Subclass it and override OnThink to write your own, or combine brains (EnemyBrain does exactly that).
    /// </summary>
    public abstract class AIBrain
    {
        public float MoveSpeed = 2f;        // units per second when this brain walks
        public float SlowRadius = 0.6f;     // eases off this close to the end of a walk, so it does not jitter on arrival
        public bool Enabled = true;

        bool entered;

        /// <summary>Run one frame of thinking.</summary>
        public BrainCommand Think(BrainContext ctx)
        {
            if (!Enabled) return BrainCommand.None;
            if (!entered) { entered = true; OnEnter(ctx); }
            return OnThink(ctx);
        }

        /// <summary>Forget what you were doing; the next Think calls OnEnter again. Used when a parent brain switches state.</summary>
        public void Restart()
        {
            if (!entered) return;
            entered = false;
            OnExit();
        }

        protected virtual void OnEnter(BrainContext ctx) { }
        protected virtual void OnExit() { }
        protected abstract BrainCommand OnThink(BrainContext ctx);

        // ---- steering helpers

        /// <summary>Walk to a point, easing off near it. Returns a zero Move once within stopDistance.</summary>
        protected BrainCommand WalkTo(BrainContext ctx, Vec2 point, float stopDistance, float speed)
        {
            Vec2 to = point - ctx.Position;
            float dist = to.Length;
            var cmd = new BrainCommand();
            if (dist <= stopDistance || dist < 1e-5f) return cmd;

            Vec2 dir = to * (1f / dist);
            float s = speed;
            if (SlowRadius > 0f)
            {
                float t = (dist - stopDistance) / SlowRadius;
                if (t < 1f) s *= Math.Max(0.2f, t);
            }
            cmd.Move = dir * s;
            cmd.Face = dir;
            return cmd;
        }

        protected static BrainCommand LookToward(Vec2 direction)
        {
            var cmd = new BrainCommand();
            cmd.Face = direction.Normalized;
            return cmd;
        }

        /// <summary>A unit direction from a vector, falling back to the context's facing when the vector is zero.</summary>
        protected static Vec2 DirOr(Vec2 v, BrainContext ctx)
        {
            Vec2 n = v.Normalized;
            return n.SqrLength > 0f ? n : ctx.Facing.Normalized;
        }
    }
}
