using System;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>
    /// Follows the target and keeps a polite distance. Stops inside StopDistance, only starts again past ResumeDistance
    /// (so it does not twitch at the edge) and hurries when it has fallen far behind. Companions, pets, escorts.
    /// </summary>
    public sealed class FollowBrain : AIBrain
    {
        public float StopDistance = 2f;
        public float ResumeDistance = 2.6f;
        public float CatchUpDistance = 6f;
        public float CatchUpMultiplier = 1.6f;
        public float MaxFollowDistance = 0f;    // > 0: gives up and stands still when the target is farther than this

        bool following;

        public FollowBrain() { MoveSpeed = 2.5f; }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (!ctx.HasTarget) { following = false; return BrainCommand.None; }

            float d = ctx.DistanceToTarget;
            if (MaxFollowDistance > 0f && d > MaxFollowDistance) { following = false; return BrainCommand.None; }

            float resume = Math.Max(ResumeDistance, StopDistance);
            if (following) { if (d <= StopDistance) following = false; }
            else if (d >= resume) following = true;

            if (!following) return LookToward(ctx.ToTarget);

            float speed = MoveSpeed * (d > CatchUpDistance ? CatchUpMultiplier : 1f);
            return WalkTo(ctx, ctx.TargetPosition, StopDistance, speed);
        }
    }
}
