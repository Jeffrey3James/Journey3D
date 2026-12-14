using Characters;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>Anything the player's sword can hit. Your enemies implement this.</summary>
    public interface IHittable
    {
        void Hit(float damage, Vector2 from);
    }

    /// <summary>
    /// Thin Unity wrapper around the pure C# PlayerCore: reads input, moves the Rigidbody2D,
    /// plays SPUM animations from the core's state, and does the sword hit check.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        public PlayerInputSource input;
        public SpumVisual visual;

        [Header("Sword")]
        public Transform attackOrigin;
        public float attackRange = 1.3f;
        public float attackCone = 100f;
        public float attackDamage = 6f;
        public LayerMask hittable = ~0;

        public readonly PlayerCore Core = new PlayerCore();

        Rigidbody2D rb;

        public bool Invulnerable { get { return Core.Invulnerable; } }

        public bool useSimpleSword = true;
      
        void Awake()

        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            if (input == null) input = GetComponent<PlayerInputSource>();
            if (visual == null) visual = GetComponentInChildren<SpumVisual>();

            Core.AttackHit += OnAttackHit;
            Core.StateChanged += OnState;
        }

        void Start()
        {
            if (visual != null) visual.Play(VisualState.Idle);
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            bool blocked = engine != null && (engine.Conversation.Active || engine.UiBlocking);
            Core.Locked = blocked;

            // A dialogue interruption: look at whoever is talking (only when they are close; far away it is just a voice).
            float faceX, faceY;
            if (engine != null && engine.TryGetInterruptFacing(out faceX, out faceY)) Core.FaceToward(faceX, faceY);

            var pi = input != null ? input.Read() : new PlayerInput();
            Core.Update(Time.deltaTime, pi);

            if (input != null && input.ConsumeInteract() && engine != null && !engine.UiBlocking)
                engine.Interact();

            if (visual != null) visual.SetFacing(Core.FacingX);
        }

        void FixedUpdate()
        {
            var v = new Vector2(Core.VelocityX, Core.VelocityY);
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        /// <summary>
        /// Enemies call this when their attack reaches the player. Returns false if the roll's dodge frames made it miss;
        /// pass an attacker key ("bull", "boar") and the quest system hears a Dodge event.
        /// </summary>
        public bool TakeHit(string attackerKey)
        {
            if (Core.TryHit()) return true;
            var engine = EngineBootstrap.Engine;
            if (engine != null && Core.Invulnerable && !string.IsNullOrEmpty(attackerKey))
                engine.RaiseQuestEvent(TutorialEvents.Dodge, attackerKey);
            return false;
        }

        void OnState(PlayerState oldState, PlayerState newState)
        {
            if (visual == null) return;
            switch (newState)
            {
                case PlayerState.Idle: visual.Play(VisualState.Idle); break;
                case PlayerState.Move: visual.Play(VisualState.Move); break;
                case PlayerState.Attack: visual.Play(VisualState.Attack); break;
                case PlayerState.Roll: visual.Play(VisualState.Other); break;
                case PlayerState.Hurt: visual.Play(VisualState.Damaged); break;
                case PlayerState.Dead: visual.Play(VisualState.Death); break;
            }
        }

        void OnAttackHit()
        {
      if(!useSimpleSword) return;

      Vector2 origin = attackOrigin != null ? (Vector2)attackOrigin.position : (Vector2)transform.position;
            var dir = new Vector2(Core.FacingX, Core.FacingY);
            var cols = Physics2D.OverlapCircleAll(origin, attackRange, hittable);
            for (int i = 0; i < cols.Length; i++)
            {
                var h = cols[i].GetComponentInParent<IHittable>();
                if (h == null) continue;
                Vector2 to = (Vector2)cols[i].bounds.center - origin;
                if (Vector2.Angle(dir, to) > attackCone * 0.5f) continue;
                h.Hit(attackDamage, origin);
            }
        }
    }
}
