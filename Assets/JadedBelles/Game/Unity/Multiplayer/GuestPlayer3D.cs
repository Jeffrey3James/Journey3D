#if ENABLE_INPUT_SYSTEM
using Characters;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = Characters.PlayerInput;   // not the Input System component

namespace GameUnity
{
    /// <summary>
    /// Heroes 2-4: the same PlayerCore3D rules as player one, driven by their own pad or by CompanionPilot.
    /// Guests can move, sprint, jump, roll and swing. They have no inventory, abilities or health.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class GuestPlayer3D : MonoBehaviour
    {
        public readonly PlayerCore3D Core = new PlayerCore3D();
        public System.Func<Gamepad> pad;
        public ThirdPersonCamera cameraRig;
        public Animator animator;
        public float attackRange = 1.6f;
        public float attackCone = 100f;
        public float attackDamage = 6f;

        /// <summary>Set by LocalCoop: where this hero waits when the computer plays it, and the screen edge.</summary>
        public PlayerController3D leader;
        public Vector3 post;
        public System.Func<Vector3, Vector3> limitMove;

        readonly CompanionPilot pilot = new CompanionPilot();
        CharacterController cc;

        public void Setup(PlayerController3D leader)
        {
            cc = GetComponent<CharacterController>();
            var t = leader.tuning;
            Core.MoveSpeed = t.moveSpeed;
            Core.SprintMultiplier = t.sprintMultiplier;
            Core.JumpHeight = t.jumpHeight;
            Core.Gravity = t.gravity;
            Core.TurnSpeed = t.turnSpeed;
            attackRange = leader.attackRange;
            attackCone = leader.attackCone;
            attackDamage = leader.attackDamage;
            cameraRig = leader.cameraRig;
            this.leader = leader;
            post = transform.position;
            Core.AttackHit += OnAttackHit;
            Core.Jumped += () => Trigger("Jump");
            Core.StateChanged += (from, to) =>
            {
                if (to == PlayerState.Attack) Trigger("Attack");
                if (to == PlayerState.Roll) Trigger("Roll");
            };
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            Core.Locked = PlayerInputSource3D.MenuOpen ||
                          engine != null && (engine.Conversation.Active || engine.UiBlocking || engine.InteractionBusy);
            Core.Grounded = cc.isGrounded;

            var input = new PlayerInput();
            var p = pad != null ? pad() : null;
            if (p != null)
            {
                Vector2 move = p.leftStick.ReadValue();
                input.MoveX = move.x;
                input.MoveY = move.y;
                input.Jump = p.buttonSouth.wasPressedThisFrame;
                input.JumpHeld = p.buttonSouth.isPressed;
                input.Roll = p.buttonEast.wasPressedThisFrame;
                input.Attack = p.buttonWest.isPressed;
                input.Sprint = p.leftTrigger.isPressed;
                input.CameraYaw = cameraRig != null ? cameraRig.Yaw : 0f;
            }
            else if (leader != null)
            {
                input = pilot.Think(transform.position, post, leader);
                var foe = pilot.Foe;
                if (input.Attack && foe != null)
                {
                    Vector3 to = foe.position - transform.position;
                    Core.SetFocus(to.x, to.z);   // face the enemy for the swing
                }
                else if (foe == null) Core.ClearFocus();
            }
            Core.Update(Time.deltaTime, input);

            var velocity = new Vector3(Core.VelocityX, Core.VelocityY, Core.VelocityZ);
            if (p != null && limitMove != null) velocity = limitMove(velocity);
            cc.Move(velocity * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, Core.YawDegrees, 0f);

            if (animator != null)
            {
                Set("Speed", Core.HorizontalSpeed);
                Set("Grounded", Core.Grounded);
            }
        }

        public void Warp(Vector3 position)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
            Core.ResetMotion();
        }

        void OnAttackHit()
        {
            Vector3 origin = transform.position;
            var dir = new Vector3(Core.FacingX, 0f, Core.FacingY);
            foreach (var col in Physics.OverlapSphere(origin, attackRange, ~0, QueryTriggerInteraction.Ignore))
            {
                var target = col.GetComponentInParent<IHittable>();
                if (target == null) continue;
                Vector3 to = col.bounds.center - origin;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Angle(dir, to) > attackCone * 0.5f) continue;
                target.Hit(attackDamage, new Vector2(origin.x, origin.z));
            }
        }

        bool Has(string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            foreach (var p in animator.parameters)
                if (p.name == name) return true;
            return false;
        }

        void Trigger(string name) { if (Has(name)) animator.SetTrigger(name); }
        void Set(string name, float value) { if (Has(name)) animator.SetFloat(name, value, 0.05f, Time.deltaTime); }
        void Set(string name, bool value) { if (Has(name)) animator.SetBool(name, value); }
    }
}
#endif
