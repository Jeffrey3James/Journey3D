using System;
using System.Collections.Generic;
using Game.Core;

namespace JadedBelles.AI
{
    public enum EnemyState { Idle, Combat, Returning, Fleeing }

    /// <summary>
    /// One stage of a tougher fight (an Elite's enrage, a MiniBoss's second wind, a Boss's three acts). It starts when the
    /// enemy's health falls to EnterBelowHealth and never ends: phases only go forward, so healing does not undo an enrage.
    /// </summary>
    public sealed class EnemyPhase
    {
        public string Name;
        /// <summary>0..1. The phase starts when health is at or below this fraction. 0.5 = at half health.</summary>
        public float EnterBelowHealth = 0.5f;
        /// <summary>How it fights from now on. Null = keep fighting the way it already is.</summary>
        public AIBrain Combat;
        /// <summary>Multiplies how fast it moves while it fights in this phase.</summary>
        public float SpeedMultiplier = 1f;
    }

    /// <summary>
    /// The full hostile-creature brain, built out of the others. Idles (wanders, or patrols if you swap Idle for a PatrolBrain),
    /// notices you inside AggroRange, fights with its Combat brain, gives up when you get away or drag it too far from home,
    /// walks back, and optionally runs when badly hurt. Swap Idle / Combat / Flee for any AIBrain to change the style.
    /// Add entries to Phases to make it change how it fights as it gets hurt (Elites, MiniBosses and Bosses).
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

        /// <summary>Stages of the fight, in any order (the one with the lowest EnterBelowHealth that health has reached wins). Empty = a plain enemy.</summary>
        public readonly List<EnemyPhase> Phases = new List<EnemyPhase>();

        public EnemyState State { get; private set; }
        public event Action<EnemyState, EnemyState> StateChanged;

        /// <summary>Index into Phases of the stage it is in now, or -1 before the first one starts.</summary>
        public int PhaseIndex { get; private set; }
        /// <summary>Raised once each time a new phase starts. The argument is its index in Phases.</summary>
        public event Action<int> PhaseChanged;

        float seenFor, cooldown;
        bool provoked;
        AIBrain baseCombat;       // the Combat brain it had before the first phase swapped it
        float phaseSpeed = 1f;

        public EnemyBrain()
        {
            MoveSpeed = 2f;
            Idle = new WanderBrain();
            Combat = new AttackBrain();
            Flee = new FleeBrain();
            PhaseIndex = -1;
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

            UpdatePhase(ctx.SelfHealth01);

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
                case EnemyState.Combat:
                    var cmd = Combat.Think(ctx);
                    if (phaseSpeed != 1f) cmd.Move = cmd.Move * phaseSpeed;
                    return cmd;
                case EnemyState.Fleeing: return Flee.Think(ctx);
                case EnemyState.Returning: return WalkTo(ctx, ctx.Home, HomeArriveDistance, MoveSpeed * ReturnSpeedMultiplier);
                default: return Idle.Think(ctx);
            }
        }

        protected override void OnExit()
        {
            Idle.Restart(); Combat.Restart(); Flee.Restart();
            if (PhaseIndex >= 0) { Combat = baseCombat; PhaseIndex = -1; phaseSpeed = 1f; }
            State = EnemyState.Idle;
            seenFor = 0f; cooldown = 0f; provoked = false;
        }

        // Picks the deepest phase that health has reached. It only ever moves to a deeper one, never back.
        void UpdatePhase(float health01)
        {
            int best = PhaseIndex;
            float bestThreshold = PhaseIndex >= 0 ? Phases[PhaseIndex].EnterBelowHealth : float.MaxValue;
            for (int i = 0; i < Phases.Count; i++)
            {
                var p = Phases[i];
                if (p == null || health01 > p.EnterBelowHealth) continue;
                if (p.EnterBelowHealth < bestThreshold) { best = i; bestThreshold = p.EnterBelowHealth; }
            }
            if (best != PhaseIndex) EnterPhase(best);
        }

        void EnterPhase(int index)
        {
            var p = Phases[index];
            if (PhaseIndex < 0) baseCombat = Combat;
            if (p.Combat != null) { Combat.Restart(); Combat = p.Combat; }
            phaseSpeed = p.SpeedMultiplier;
            PhaseIndex = index;
            if (PhaseChanged != null) PhaseChanged(index);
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
