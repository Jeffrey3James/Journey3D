using System;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>
    /// Closes in on the target and attacks when in range. Melee by default (stands and swings).
    /// Set PreferredDistance for a ranged fighter: it backs off when you get close and closes in when you are far.
    /// </summary>
    public sealed class AttackBrain : AIBrain
    {
        public float AttackRange = 1.1f;        // attacks while the target is this close (the weapon's reach)
        public float PreferredDistance = 0f;    // > 0 = ranged: tries to hold this distance (keep it below AttackRange)
        public float Tolerance = 0.5f;          // how far from PreferredDistance before it adjusts
        public float AttackDelay = 0f;          // seconds in range before the first swing: the wind-up the player reads

        float inRangeFor;

        public AttackBrain() { MoveSpeed = 2f; }

        protected override void OnExit() { inRangeFor = 0f; }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (!ctx.HasTarget) { inRangeFor = 0f; return BrainCommand.None; }

            Vec2 to = ctx.ToTarget;
            float d = to.Length;
            Vec2 dir = DirOr(to, ctx);

            var cmd = new BrainCommand();
            cmd.Face = dir;
            cmd.Aim = dir;

            if (PreferredDistance > 0f)
            {
                if (d < PreferredDistance - Tolerance) cmd.Move = dir * -MoveSpeed;
                else if (d > PreferredDistance + Tolerance) cmd.Move = dir * MoveSpeed;
            }
            else if (d > AttackRange)
            {
                cmd.Move = dir * MoveSpeed;
            }

            if (d <= AttackRange)
            {
                inRangeFor += ctx.DeltaTime;
                if (inRangeFor >= AttackDelay) cmd.Attack = true;
            }
            else inRangeFor = 0f;

            return cmd;
        }
    }
}
