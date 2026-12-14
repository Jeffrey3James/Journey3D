using System;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>Strolls to random points around a centre, pausing between walks. Good idle behaviour for animals and villagers.</summary>
    public sealed class WanderBrain : AIBrain
    {
        public float Radius = 4f;
        public float PauseMin = 0.8f;
        public float PauseMax = 2.5f;
        public float ArriveDistance = 0.15f;
        public float GiveUpAfter = 8f;      // a walk that takes this long (blocked by a wall) is abandoned
        public bool AroundHome = true;      // false = around wherever it was when it started wandering

        Vec2 centre, dest;
        bool hasDest;
        float pause, walking;

        public WanderBrain() { MoveSpeed = 1.2f; }

        protected override void OnEnter(BrainContext ctx)
        {
            centre = AroundHome ? ctx.Home : ctx.Position;
            hasDest = false;
            pause = 0f;
        }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (pause > 0f) { pause -= ctx.DeltaTime; return BrainCommand.None; }

            if (!hasDest)
            {
                double angle = ctx.Random.NextDouble() * Math.PI * 2.0;
                float r = (float)Math.Sqrt(ctx.Random.NextDouble()) * Radius;
                dest = centre + new Vec2((float)Math.Cos(angle) * r, (float)Math.Sin(angle) * r);
                hasDest = true;
                walking = 0f;
            }

            walking += ctx.DeltaTime;
            var cmd = WalkTo(ctx, dest, ArriveDistance, MoveSpeed);
            if (cmd.Move.SqrLength <= 0f || walking > GiveUpAfter)
            {
                hasDest = false;
                pause = PauseMin + (float)ctx.Random.NextDouble() * Math.Max(0f, PauseMax - PauseMin);
                return BrainCommand.None;
            }
            return cmd;
        }
    }
}
