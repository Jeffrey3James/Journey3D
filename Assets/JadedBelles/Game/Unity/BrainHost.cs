using System;
using Characters;
using Game.Core;
using GameCore;
using JadedBelles.AI;
using StroTheGoat.Senses;
using UnityEngine;

namespace GameUnity
{
    public enum BrainPlane { FollowEngine, XY, XZ }

    /// <summary>
    /// One stage of a tougher fight, for an Enemy brain (an Elite's enrage, a MiniBoss's second wind, a Boss's three acts).
    /// It starts when health falls to Enter Below Health and never ends; phases only go forward.
    /// </summary>
    [Serializable]
    public sealed class BrainPhaseData
    {
        public string name = "Enraged";
        [Tooltip("The phase starts when health is at or below this fraction. 0.5 = at half health.")]
        [Range(0f, 1f)] public float enterBelowHealth = 0.5f;
        [Tooltip("Multiplies how fast it chases and repositions in this phase.")]
        public float speedMultiplier = 1.25f;
        [Tooltip("Multiplies Attack Range in this phase. 1 = unchanged. Keep the result a little under the weapon's reach.")]
        public float attackRangeMultiplier = 1f;
        [Tooltip("Weapon id to swing from now on (EnemyController3D equips it). 0 = keep the current weapon. See EnemyWeapons for ids.")]
        public int weaponId = 0;
    }

