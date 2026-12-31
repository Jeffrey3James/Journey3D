using System.Collections.Generic;
using Characters;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Thin Unity wrapper around the pure C# PlayerCore3D, the 3D sibling of PlayerController.
    /// It reads input, tells the core whether you are grounded, moves the CharacterController by the core's
    /// velocity, turns the model, drives an optional Animator and does the sword hit check. All rules live in the core.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController3D : MonoBehaviour
    {
        [System.Serializable]
        public class Tuning
        {
            public float moveSpeed = 4.25f;
            [Tooltip("The least sprint can be, as a multiple of Move Speed. Also the sprint used while locked on.")]
            public float sprintMultiplier = 1.6f;
            [Tooltip("Sprint speed in metres per second.")]
            public float sprintSpeed = 6.5f;
            [Header("Stamina")]
            public float maxStamina = 100f;         // at level 1; the Stamina stat adds to it
            public float staminaDrain = 20f;        // per second of sprinting: 5 seconds from full
            public float staminaRegen = 25f;        // per second
            public float staminaRegenDelay = 0.8f;
            public float jumpHeight = 1.3f;
            public float gravity = 28f;
            public int maxAirJumps = 0;
            public float turnSpeed = 720f;
            [Tooltip("How fast you slide off a surface steeper than the CharacterController's Slope Limit. 0 = no sliding.")]
            public float steepSlideSpeed = 6f;
        }

        public PlayerInputSource3D input;
        public ThirdPersonCamera cameraRig;
        [Tooltip("Used only if no camera rig is assigned: its Y rotation is the movement reference.")]
        public Transform cameraTransform;
        [Tooltip("The visible model. It is turned to face the way you move. Defaults to this object.")]
        public Transform modelRoot;
        [Tooltip("Optional. Parameters it may have: Speed (float), Grounded (bool), Dead (bool), Jump / Attack / Roll / Hurt (triggers). Missing ones are skipped.")]
        public Animator animator;

        public Tuning tuning = new Tuning();

        [Header("Sword")]
        public Transform attackOrigin;
        public float attackRange = 1.6f;
        public float attackCone = 100f;
        public float attackDamage = 6f;
        public LayerMask hittable = ~0;
        public bool useSimpleSword = false;

        public readonly PlayerCore3D Core = new PlayerCore3D();
        /// <summary>Optional last word on velocity. LocalCoop uses it as the screen edge.</summary>
        public System.Func<Vector3, Vector3> limitMove;

        CharacterController cc;
        Vector3 lastPos;
        // Normal of the surface under the feet, collected by OnControllerColliderHit during the last Move.
        Vector3 groundNormal = Vector3.up;
        bool groundContact;
        readonly HashSet<string> animParams = new HashSet<string>();

        public bool Invulnerable { get { return Core.Invulnerable; } }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (input == null) input = GetComponent<PlayerInputSource3D>();
            if (modelRoot == null) modelRoot = transform;
            if (animator != null)
                foreach (var p in animator.parameters) animParams.Add(p.name);

            Core.MoveSpeed = tuning.moveSpeed;
            ApplySprintTuning(Core);
            Core.JumpHeight = tuning.jumpHeight;
            Core.Gravity = tuning.gravity;
            Core.MaxAirJumps = tuning.maxAirJumps;
            Core.TurnSpeed = tuning.turnSpeed;

            Core.AttackHit += OnAttackHit;
            Core.StateChanged += OnState;
            Core.Jumped += delegate { Trigger("Jump"); };

            // The weapon side: nothing swings until a weapon is equipped from the bag. Added here so no scene has to remember it.
            if (GetComponent<PlayerCombat3D>() == null) gameObject.AddComponent<PlayerCombat3D>();
            if (GetComponent<PlayerTargeting3D>() == null) gameObject.AddComponent<PlayerTargeting3D>();

            gameObject.AddComponent<StaminaBar>().core = Core;
            gameObject.AddComponent<SeeThroughWalls>().model = modelRoot;

            lastPos = transform.position;
        }

        /// <summary>Sprint and stamina numbers, shared by player one and the co-op guests.</summary>
        public void ApplySprintTuning(PlayerCore3D core)
        {
            core.SprintMultiplier = Mathf.Max(tuning.sprintMultiplier, tuning.sprintSpeed / Mathf.Max(0.1f, tuning.moveSpeed));
            core.FocusSprintMultiplier = tuning.sprintMultiplier;
            core.Stamina.Max = tuning.maxStamina;
            core.Stamina.DrainPerSecond = tuning.staminaDrain;
            core.Stamina.RegenPerSecond = tuning.staminaRegen;
            core.Stamina.RegenDelay = tuning.staminaRegenDelay;
            core.Stamina.Refill();
        }

        void Update()
        {
            var who = PlayerCombatLink.Combatant;
            if (who != null)
            {
                Core.Stamina.SetMax((tuning.maxStamina + who.GetStat(Game.Core.StatId.Stamina))
                                    * (1f + who.GetStat(Game.Core.StatId.StaminaPercent) / 100f));
                Core.Stamina.RegenPerSecond = tuning.staminaRegen * (1f + who.GetStat(Game.Core.StatId.StaminaRegenPercent) / 100f);
            }

            var engine = EngineBootstrap.Engine;
            Core.Locked = SkillTreeMenu.IsOpen || StatsMenu.IsOpen || engine != null && (engine.Conversation.Active || engine.UiBlocking || engine.InteractionBusy);

            // A dialogue interruption: look at whoever is talking (only when they are close; far away it is just a voice).
            // The ground plane is (x, z) in 3D, which is what the core's FaceToward expects.
            float faceX, faceZ;
            if (engine != null && engine.TryGetInterruptFacing(out faceX, out faceZ)) Core.FaceToward(faceX, faceZ);

            // Something else moved us (a scene spawn point, a teleport): tell physics, drop old momentum.
            if ((transform.position - lastPos).sqrMagnitude > 0.0001f)
            {
                Physics.SyncTransforms();
                Core.ResetMotion();
            }

            // Only walkable surfaces count as ground. Rock faces steeper than the slope limit do not, so you cannot
            // jump again from the side of a rock and climb it by spamming jump.
            float minGroundY = Mathf.Cos(cc.slopeLimit * Mathf.Deg2Rad);
            bool steep = cc.isGrounded && groundContact && groundNormal.y < minGroundY;
            Core.Grounded = cc.isGrounded && !steep;

            var pi = input != null ? input.Read() : new PlayerInput();
            pi.CameraYaw = CameraYaw();
            Core.Update(Time.deltaTime, pi);

            if (lightLeft > 0f) lightLeft -= Time.deltaTime;
            Core.Gravity = lightLeft > 0f ? tuning.gravity * 0.3f : tuning.gravity;

            var motion = new Vector3(Core.VelocityX, Core.VelocityY, Core.VelocityZ);
            // Standing on a too-steep face: slide down it instead of sticking, so there is nothing to push up against.
            if (steep && tuning.steepSlideSpeed > 0f)
            {
                var slide = Vector3.ProjectOnPlane(Vector3.down, groundNormal);
                if (slide.sqrMagnitude > 0.0001f) motion += slide.normalized * tuning.steepSlideSpeed;
            }

            // Slows on the player (Stoneskin) scale walking. Dashes and shoves are not slowed.
            var slowed = PlayerCombatLink.Combatant;
            if (slowed != null)
            {
                motion.x *= slowed.Status.MoveScale;
                motion.z *= slowed.Status.MoveScale;
            }

            if (dashLeft > 0f)
            {
                dashLeft -= Time.deltaTime;
                if (!Core.Locked) motion += dashVelocity;
            }

            motion += shoveVelocity;

            // Fortress: planted until it ends. Falling still works.
            var planted = PlayerCombatLink.Combatant;
            if (planted != null && planted.Status.Has(Game.Abilities.StatusIds.Fortress))
                motion = new Vector3(0f, Mathf.Min(0f, motion.y), 0f);
            shoveVelocity = Vector3.MoveTowards(shoveVelocity, Vector3.zero, shoveDecay * Time.deltaTime);

            groundContact = false;
            groundNormal = Vector3.up;
            if (limitMove != null) motion = limitMove(motion);
            cc.Move(motion * Time.deltaTime);
            lastPos = transform.position;

            modelRoot.rotation = Quaternion.Euler(0f, Core.YawDegrees, 0f);

            if (input != null && input.ConsumeInteract() && engine != null && !engine.UiBlocking && !engine.InteractionBusy)
                engine.Interact();

            UpdateAnimator();
        }

        Vector3 dashVelocity;
        float dashLeft;

        /// <summary>A short burst of extra movement (Shoulder Charge). Walls still stop it.</summary>
        public void Dash(Vector3 direction, float speed, float duration)
        {
            direction.y = 0f;
            dashVelocity = direction.normalized * speed;
            dashLeft = duration;
        }

        [Header("Knockback")]
        [Tooltip("How strongly enemy hits push the player. 0 turns player knockback off.")]
        public float shoveScale = 1f;
        public float shoveDecay = 20f;
        Vector3 shoveVelocity;

        /// <summary>A push from an enemy hit. Walls still stop it.</summary>
        public void Shove(Vector3 impulse) { shoveVelocity = impulse * shoveScale; }

        float lightLeft;
        public void Lighten(float seconds) { lightLeft = seconds; }
        public void RestoreStamina(float fraction) { Core.Stamina.Restore(Core.Stamina.Max * fraction); }

        public void SetSpeedScale(float scale) { Core.MoveSpeed = tuning.moveSpeed * scale; }

        /// <summary>Swaps the animator being driven (beast forms).</summary>
        public void SetAnimator(Animator next)
        {
            animator = next;
            animParams.Clear();
            if (animator != null)
                foreach (var p in animator.parameters) animParams.Add(p.name);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Contacts below the capsule's middle are what we are standing on; keep the flattest one this Move.
            if (hit.moveDirection.y > -0.3f) return;
            if (!groundContact || hit.normal.y > groundNormal.y)
            {
                groundNormal = hit.normal;
                groundContact = true;
            }
        }

        float CameraYaw()
        {
            if (cameraRig != null) return cameraRig.Yaw;
            if (cameraTransform != null) return cameraTransform.eulerAngles.y;
            return 0f;
        }

        /// <summary>Teleport safely (the CharacterController would otherwise snap back).</summary>
        public void Warp(Vector3 position)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
            lastPos = position;
            shoveVelocity = Vector3.zero;
            Core.ResetMotion();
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
            switch (newState)
            {
                case PlayerState.Attack: Trigger("Attack"); break;
                case PlayerState.Roll: Trigger("Roll"); break;
                case PlayerState.Hurt: Trigger("Hurt"); break;
            }
            if (animator != null && animParams.Contains("Dead")) animator.SetBool("Dead", newState == PlayerState.Dead);
        }

        void Trigger(string name)
        {
            if (animator != null && animParams.Contains(name)) animator.SetTrigger(name);
        }

        void UpdateAnimator()
        {
            if (animator == null) return;
            if (animParams.Contains("Speed")) animator.SetFloat("Speed", Core.HorizontalSpeed, 0.05f, Time.deltaTime);
            if (animParams.Contains("Grounded")) animator.SetBool("Grounded", Core.Grounded);
        }

        void OnAttackHit()
        {
            if (!useSimpleSword) return;

            Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
            var dir = new Vector3(Core.FacingX, 0f, Core.FacingY);
            var cols = Physics.OverlapSphere(origin, attackRange, hittable, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; i++)
            {
                var h = cols[i].GetComponentInParent<IHittable>();
                if (h == null) continue;
                Vector3 to = cols[i].bounds.center - origin;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Angle(dir, to) > attackCone * 0.5f) continue;
                // IHittable is shared with 2D and takes a Vector2: the ground plane (x, z).
                h.Hit(attackDamage, new Vector2(origin.x, origin.z));
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackOrigin != null ? attackOrigin.position : transform.position, attackRange);
        }
    }
}
