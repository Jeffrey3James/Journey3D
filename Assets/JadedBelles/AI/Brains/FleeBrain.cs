using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>Runs away from the target when it gets close and keeps running until it is safe. Rabbits, crows, scared villagers.</summary>
    public sealed class FleeBrain : AIBrain
    {
        public float FleeRadius = 5f;       // starts running when the target is this close
        public float SafeDistance = 8f;     // stops once the target is this far
        public float PanicMultiplier = 1.3f;

        bool fleeing;

        public FleeBrain() { MoveSpeed = 2.5f; }

        public bool IsFleeing { get { return fleeing; } }

        /// <summary>Start running right now, regardless of distance (a parent brain decided it is time to run).</summary>
        public void Panic() { fleeing = true; }

        protected override void OnExit() { fleeing = false; }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (!ctx.HasTarget) { fleeing = false; return BrainCommand.None; }

            float d = ctx.DistanceToTarget;
            if (!fleeing && d < FleeRadius) fleeing = true;
            else if (fleeing && d >= SafeDistance) fleeing = false;
            if (!fleeing) return BrainCommand.None;

            Vec2 away = (ctx.Position - ctx.TargetPosition).Normalized;
            if (away.SqrLength <= 0f) away = new Vec2(-ctx.Facing.X, -ctx.Facing.Y).Normalized;

            var cmd = new BrainCommand();
            cmd.Move = away * (MoveSpeed * PanicMultiplier);
            cmd.Face = away;
            return cmd;
        }
    }
}