    /// <summary>
    /// Attach this to anything that should think for itself: enemies, companions, animals, villagers.
    /// Pick a Brain Type, tune the ranges, and it feeds a pure C# AIBrain what it senses (where you are, where the target is,
    /// its own health) and moves the object by what the brain decides, in 2D or 3D.
    ///
    /// With an EnemyController on the same object, the EnemyController keeps weapons, health and knockback and just asks
    /// this brain what to do. Without one, this component moves the object itself and raises AttackRequested for you to handle.
    /// Write your own brain by subclassing AIBrain and assigning it to the Brain property.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BrainHost : MonoBehaviour, IPerceiver
    {
        [Header("Brain")]
        public BrainType type = BrainType.Enemy;
        [Tooltip("FollowEngine uses x/y in 2D mode and x/z in 3D mode, like the player controller.")]
        public BrainPlane plane = BrainPlane.FollowEngine;
        [Tooltip("What it reacts to. Empty = the player (EngineBootstrap.player).")]
        public Transform target;
        [Tooltip("On: this component moves the object. Off: something else (EnemyController) asks the brain and moves it.")]
        public bool drivesMovement = true;

        [Header("Speeds")]
        [Tooltip("Idle, wandering and patrolling.")]
        public float walkSpeed = 1.2f;
        [Tooltip("Chasing, following and fleeing.")]
        public float runSpeed = 2.5f;

        [Header("Ranges")]
        public float aggroRange = 6f;
        public float loseAggroRange = 9f;
        [Tooltip("0 = no leash.")]
        public float leashRange = 14f;
        [Tooltip("Attack Brain / Enemy Brain: attacks while the target is this close.")]
        public float attackRange = 1.1f;
        [Tooltip("More than 0 makes it a ranged fighter that holds this distance. Keep it below Attack Range.")]
        public float preferredDistance = 0f;
        [Tooltip("Follow Brain: stops this far from the target.")]
        public float followDistance = 2f;

        [Header("Enemy")]
        public float reactionTime = 0.2f;
        [Tooltip("0 = never runs away. 0.2 = runs below 20% health.")]
        [Range(0f, 1f)] public float fleeBelowHealth = 0f;
        public float attackWindup = 0f;
        [Tooltip("On: an enemy that gave up and is walking home notices you again on the way (or fights back when hit). Off: it ignores you until it is home and its leash cooldown ends.")]
        public bool reaggroWhileReturning = true;

        [Header("Senses")]
        [Tooltip("Senses are components next to this one (VisionSensor, HearingSensor); they all report through Perceive. With a sight sensor it only notices you when it can see you (range, view cone, no wall between). Without one, or with this off, it notices you by distance alone (Aggro Range). 3D only.")]
        public bool usesVision = true;
        [Tooltip("Enemy Brain: this long without seeing you in a fight, it goes to where it last saw you.")]
        public float loseSightTime = 3f;

        [Header("Phases (Enemy brain)")]
        [Tooltip("Optional. Elites, MiniBosses and Bosses change how they fight as they get hurt: each phase starts when health falls to its value and never reverts. Empty = a plain enemy.")]
        public BrainPhaseData[] phases;

        [Header("Wander / Patrol")]
        public float wanderRadius = 4f;
        public Transform[] waypoints;
        public bool pingPong;

        [Header("Stationary")]
        [Tooltip("Stationary Brain: turn to look at the target while it is close (3D). Off = the object is never touched.")]
        public bool lookAtTarget = false;
        public float lookAtRange = 4f;

        [Header("Interactable")]
        [Tooltip("Keeps this object's interact point on the engine where the object is, so a walking NPC or companion stays talkable. Uses the id from the InteractableAuthoring on this object unless you type one below.")]
        public bool syncInteractable = true;
        public string interactableId;

        [Header("Movement")]
        public float gravity = 25f;
        [Tooltip("3D only: turn the object to face where it is heading.")]
        public bool rotateToFace = true;
        public float turnSpeed = 540f;

        /// <summary>The brain currently running. Assign your own AIBrain subclass here to replace it.</summary>
        public AIBrain Brain { get; set; }

        /// <summary>My health as 0..1. EnemyController keeps this updated; set it yourself for other uses.</summary>
        public float SelfHealth01 = 1f;

        /// <summary>Raised when the brain wants to attack (standalone use). Argument = direction on the ground plane.</summary>
        public event Action<Vector2> AttackRequested;

        /// <summary>0..1 for a stealth meter / alert icon: how close an Enemy brain is to noticing you.</summary>
        public float Awareness01
        {
            get { var e = Brain as EnemyBrain; return e != null ? e.Awareness01 : 0f; }
        }

        /// <summary>Raised once each time a new phase starts. The argument is its index in Phases (see CurrentPhase).</summary>
        public event Action<int> PhaseChanged;

        /// <summary>
        /// Set by whatever swings the weapon (EnemyController3D) while a swing is in progress: the object stands still,
        /// like the 2D enemy does, so the wind-up can be read and dodged. Only matters when Drives Movement is on.
        /// </summary>
        public bool HoldPosition { get; set; }

        /// <summary>Index of the phase it is in now (an index into the Phases array), or -1 before the first starts.</summary>
        public int PhaseIndex { get { var e = Brain as EnemyBrain; return e != null ? e.PhaseIndex : -1; } }

        /// <summary>The inspector data of the phase it is in now, or null.</summary>
        public BrainPhaseData CurrentPhase
        {
            get
            {
                int i = PhaseIndex;
                return phases != null && i >= 0 && i < phases.Length ? phases[i] : null;
            }
        }

        public BrainCommand LastCommand { get; private set; }
        public Vector2 Facing { get; private set; }
        public bool Is3D
        {
            get
            {
                if (plane == BrainPlane.XZ) return true;
                if (plane == BrainPlane.XY) return false;
                var e = EngineBootstrap.Engine;
                return e != null && e.ControllerMode == ControllerMode.ThirdPerson3D;
            }
        }

        readonly BrainContext ctx = new BrainContext();
        Rigidbody2D rb2;
        Rigidbody rb3;
        CharacterController cc;
        Vector2 desired;
        float fallSpeed;
        Vec2 home;
        bool facingSet;
        InteractableAuthoring authoring;
        bool hasSightSensor;
        GameEngine syncedEngine;
        Interactions.Interactable synced;

        void Awake()
        {
            authoring = GetComponent<InteractableAuthoring>();
            foreach (var sensor in GetComponents<SensorBase>())
                if (sensor.Kind == StimulusKind.Sight) hasSightSensor = true;
            rb2 = GetComponent<Rigidbody2D>();
            rb3 = GetComponent<Rigidbody>();
            cc = GetComponent<CharacterController>();
            Facing = Vector2.right;
            ctx.Random = new System.Random(unchecked(GetInstanceID() * 7919));
            Rebuild();
        }

        void Start()
        {
            var g = Ground(transform.position);
            home = new Vec2(g.x, g.y);
        }

        // ------------------------------------------------------------------ senses

        bool SightActive { get { return usesVision && hasSightSensor && Is3D; } }

        /// <summary>Who the senses should watch.</summary>
        public Transform SenseTarget
        {
            get { return target != null ? target : (EngineBootstrap.Instance != null ? EngineBootstrap.Instance.player : null); }
        }

        /// <summary>The one function every sense (sight, hearing, whatever comes next) reports through.</summary>
        public void Perceive(Stimulus stimulus)
        {
            if (Brain == null) return;

            PerceptKind kind;
            switch (stimulus.Kind)
            {
                case StimulusKind.Sight:
                    if (!SightActive) return;
                    kind = PerceptKind.Sight;
                    break;
                case StimulusKind.Sound:
                    kind = PerceptKind.Sound;
                    break;
                default:
                    return;     // a kind this brain does not know about yet
            }

            var at = Ground(new Vector3(stimulus.X, stimulus.Y, stimulus.Z));
            ctx.Perceive(kind, new Vec2(at.x, at.y), stimulus.Intensity);
        }

        [ContextMenu("Log brain state")]
        void LogBrainState()
        {
            var e = Brain as EnemyBrain;
            var t = SenseTarget;
            var g = Ground(transform.position);
            Debug.Log("[Brain] " + name + ": " + (e != null ? "state=" + e.State : "brain=" + type)
                + ", distHome=" + Vector2.Distance(g, new Vector2(home.X, home.Y)).ToString("0.0")
                + ", distTarget=" + (t != null ? Vector2.Distance(g, Ground(t.position)).ToString("0.0") : "no target")
                + ", sight=" + SightActive, this);
        }

        /// <summary>Builds the brain from the inspector settings again (call it after changing them at runtime).</summary>
        public void Rebuild()
        {
            Brain = Build();
        }

        /// <summary>
        /// For pooled objects: forgets the last life. Rebuilds the brain from the inspector settings and makes where the
        /// object stands now its new home (the spawn pool calls this through EnemyController).
        /// </summary>
        public void ResetForSpawn()
        {
            Rebuild();
            var g = Ground(transform.position);
            home = new Vec2(g.x, g.y);
            Facing = Vector2.right;
            facingSet = false;
            desired = Vector2.zero;
            fallSpeed = 0f;
            SelfHealth01 = 1f;
            HoldPosition = false;
            LastCommand = BrainCommand.None;
            ctx.ClearPercepts();
            synced = null;   // look the interactable up again
        }

        /// <summary>Tell an enemy brain something hurt it, so it fights back even from outside its aggro range.</summary>
        public void Provoke()
        {
            var e = Brain as EnemyBrain;
            if (e != null) e.Provoke();
        }

        AIBrain Build()
        {
            switch (type)
            {
                case BrainType.Follow:
                    return new FollowBrain { MoveSpeed = runSpeed, StopDistance = followDistance, ResumeDistance = followDistance * 1.3f };

                case BrainType.Attack:
                    return MakeAttack();

                case BrainType.Wander:
                    return MakeWander();

                case BrainType.Patrol:
                    return MakePatrol();

                case BrainType.Flee:
                    return new FleeBrain { MoveSpeed = runSpeed, FleeRadius = aggroRange, SafeDistance = loseAggroRange };

                case BrainType.Stationary:
                    return new StationaryBrain { FaceTarget = lookAtTarget, FaceRange = lookAtRange };

                default:
                    var enemy = new EnemyBrain
                    {
                        MoveSpeed = walkSpeed,
                        AggroRange = aggroRange,
                        LoseAggroRange = loseAggroRange,
                        LeashRange = leashRange,
                        ReactionTime = reactionTime,
                        FleeBelowHealth = fleeBelowHealth,
                        LoseSightTime = loseSightTime,
                        ReaggroWhileReturning = reaggroWhileReturning
                    };
                    enemy.Idle = (waypoints != null && waypoints.Length > 1) ? (AIBrain)MakePatrol() : MakeWander();
                    enemy.Combat = MakeAttack();
                    enemy.Flee = new FleeBrain { MoveSpeed = runSpeed, SafeDistance = Mathf.Max(loseAggroRange, aggroRange) };
                    AddPhases(enemy);
                    return enemy;
            }
        }

        // Phases keep the same order as the inspector array, so a phase index here is an index there.
        void AddPhases(EnemyBrain enemy)
        {
            enemy.PhaseChanged += OnBrainPhaseChanged;
            if (phases == null) return;

            for (int i = 0; i < phases.Length; i++)
            {
                var d = phases[i];
                if (d == null) { enemy.Phases.Add(null); continue; }

                var attack = MakeAttack();
                attack.AttackRange = attackRange * Mathf.Max(0.1f, d.attackRangeMultiplier);
                enemy.Phases.Add(new EnemyPhase
                {
                    Name = d.name,
                    EnterBelowHealth = d.enterBelowHealth,
                    SpeedMultiplier = Mathf.Max(0.1f, d.speedMultiplier),
                    Combat = attack
                });
            }
        }

        void OnBrainPhaseChanged(int index)
        {
            if (PhaseChanged != null) PhaseChanged(index);
        }

        AttackBrain MakeAttack()
        {
            return new AttackBrain
            {
                MoveSpeed = runSpeed,
                AttackRange = attackRange,
                PreferredDistance = preferredDistance,
                AttackDelay = attackWindup
            };
        }

        WanderBrain MakeWander() { return new WanderBrain { MoveSpeed = walkSpeed, Radius = wanderRadius }; }

        PatrolBrain MakePatrol()
        {
            var p = new PatrolBrain { MoveSpeed = walkSpeed, PingPong = pingPong };
            if (waypoints != null)
                for (int i = 0; i < waypoints.Length; i++)
                {
                    if (waypoints[i] == null) continue;
                    var g = Ground(waypoints[i].position);
                    p.Waypoints.Add(new Vec2(g.x, g.y));
                }
            return p;
        }

        // ------------------------------------------------------------------ thinking

        /// <summary>Senses, thinks, returns what the brain wants. Called every frame by this component, or by EnemyController.</summary>
        public BrainCommand Think(float dt)
        {
            if (Brain == null) return BrainCommand.None;

            var here = Ground(transform.position);
            ctx.DeltaTime = dt;
            ctx.Time += dt;
            ctx.Position = new Vec2(here.x, here.y);
            ctx.Facing = new Vec2(Facing.x, Facing.y);
            ctx.Home = home;
            ctx.SelfHealth01 = SelfHealth01;

            Transform t = SenseTarget;
            ctx.HasTarget = t != null && t.gameObject.activeInHierarchy && !IsDead(t);
            if (ctx.HasTarget)
            {
                var tp = Ground(t.position);
                ctx.TargetPosition = new Vec2(tp.x, tp.y);
            }
            ctx.SightEnabled = SightActive;
            if (!ctx.SightEnabled)    // no eyes: plain distance, as before
            {
                var enemy = Brain as EnemyBrain;
                ctx.SenseByProximity(enemy != null ? enemy.AggroRange : aggroRange);
            }

            var cmd = Brain.Think(ctx);
            ctx.ClearPercepts();
            LastCommand = cmd;
            if (cmd.Face.SqrLength > 0.0001f) { Facing = new Vector2(cmd.Face.X, cmd.Face.Y).normalized; facingSet = true; }
            return cmd;
        }

        static bool IsDead(Transform t)
        {
            var pc = PlayerCombat.Instance;
            if (pc != null && pc.transform == t && pc.IsDead) return true;
            var pc3 = PlayerCombat3D.Instance;
            return pc3 != null && pc3.transform == t && pc3.IsDead;
        }

        Vector2 Ground(Vector3 p)
        {
            return Is3D ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        }

        // ------------------------------------------------------------------ standalone movement

        // The creature's statuses (slow, time stop), found once. Null when the object is not a combatant.
        Game.Abilities.IStatusReadout statusReadout;
        bool statusLooked;
        Game.Abilities.IStatusReadout StatusReadout
        {
            get
            {
                if (!statusLooked)
                {
                    statusLooked = true;
                    var d = GetComponent<DamageableBehaviour>();
                    if (d != null) statusReadout = d.Damageable as Game.Abilities.IStatusReadout;
                }
                return statusReadout;
            }
        }

        void Update()
        {
            if (!drivesMovement) return;

            // A stationary brain with nothing to do never touches the object (no velocity, no rotation, no physics fights).
            var still = Brain as StationaryBrain;
            if (still != null && !still.FaceTarget) return;

            var engine = EngineBootstrap.Engine;
            bool frozen = engine != null && (engine.UiBlocking || engine.Conversation.Active);

            desired = Vector2.zero;
            var status = StatusReadout;
            if (status != null && status.IsStilled) { /* time stop: no thinking, no moving */ }
            else if (!frozen)
            {
                var cmd = Think(Time.deltaTime);
                desired = new Vector2(cmd.Move.X, cmd.Move.Y);
                if (status != null) desired *= status.MoveScale;   // slows
                if (cmd.Attack && AttackRequested != null) AttackRequested(new Vector2(cmd.Aim.X, cmd.Aim.Y));
                if (HoldPosition) desired = Vector2.zero;   // mid-swing: stand still (set by the weapon's owner, possibly just now)
            }
            else ctx.ClearPercepts();   // frozen: nothing it senses now should count later

            if (still != null) { if (Is3D) Rotate3D(Time.deltaTime); return; }

            if (Is3D) Move3D(Time.deltaTime);
            else if (rb2 == null) transform.position += new Vector3(desired.x, desired.y, 0f) * Time.deltaTime;
        }

        void Move3D(float dt)
        {
            var planar = new Vector3(desired.x, 0f, desired.y);

            if (cc != null && cc.enabled)
            {
                fallSpeed = cc.isGrounded ? -2f : fallSpeed - gravity * dt;
                cc.Move((planar + Vector3.up * fallSpeed) * dt);
            }
            else if (rb3 == null)
            {
                transform.position += planar * dt;
            }

            Rotate3D(dt);
        }

        void Rotate3D(float dt)
        {
            if (!rotateToFace || !facingSet) return;
            var look = Quaternion.LookRotation(new Vector3(Facing.x, 0f, Facing.y), Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * dt);
        }

        // ------------------------------------------------------------------ keeps the interactable on the object

        void LateUpdate()
        {
            if (!syncInteractable) return;
            var e = EngineBootstrap.Engine;
            if (e == null) return;

            if (synced == null || syncedEngine != e)
            {
                string id = !string.IsNullOrEmpty(interactableId) ? interactableId : (authoring != null ? authoring.id : null);
                if (string.IsNullOrEmpty(id)) return;
                synced = e.Interactions.Get(id);
                syncedEngine = e;
                if (synced == null) return;
            }
            var g = Ground(transform.position);
            synced.SetPosition(g.x, g.y);
        }

        void FixedUpdate()
        {
            if (!drivesMovement || Brain is StationaryBrain) return;

            if (!Is3D && rb2 != null)
            {
#if UNITY_6000_0_OR_NEWER
                rb2.linearVelocity = desired;
#else
                rb2.velocity = desired;
#endif
            }
            else if (Is3D && rb3 != null && cc == null)
            {
                var v = new Vector3(desired.x, 0f, desired.y);
#if UNITY_6000_0_OR_NEWER
                v.y = rb3.linearVelocity.y;
                rb3.linearVelocity = v;
#else
                v.y = rb3.velocity.y;
                rb3.velocity = v;
#endif
            }
        }

        // ------------------------------------------------------------------ gizmos

        void OnDrawGizmosSelected()
        {
            Vector3 c = Application.isPlaying ? HomeWorld() : transform.position;
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, aggroRange);
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, loseAggroRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            if (leashRange > 0f)
            {
                Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.6f);
                Gizmos.DrawWireSphere(c, leashRange);
            }
            if (waypoints != null)
            {
                Gizmos.color = Color.green;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    if (waypoints[i] == null) continue;
                    Gizmos.DrawSphere(waypoints[i].position, 0.15f);
                    if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
                        Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
                }
            }
        }

        Vector3 HomeWorld()
        {
            return Is3D ? new Vector3(home.X, transform.position.y, home.Y) : new Vector3(home.X, home.Y, transform.position.z);
        }
    }
}
