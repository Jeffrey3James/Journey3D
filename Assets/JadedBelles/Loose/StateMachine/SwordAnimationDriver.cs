using Characters;
using Game.Weapons;
using GameUnity;
using UnityEngine;

/// <summary>
/// Plays the Synty sword clips on the 3D player through StateMachine / AnimState.
/// PlayerCore3D and WeaponController still decide what happens; this only decides what it looks like.
///
/// Setup: run Tools > Journey3D > Build Sword Animator, put that controller on the character model's Animator,
/// then add this component to the Player (the object with PlayerController3D).
///
/// Weapon sets (optional): give it an Animator Override Controller for "unarmed" and it swaps the Animator's controller when a
/// weapon is equipped or unequipped. The override only lists the clips that differ; everything else falls back to the base controller.
/// </summary>
[RequireComponent(typeof(PlayerController3D))]
public class SwordAnimationDriver : MonoBehaviour
{
    private const int ComboLength = 3;
    private const float WalkShare = 0.4f;   // the walk clips are timed for this share of MoveSpeed

    [Tooltip("Empty = the first Animator found on this object or below.")]
    [SerializeField] private Animator animator;
    [Tooltip("Turn on to log every state change.")]
    [SerializeField] private bool logStates;

    [Header("Weapon animation sets")]
    [Tooltip("Used while nothing is held. Usually an Animator Override Controller built on the controller below. Empty = never swap.")]
    [SerializeField] private RuntimeAnimatorController unarmedController;
    [Tooltip("Used while a weapon is held. Empty = the controller the Animator already has.")]
    [SerializeField] private RuntimeAnimatorController armedController;

    private readonly StateMachine machine = new StateMachine();
    private readonly AnimState[] attacks = new AnimState[ComboLength];

    private PlayerController3D player;
    private WeaponController weapon;
    private AnimState idleState;
    private StrafeDirection moveDir, rollDir;
    private bool walking, hasStrafe;

    private PlayerCore3D Core => player.Core;

    // Start, not Awake: PlayerController3D adds PlayerCombat3D (which creates the weapon) in its own Awake.
    private void Start()
    {
        player = GetComponent<PlayerController3D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null)
        {
            Debug.LogWarning("SwordAnimationDriver: no Animator on the player or its children.", this);
            enabled = false;
            return;
        }
        animator.applyRootMotion = false;   // the CharacterController moves the player

        BuildStates();
        hasStrafe = animator.HasState(0, Animator.StringToHash("RunL"));
        if (!hasStrafe) Debug.LogWarning("SwordAnimationDriver: no strafe states. Run Tools > Journey3D > Build Sword Animator.", this);
        Core.RollStarted += OnRollStarted;

