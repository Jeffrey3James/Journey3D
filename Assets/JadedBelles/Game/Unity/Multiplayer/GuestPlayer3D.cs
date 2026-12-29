#if ENABLE_INPUT_SYSTEM
using Characters;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = Characters.PlayerInput;   // not the Input System component

namespace GameUnity
{
    /// <summary>
    /// Players 2-4: the same PlayerCore3D rules as player one, driven by their own pad.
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

        /// <summary>Set by LocalCoop: the screen edge, and a freeze while there is no ground to stand on.</summary>
        public System.Func<Vector3, Vector3> limitMove;
        public bool hold;

        CharacterController cc;
        PlayerController3D party;
        readonly LocomotionBlend blend = new LocomotionBlend();
        readonly SyntyMoveState moves = new SyntyMoveState();

        public void Setup(PlayerController3D leader)
        {
            cc = GetComponent<CharacterController>();
            party = leader;
            var t = leader.tuning;
            Core.MoveSpeed = t.moveSpeed;
            leader.ApplySprintTuning(Core);
            Core.JumpHeight = t.jumpHeight;
            Core.Gravity = t.gravity;
            Core.TurnSpeed = t.turnSpeed;
            attackRange = leader.attackRange;
            attackCone = leader.attackCone;
            attackDamage = leader.attackDamage;
            cameraRig = leader.cameraRig;
            gameObject.AddComponent<StaminaBar>().core = Core;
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
            if (hold) return;
            var engine = EngineBootstrap.Engine;
            Core.Locked = PlayerInputSource3D.MenuOpen ||
                          engine != null && (engine.Conversation.Active || engine.UiBlocking || engine.InteractionBusy);
            Core.Grounded = cc.isGrounded;
            if (party != null) Core.Stamina.SetMax(party.Core.Stamina.Max);   // guests level with player one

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
            Core.Update(Time.deltaTime, input);

            var velocity = new Vector3(Core.VelocityX, Core.VelocityY, Core.VelocityZ);
            if (p != null && limitMove != null) velocity = limitMove(velocity);
            cc.Move(velocity * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, Core.YawDegrees, 0f);

            Animate(Time.deltaTime);
        }

        // The player's controller is Synty's: it needs the same values SwordAnimationDriver gives player one.
        // Without IsGrounded it stays in the falling pose, which looks like floating.
        void Animate(float dt)
        {
            if (animator == null || dt <= 0f) return;
            float run = Core.MoveSpeed * Core.SpeedScale;

            blend.Update(Core.VelocityX, Core.VelocityZ, Core.YawDegrees, run, Core.SprintMultiplier, false, dt);
            Set("MoveSpeed", blend.MoveSpeed);
            Set("StrafeDirectionX", blend.DirectionX);
            Set("StrafeDirectionZ", blend.DirectionZ);
            Set("ForwardStrafe", blend.ForwardStrafe);
            Set("IsStrafing", blend.Strafing);
            Set("MoveRate", blend.PlayRate);
            Set("ShuffleDirectionX", blend.DirectionX);
            Set("ShuffleDirectionZ", blend.DirectionZ);

            moves.Update(Core.VelocityX, Core.VelocityY, Core.VelocityZ, Core.YawDegrees, Core.Grounded, run, dt);
            Set("MovementInputTapped", moves.Tapped);
            Set("MovementInputPressed", moves.Pressed);
            Set("MovementInputHeld", moves.Held);
            Set("IsStopped", moves.Stopped);
            Set("IsStarting", moves.Tapped || moves.Pressed);
            Set("IsWalking", moves.Gait == 1);
            if (Has("CurrentGait")) animator.SetInteger("CurrentGait", moves.Gait);
            Set("LocomotionStartDirection", moves.StartDirection);
            Set("LeanValue", moves.Lean);
            Set("FallingDuration", moves.FallingSeconds);
            Set("IsGrounded", Core.Grounded);
            Set("IsJumping", !Core.Grounded && Core.VelocityY > 0.5f);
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

        // animator.parameters makes a new array on every read, so the names are read once per controller.
        readonly System.Collections.Generic.HashSet<string> names = new System.Collections.Generic.HashSet<string>();
        RuntimeAnimatorController namesFrom;

        bool Has(string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            if (namesFrom != animator.runtimeAnimatorController && animator.isInitialized)
            {
                namesFrom = animator.runtimeAnimatorController;
                names.Clear();
                foreach (var p in animator.parameters) names.Add(p.name);
            }
            return names.Contains(name);
        }

        void Trigger(string name) { if (Has(name)) animator.SetTrigger(name); }
        void Set(string name, float value) { if (Has(name)) animator.SetFloat(name, value, 0.05f, Time.deltaTime); }
        void Set(string name, bool value) { if (Has(name)) animator.SetBool(name, value); }
    }
}
#endif
