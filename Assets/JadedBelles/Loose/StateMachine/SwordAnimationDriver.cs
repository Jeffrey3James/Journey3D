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
        if (weapon != null)
        {
            weapon.AttackStarted -= OnAttackStarted;
            weapon.WeaponChanged -= OnWeaponChanged;
        }
    }

    private void Update() => machine.Update();

    private void BuildStates()
    {
        var idle = State("Idle", 0.15f);
        idleState = idle;
        var run = State("Run", 0.15f);
        var sprint = State("Sprint", 0.15f);
        var jump = State("Jump");
        var fall = State("Fall", 0.2f);
        var roll = State("Roll", 0.05f);
        var hurt = State("Hurt", 0.05f);
        var death = State("Death");

        // Order matters: "any" transitions are checked first, in the order added.
        machine.AddAnyTransition(death, When(() => Core.State == PlayerState.Dead));
        machine.AddAnyTransition(hurt, When(() => Core.State == PlayerState.Hurt));
        machine.AddAnyTransition(roll, When(() => Core.State == PlayerState.Roll));

        var idling = When(() => Core.State == PlayerState.Idle);
        var running = When(() => Core.State == PlayerState.Move && !Core.IsSprinting);
        var sprinting = When(() => Core.State == PlayerState.Move && Core.IsSprinting);
        // The speed thresholds stop steps and slopes from flickering into the air clips.
        var jumping = When(() => Core.State == PlayerState.Airborne && Core.VelocityY > 0.5f);
        var falling = When(() => Core.State == PlayerState.Airborne && Core.VelocityY < -4f);

        // Ground movement and the air.
        foreach (var from in new[] { idle, run, sprint })
        {
            if (from != idle) machine.AddTransition(from, idle, idling);
            if (from != run) machine.AddTransition(from, run, running);
            if (from != sprint) machine.AddTransition(from, sprint, sprinting);
            machine.AddTransition(from, jump, jumping);
            machine.AddTransition(from, fall, falling);
        }

        foreach (var from in new[] { jump, fall })
        {
            machine.AddTransition(from, idle, idling);
            machine.AddTransition(from, run, running);
            machine.AddTransition(from, sprint, sprinting);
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
                machine.AddTransition(from, run, When(() => WeaponFree() && Core.State == PlayerState.Move && !Core.IsSprinting));
                machine.AddTransition(from, sprint, When(() => WeaponFree() && Core.State == PlayerState.Move && Core.IsSprinting));
                machine.AddTransition(from, jump, jumping);
                machine.AddTransition(from, fall, falling);
            }
            machine.AddTransition(attack, recover, AnimPredicates.Finished(animator, attack));
            machine.AddTransition(recover, idle, AnimPredicates.Finished(animator, recover));
        }

        // Roll, hurt and death leave when the core does.
        machine.AddTransition(roll, run, When(() => Core.State == PlayerState.Move));
        machine.AddTransition(roll, idle, When(() => Core.State != PlayerState.Roll));

        machine.AddTransition(hurt, run, When(() => Core.State == PlayerState.Move));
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