        var combat = GetComponent<PlayerCombat3D>();
        weapon = combat != null ? combat.Weapon : null;
        if (armedController == null) armedController = animator.runtimeAnimatorController;
        if (weapon != null)
        {
            weapon.AttackStarted += OnAttackStarted;
            weapon.WeaponChanged += OnWeaponChanged;
        }
        ApplyWeaponSet(weapon != null && weapon.Weapon != null);
    }

    private void OnDestroy()
    {
        if (player != null) Core.RollStarted -= OnRollStarted;
        if (weapon != null)
        {
            weapon.AttackStarted -= OnAttackStarted;
            weapon.WeaponChanged -= OnWeaponChanged;
        }
    }

    private void Update()
    {
        UpdateStrafe();
        machine.Update();
    }

    private void UpdateStrafe()
    {
        moveDir = Strafe.Pick(Core.VelocityX, Core.VelocityZ, Core.YawDegrees, moveDir);
        if (!hasStrafe) return;

        float full = Mathf.Max(0.01f, Core.MoveSpeed * Core.SpeedScale);
        float share = Core.HorizontalSpeed / full;
        walking = share < (walking ? 0.6f : 0.45f);    // two thresholds, so it does not flicker between gaits
        animator.SetFloat("MoveRate", Mathf.Clamp(walking ? share / WalkShare : share, 0.6f, 1.6f));
    }

    // Latched when the roll begins, so the clip does not change half way through. Unlocked rolls face their
    // direction first, so they always come out as Forward.
    private void OnRollStarted(float x, float z) => rollDir = Strafe.Pick(x, z, Core.YawDegrees, StrafeDirection.Forward);

    private void BuildStates()
    {
        var idle = State("Idle", 0.15f);
        idleState = idle;
        var run = State("Run", 0.15f);
        var sprint = State("Sprint", 0.15f);
        var jump = State("Jump");
        var fall = State("Fall", 0.2f);
        // Indexed by StrafeDirection: forward, back, left, right.
        var suffixes = new[] { "F", "B", "L", "R" };
        var rolls = new AnimState[4];
        var walks = new AnimState[4];
        var runs = new AnimState[4];
        for (int i = 0; i < 4; i++)
        {
            rolls[i] = State(i == 0 ? "Roll" : "Roll" + suffixes[i], 0.05f);
            walks[i] = State("Walk" + suffixes[i], 0.15f);
            runs[i] = State("Run" + suffixes[i], 0.15f);
        }
        var hurt = State("Hurt", 0.05f);
        var death = State("Death");

        // Order matters: "any" transitions are checked first, in the order added.
        machine.AddAnyTransition(death, When(() => Core.State == PlayerState.Dead));
        machine.AddAnyTransition(hurt, When(() => Core.State == PlayerState.Hurt));
        for (int i = 0; i < 4; i++)
        {
            var dir = (StrafeDirection)i;
            // Without the strafe states, every roll uses the forward one.
            machine.AddAnyTransition(rolls[i], When(() => Core.State == PlayerState.Roll && (hasStrafe ? rollDir == dir : dir == StrafeDirection.Forward)));
        }

        var idling = When(() => Core.State == PlayerState.Idle);
        bool Strafing() => hasStrafe && Core.HasFocus;
        var running = When(() => Core.State == PlayerState.Move && !Core.IsSprinting && !Strafing());
        var sprinting = When(() => Core.State == PlayerState.Move && Core.IsSprinting && !Strafing());
        // The speed thresholds stop steps and slopes from flickering into the air clips.
        var jumping = When(() => Core.State == PlayerState.Airborne && Core.VelocityY > 0.5f);
        var falling = When(() => Core.State == PlayerState.Airborne && Core.VelocityY < -4f);

        // Every way of moving on the ground, from a given state. "ready" holds them back, e.g. until a swing is over.
        void AddMoving(AnimState from, System.Func<bool> ready)
        {
            void To(AnimState to, System.Func<bool> condition)
            {
                if (from != to) machine.AddTransition(from, to, When(() => ready() && condition()));
            }

            To(run, () => running.Evaluate());
            To(sprint, () => sprinting.Evaluate());
            for (int i = 0; i < 4; i++)
            {
                var dir = (StrafeDirection)i;
                To(walks[i], () => Core.State == PlayerState.Move && Strafing() && walking && moveDir == dir);
                To(runs[i], () => Core.State == PlayerState.Move && Strafing() && !walking && moveDir == dir);
            }
        }

        var ground = new System.Collections.Generic.List<AnimState> { idle, run, sprint };
        ground.AddRange(walks);
        ground.AddRange(runs);

        // Ground movement and the air.
        foreach (var from in ground)
        {
            if (from != idle) machine.AddTransition(from, idle, idling);
            AddMoving(from, () => true);
            machine.AddTransition(from, jump, jumping);
            machine.AddTransition(from, fall, falling);
        }

        foreach (var from in new[] { jump, fall })
        {
            machine.AddTransition(from, idle, idling);
            AddMoving(from, () => true);
        }
        machine.AddTransition(jump, fall, AnimPredicates.Finished(animator, jump));

        // Light combo: swing, then its return-to-idle clip. Walking off or jumping cancels once the weapon is done.
        for (int i = 0; i < ComboLength; i++)
        {
            string step = "Attack" + (char)('A' + i);
            var attack = State(step, 0.05f);
            var recover = State(step + "Return", 0.05f);
            attacks[i] = attack;

            foreach (var from in new[] { attack, recover })
            {
                AddMoving(from, WeaponFree);
                machine.AddTransition(from, jump, jumping);
                machine.AddTransition(from, fall, falling);
            }
            machine.AddTransition(attack, recover, AnimPredicates.Finished(animator, attack));
            machine.AddTransition(recover, idle, AnimPredicates.Finished(animator, recover));
        }

        // Roll, hurt and death leave when the core does.
        foreach (var roll in rolls)
        {
            AddMoving(roll, () => true);
            machine.AddTransition(roll, idle, When(() => Core.State != PlayerState.Roll));
        }

        AddMoving(hurt, () => true);
        var flinched = AnimPredicates.Finished(animator, hurt);
        machine.AddTransition(hurt, idle, When(() => Core.State != PlayerState.Hurt && flinched.Evaluate()));

        machine.AddTransition(death, idle, When(() => Core.State != PlayerState.Dead));

        if (logStates) machine.StateChanged += (from, to) => Debug.Log($"Sword anim: {from?.StateName} -> {to.StateName}");
        machine.SetState(idle);
    }

    // The weapon says which combo step began, including a press it buffered during the last swing.
    private void OnAttackStarted(AttackStep step, int comboIndex)
    {
        if (!isActiveAndEnabled) return;
        if (Core.State == PlayerState.Dead || Core.State == PlayerState.Hurt || Core.State == PlayerState.Roll) return;
        machine.SetState(attacks[comboIndex % ComboLength]);
    }

    private void OnWeaponChanged(WeaponInstance oldWeapon, WeaponInstance newWeapon) => ApplyWeaponSet(newWeapon != null);

    // Swapping the controller resets the Animator to its default state, so restart from Idle and let the transitions
    // pick Run / Jump / etc. on the next frame. (Equip also cancels any swing, so we are never mid-attack here.)
    private void ApplyWeaponSet(bool armed)
    {
        var wanted = armed ? armedController : unarmedController;
        if (wanted == null || animator.runtimeAnimatorController == wanted) return;

        animator.runtimeAnimatorController = wanted;
        if (idleState != null) machine.SetState(idleState);
    }

    private bool WeaponFree() => weapon == null || weapon.State == AttackState.Idle;

    private AnimState State(string name, float fade = 0.1f) => new AnimState(animator, name, fade);

    private static FuncPredicate When(System.Func<bool> condition) => new FuncPredicate(condition);
}
