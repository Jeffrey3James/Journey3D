using System;
using Game.Core;

namespace JadedBelles.AI
{
    // Appended values only. Investigating = walking to a noise it heard, then looking around.
    public enum EnemyState { Idle, Combat, Returning, Fleeing, Investigating }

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

        public bool ReactsToSound = true;               // walks over to check out noises (idle or heading home only; a fight or a run is never interrupted)
        public float InvestigateSpeedMultiplier = 1.5f;
        public float InvestigateArriveDistance = 0.5f;
        public float InvestigateLookTime = 2f;          // seconds it stands and looks at the spot before heading home
        public float LoseSightTime = 3f;                // with vision: this long without seeing the target, it goes to where it last saw it
        /// <summary>
        /// On: a creature walking home notices you again (or fights back when hit) instead of ignoring everything until it
        /// arrives and its LeashCooldown runs out. It still won't re-engage while it is outside 75% of LeashRange, so it can't
        /// ping-pong at the leash edge. Off keeps the old behaviour.
        /// </summary>
        public bool ReaggroWhileReturning = false;

        public AIBrain Idle;
        public AIBrain Combat;
        public FleeBrain Flee;

        public EnemyState State { get; private set; }
        public event Action<EnemyState, EnemyState> StateChanged;

        float seenFor, cooldown, lookLeft, unseen;
        bool provoked, arrived, quietReturn, hasLastSeen;
        Vec2 soundPoint, lastSeen;

        /// <summary>0..1 for a stealth meter: how close it is to noticing you (1 = fighting or running, half = checking something out).</summary>
        public float Awareness01
        {
            get
            {
                if (State == EnemyState.Combat || State == EnemyState.Fleeing) return 1f;
                if (State == EnemyState.Investigating) return 0.5f;
                return ReactionTime > 0f ? Math.Min(1f, seenFor / ReactionTime) : 0f;
            }
        }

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
            bool heard = ReactsToSound && ctx.HasSound;
            // Something sensed you this frame: sight if it has eyes, otherwise you are within AggroRange (the host's proximity sense).
            bool spotted = ctx.HasTarget && ctx.SensesTarget;

            if (ctx.SightEnabled)
            {
                if (spotted) { lastSeen = ctx.SensedPosition; hasLastSeen = true; unseen = 0f; }
                else unseen += dt;
            }

            switch (State)
            {
                case EnemyState.Idle:
                    if (cooldown > 0f) { cooldown -= dt; seenFor = 0f; break; }
                    if (provoked && ctx.HasTarget) { provoked = false; Enter(EnemyState.Combat); break; }
                    if (spotted)
                    {
                        if (lowHealth) { Enter(EnemyState.Fleeing); break; }
                        seenFor += dt;
                        if (seenFor >= ReactionTime) Enter(EnemyState.Combat);
                    }
                    else seenFor = ctx.SightEnabled ? Math.Max(0f, seenFor - dt) : 0f;
                    break;

                case EnemyState.Combat:
                    if (lowHealth) Enter(EnemyState.Fleeing);
                    else if (!ctx.HasTarget || d > lose || (LeashRange > 0f && distHome > LeashRange)) Enter(EnemyState.Returning);
                    else if (ctx.SightEnabled && unseen >= LoseSightTime)
                    {
                        // lost you: go and look where it last saw you
                        if (hasLastSeen) Investigate(lastSeen); else Enter(EnemyState.Returning);
                    }
                    break;

                case EnemyState.Returning:
                    if (ReaggroWhileReturning && ctx.HasTarget && (LeashRange <= 0f || distHome <= LeashRange * 0.75f))
                    {
                        if (provoked) { provoked = false; Enter(lowHealth ? EnemyState.Fleeing : EnemyState.Combat); break; }
                        if (spotted) { Enter(lowHealth ? EnemyState.Fleeing : EnemyState.Combat); break; }
                    }
                    if (distHome <= HomeArriveDistance) { cooldown = quietReturn ? 0f : LeashCooldown; Enter(EnemyState.Idle); }
                    break;

                case EnemyState.Investigating:
                    if (provoked && ctx.HasTarget) { provoked = false; Enter(EnemyState.Combat); break; }
                    if (spotted) { Enter(lowHealth ? EnemyState.Fleeing : EnemyState.Combat); break; }
                    if (!arrived)
                    {
                        if (Vec2.Distance(ctx.Position, soundPoint) <= InvestigateArriveDistance) { arrived = true; lookLeft = InvestigateLookTime; }
                    }
                    else
                    {
                        lookLeft -= dt;
                        if (lookLeft <= 0f) Enter(EnemyState.Returning);
                    }
                    break;

                case EnemyState.Fleeing:
                    if (!ctx.HasTarget || d >= Flee.SafeDistance) Enter(EnemyState.Returning);
                    break;
            }

            // A noise sends it to check it out, unless the switch above just started a fight or a run.
            if (heard && (State == EnemyState.Idle || State == EnemyState.Returning || State == EnemyState.Investigating))
                Investigate(ctx.SoundPosition);

            switch (State)
            {
                case EnemyState.Investigating:
                    if (arrived) return LookToward(DirOr(soundPoint - ctx.Position, ctx));
                    return WalkTo(ctx, soundPoint, InvestigateArriveDistance, MoveSpeed * InvestigateSpeedMultiplier);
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
            arrived = false; lookLeft = 0f; quietReturn = false;
            unseen = 0f; hasLastSeen = false;
        }

        void Investigate(Vec2 point)
        {
            soundPoint = point;
            arrived = false;
            lookLeft = 0f;
            Enter(EnemyState.Investigating);
        }

        void Enter(EnemyState next)
        {
            if (State == next) return;
            var old = State;
            State = next;
            seenFor = 0f;
            if (next == EnemyState.Returning) quietReturn = old == EnemyState.Investigating;
            if (next == EnemyState.Returning || next == EnemyState.Idle) hasLastSeen = false;
            unseen = 0f;
            Idle.Restart(); Combat.Restart(); Flee.Restart();
            if (next == EnemyState.Fleeing) Flee.Panic();
            if (StateChanged != null) StateChanged(old, next);
        }
    }
}
