using System.Collections.Generic;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>Walks a list of waypoints, loops or ping-pongs, and waits a moment at each. Resumes from the nearest point.</summary>
    public sealed class PatrolBrain : AIBrain
    {
        public readonly List<Vec2> Waypoints = new List<Vec2>();
        public bool PingPong;               // false = loop back to the first point
        public float WaitAtPoint = 0.5f;
        public float ArriveDistance = 0.2f;

        int index, step = 1;
        float wait;

        public PatrolBrain() { MoveSpeed = 1.5f; }

        /// <summary>The waypoint it is walking to now (-1 when there are none).</summary>
        public int CurrentIndex { get { return Waypoints.Count == 0 ? -1 : index; } }

        protected override void OnEnter(BrainContext ctx)
        {
            wait = 0f;
            step = 1;
            index = 0;
            float best = float.MaxValue;
            for (int i = 0; i < Waypoints.Count; i++)
            {
                float d = (Waypoints[i] - ctx.Position).SqrLength;
                if (d < best) { best = d; index = i; }
            }
        }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            if (Waypoints.Count == 0) return BrainCommand.None;
            if (index >= Waypoints.Count) index = 0;

            if (wait > 0f) { wait -= ctx.DeltaTime; return BrainCommand.None; }

            var cmd = WalkTo(ctx, Waypoints[index], ArriveDistance, MoveSpeed);
            if (cmd.Move.SqrLength <= 0f)
            {
                Advance();
                wait = WaitAtPoint;
            }
            return cmd;
        }

        void Advance()
        {
            int n = Waypoints.Count;
            if (n < 2) { index = 0; return; }
            if (PingPong)
            {
                if (index + step < 0 || index + step >= n) step = -step;
                index += step;
            }
            else index = (index + 1) % n;
        }
    }
}
