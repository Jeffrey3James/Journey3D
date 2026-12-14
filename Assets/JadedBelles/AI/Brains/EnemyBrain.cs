using System;
using Game.Core;

namespace JadedBelles.AI
{
    public enum EnemyState { Idle, Combat, Returning, Fleeing }

    /// <summary>
    /// The full hostile-creature brain, built out of the others. Idles (wanders, or patrols if you swap Idle for a PatrolBrain),
    /// notices you inside AggroRange, fights with its Combat brain, gives up when you get away or drag it too far from home,
    /// walks back, and optionally runs when badly hurt. Swap Idle / Combat / Flee for any AIBrain to change the style.
    /// </summary>
    public sealed class EnemyBrain : AIBrain
    {
        public float AggroRange = 6f;
        public float LoseAggroRange = 9f;       // keeps chasing until the target is this far (must be >= AggroRange)
        public float LeashRange = 14f;          // farther than this from Home: gives up and walks back (0 = no leash)
        public float ReactionTime = 0f;         // seconds the target must stay in AggroRange before it reacts
        public float FleeBelowHealth = 0f;      // 0 = never flees; 0.2 = runs below 20% health
        public float LeashCooldown = 3f;        // after walking home it ignores the target this long (stops edge-of-leash ping-pong)
        public float ReturnSpeedMultiplier = 1.2f;
        public float HomeArriveDistance = 0.3f;

        public AIBrain Idle;
        public AIBrain Combat;
        public FleeBrain Flee;

        public EnemyState State { get; private set; }
        public event Action<EnemyState, EnemyState> StateChanged;

        float seenFor, cooldown;
        bool provoked;

        public EnemyBrain()
        {
            MoveSpeed = 2f;
            Idle = new WanderBrain();
            Combat = new AttackBrain();
            Flee = new FleeBrain();
        }

        /// <summary>Something hurt it: it engages from Idle even if you are outside AggroRange.</summary>
        public void Provoke() { provoked = true; }

        protected override BrainCommand OnThink(BrainContext ctx)
        {
            float dt = ctx.DeltaTime;
            float distHome = Vec2.Distance(ctx.Position, ctx.Home);
            float d = ctx.DistanceToTarget;
            bool lowHealth = FleeBelowHealth > 0f && ctx.SelfHealth01 <= FleeBelowHealth;
            float lose = Math.Max(LoseAggroRange, AggroRange);

            switch (State)
            {
                case EnemyState.Idle:
                    if (cooldown > 0f) { cooldown -= dt; seenFor = 0f; break; }
                    if (provoked && ctx.HasTarget) { provoked = false; Enter(EnemyState.Combat); break; }
                    if (ctx.HasTarget && d <= AggroRange)
                    {
                        if (lowHealth) { Enter(EnemyState.Fleeing); break; }
                        seenFor += dt;
                        if (seenFor >= ReactionTime) Enter(EnemyState.Combat);
                    }
                    else seenFor = 0f;
                    break;

                case EnemyState.Combat:
                    if (lowHealth) Enter(EnemyState.Fleeing);
                    else if (!ctx.HasTarget || d > lose || (LeashRange > 0f && distHome > LeashRange)) Enter(EnemyState.Returning);
                    break;

                case EnemyState.Returning:
                    if (distHome <= HomeArriveDistance) { cooldown = LeashCooldown; Enter(EnemyState.Idle); }
                    break;

                case EnemyState.Fleeing:
                    if (!ctx.HasTarget || d >= Flee.SafeDistance) Enter(EnemyState.Returning);
                    break;
            }

            switch (State)
            {
                case EnemyState.Combat: return Combat.Think(ctx);
                case EnemyState.Fleeing: return Flee.Think(ctx);
                case EnemyState.Returning: return WalkTo(ctx, ctx.Home, HomeArriveDistance, MoveSpeed * ReturnSpeedMultiplier);
                default: return Idle.Think(ctx);
            }
        }

        protected override void OnExit()
        {
            Idle.Restart(); Combat.Restart(); Flee.Restart();
            State = EnemyState.Idle;
            seenFor = 0f; cooldown = 0f; provoked = false;
        }

        void Enter(EnemyState next)
        {
            if (State == next) return;
            var old = State;
            State = next;
            seenFor = 0f;
            Idle.Restart(); Combat.Restart(); Flee.Restart();
            if (next == EnemyState.Fleeing) Flee.Panic();
            if (StateChanged != null) StateChanged(old, next);
        }
    }
}
