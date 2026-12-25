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
    private readonly LocomotionBlend blend = new LocomotionBlend();
    private StrafeDirection rollDir;
    private bool carrying = true;   // false while a full-body sword clip (swing, roll, hit, death) plays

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
        if (!animator.HasState(0, Animator.StringToHash("Locomotion")))
            Debug.LogWarning("SwordAnimationDriver: no Locomotion state. Run Tools > Journey3D > Build Sword Animator.", this);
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
        UpdateBlend();
        machine.Update();
        UpdateSwordLayers();
    }

    private void UpdateBlend()
    {
        blend.Update(Core.VelocityX, Core.VelocityZ, Core.YawDegrees, Core.MoveSpeed * Core.SpeedScale,
                     Core.SprintMultiplier, Core.HasFocus || Core.IsBlocking, Time.deltaTime);
        animator.SetFloat("MoveSpeed", blend.MoveSpeed);
        animator.SetFloat("StrafeDirectionX", blend.DirectionX);
        animator.SetFloat("StrafeDirectionZ", blend.DirectionZ);
        animator.SetFloat("ForwardStrafe", blend.ForwardStrafe);
        animator.SetFloat("IsStrafing", blend.Strafing);
        animator.SetFloat("MoveRate", blend.PlayRate);
    }

    // Synty's two sword layers: the right arm and hand hold the sword over the locomotion clips.
    private void UpdateSwordLayers()
    {
        bool armed = weapon != null && weapon.Weapon != null;
        blend.UpdateSwordPose(armed && carrying, Time.deltaTime);
        SetLayer("SwordArm", blend.SwordArmWeight);
        SetLayer("SwordHand", blend.SwordHandWeight);
        blend.UpdateGuardPose(Core.IsBlocking, Time.deltaTime);
        SetLayer("Guard", blend.GuardWeight);   // above the sword layers, so it wins over the carry pose
    }

    private void SetLayer(string layer, float weight)
    {
        int index = animator.GetLayerIndex(layer);
        if (index >= 0) animator.SetLayerWeight(index, weight);
    }

    // Latched when the roll begins, so the clip does not change half way through. Unlocked rolls face their
    // direction first, so they always come out as Forward.
    private void OnRollStarted(float x, float z) => rollDir = Strafe.Pick(x, z, Core.YawDegrees, StrafeDirection.Forward);

    private void BuildStates()
    {
        var idle = State("Idle", 0.15f);
        idleState = idle;
        var move = State("Locomotion", 0.15f);   // Synty's blend tree: walk, run, sprint and strafing
        var jump = State("Jump");
        var fall = State("Fall", 0.2f);
        // Indexed by StrafeDirection: forward, back, left, right.
        var suffixes = new[] { "F", "B", "L", "R" };
        var rolls = new AnimState[4];
        for (int i = 0; i < 4; i++)
        {
            rolls[i] = State(i == 0 ? "Roll" : "Roll" + suffixes[i], 0.05f);
        }
        var hurt = State("Hurt", 0.05f);
        var death = State("Death");

        // Order matters: "any" transitions are checked first, in the order added.
        machine.AddAnyTransition(death, When(() => Core.State == PlayerState.Dead));
        machine.AddAnyTransition(hurt, When(() => Core.State == PlayerState.Hurt));
        for (int i = 0; i < 4; i++)
        {
            var dir = (StrafeDirection)i;
            machine.AddAnyTransition(rolls[i], When(() => Core.State == PlayerState.Roll && rollDir == dir));
        }

        var idling = When(() => Core.State == PlayerState.Idle);
        var moving = When(() => Core.State == PlayerState.Move);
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

            To(move, () => moving.Evaluate());
        }

        var ground = new[] { idle, move };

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

        machine.StateChanged += (from, to) => carrying = to == idle || to == move || to == jump || to == fall;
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
