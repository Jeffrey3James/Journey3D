using Game.Combat;
using Game.Core;
using Game.WeaponBridge;
using Game.Weapons;
using SceneSystem.Unity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The 3D player's side of the weapon system, the sibling of PlayerCombat. PlayerController3D adds it by itself.
    /// It builds the player's CombatantBase (health, stats, level) and WeaponController, feeds the swing into the weapon's combo,
    /// takes enemy hits through PlayerController3D.TakeHit (so rolls still dodge and still raise the quest Dodge event),
    /// and hands the controller to engine.Gear so weapons equipped from the bag are the ones used.
    ///
    /// Weapons find targets through the 3D query in CombatWorld (the ground plane is world X and Z), and the fight is shown by
    /// CombatPuppet: the Animator when it has the parameters, a procedural swing, flinch and fall otherwise.
    /// The held weapon is shown by WeaponSocket, at an attachment point you can move or point at a hand bone.
    /// Until a weapon is held, the player cannot swing: no animation, no cooldown, only a hint.
    /// </summary>
    [RequireComponent(typeof(PlayerController3D))]
    public sealed class PlayerCombat3D : DamageableBehaviour
    {
        public static PlayerCombat3D Instance { get; private set; }

        [Header("Start")]
        [Tooltip("Weapon id from the WeaponDatabase to start holding. 0 = start unarmed.")]
        public int startingWeaponId = 0;
        [Tooltip("When nothing is held, equip the first weapon found in the bag (a quest reward, a pickup).")]
        public bool autoEquipFromBag = false;

        [Header("Vitals")]
        public float maxHealth = 100f;
        [Tooltip("Stamina gained for each level above 1.")]
        public float staminaPerLevel = 2f;
        [Tooltip("Damage a held block stops before it breaks. 0 = the player cannot block.")]
        public float guardStrength = 40f;
        public float respawnDelay = 2.5f;

        public PlayerCombatant3D Combatant { get; private set; }
        public WeaponController Weapon { get; private set; }
        public CombatPuppet Puppet { get; private set; }
        public WeaponSocket Socket { get; private set; }
        public bool IsDead { get { return !Combatant.IsAlive; } }

        public override IDamageable Damageable { get { return Combatant; } }

        PlayerController3D player;
        RespawnTracker respawn;
        float? respawnYaw;       // set by a checkpoint: the way to face when coming back
        float respawnAt;
        bool started;
        ArmorStatLink armorLink;   // worn armor -> Combatant.Stats; lives while this player is the active one (see OnEnable)

        void Awake()
        {
            Instance = this;
            player = GetComponent<PlayerController3D>();
            var at = transform.position;
            respawn = new RespawnTracker(at.x, at.y, at.z);
            CombatWorld.EnsureExists();

            // The weapon system now decides what a swing hits; turn off the built-in cone check.
            player.useSimpleSword = false;

            Combatant = new PlayerCombatant3D(this);
            Combatant.Health.BaseMax = maxHealth;
            Combatant.Health.SetFull();
            Combatant.Growth.Set(Game.Core.StatId.Stamina, staminaPerLevel);
            Combatant.RefreshForLevel();
            Combatant.Health.Died += OnDied;

            Weapon = new WeaponController(Combatant, CombatWorld.Services);
            Weapon.MinSwingSeconds = 0.75f;   // the length of each swing clip (SwordAnimatorBuilder.SwingSeconds)
            Weapon.FinisherRest = 0.35f;

            // The look of the fight. PlayerController3D already fires Attack / Hurt / Dead on the Animator, so the puppet only adds
            // the weapon's ComboIndex / AttackStyle / AttackSpeed there, and does the procedural motion when there is no Animator.
            Puppet = GetComponent<CombatPuppet>();
            if (Puppet == null) Puppet = gameObject.AddComponent<CombatPuppet>();
            Puppet.triggerStates = false;
            Puppet.composeRotation = true;   // PlayerController3D turns the model every frame
            Puppet.Bind(player.modelRoot, player.animator);
            Weapon.AttackStarted += (step, comboIndex) => Puppet.PlayAttack(step, comboIndex, Weapon.AttackSpeed);

            // The held weapon is shown in the model's right hand (the greybox fallback is a point under the model), so it moves with the player.
            Socket = GetComponent<WeaponSocket>();
            if (Socket == null) Socket = gameObject.AddComponent<WeaponSocket>();
            Socket.Bind(Weapon, player.modelRoot);

            player.Core.AttackStarted += OnSwingStarted;

            // Held block. It comes up the moment the button does; a hit that breaks it staggers the player.
            var shield = new ShieldGuard { Strength = guardStrength, RaiseDelay = 0f };
            shield.GuardBroken += () => player.Core.TryHit();
            Combatant.Shield = guardStrength > 0f ? shield : null;

            // No weapon in the main hand, no swing.
            Weapon.WeaponChanged += (oldWeapon, newWeapon) => player.Core.CanAttack = newWeapon != null;
            player.Core.CanAttack = false;
            player.Core.AttackBlocked += OnAttackBlocked;
        }

        void OnDisable()
        {
            if (armorLink != null) { armorLink.Dispose(); armorLink = null; }
        }

        void OnDestroy()
        {
            if (armorLink != null) { armorLink.Dispose(); armorLink = null; }
            if (Instance == this) Instance = null;
        }

        // OnEnable, not Awake: when the game switches between the 2D and 3D player, whichever one is active owns the weapon slot.
        void OnEnable()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            engine.Gear.Player = Weapon;   // saves keep the equipped weapon, and the bag screen can equip into it
            if (armorLink != null) armorLink.Dispose();
            armorLink = new ArmorStatLink(engine.Inventory.Equipment, engine.ItemDb, Combatant.Stats);
            if (started) return;
            started = true;
            if (startingWeaponId != 0)
            {
                var w = engine.Gear.Give(startingWeaponId);
                if (w != null) engine.Gear.EquipFromBag(Weapon, w);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var engine = EngineBootstrap.Engine;
            bool paused = engine != null && (engine.UiBlocking || engine.Conversation.Active);

            if (!paused)
            {
                Combatant.Tick(dt);
                Weapon.Tick(dt);
                var guard = Combatant.Shield;
                if (guard != null)
                {
                    player.Core.CanBlock = Weapon.Weapon != null && !guard.Broken;
                    guard.Tick(dt, player.Core.IsBlocking);
                }
            }

            if (autoEquipFromBag && engine != null && Weapon.Weapon == null && !IsDead)
            {
                foreach (var w in engine.Gear.AllInBag)   // AllInBag is a copy, so equipping inside the loop is safe
                {
                    engine.Gear.EquipFromBag(Weapon, w);
                    break;
                }
            }

            if (IsDead && Time.time >= respawnAt) Respawn();
            else if (!IsDead) TrackArrival(dt);
        }

        // A zone change or teleport moves the player, so the respawn spot has to move with them.
        void TrackArrival(float dt)
        {
            var host = SceneFlowHost.Instance;
            if (host != null && host.Flow != null && (!host.Flow.HasScene || host.Flow.IsTransitioning))
            {
                respawn.Arrive();
                respawnYaw = null;
                return;
            }
            var at = transform.position;
            respawn.Tick(dt, player.Core.Grounded, at.x, at.y, at.z);
        }

        /// <summary>Called by a Checkpoint: dying from now on brings the player back to this spot.</summary>
        public void ReachCheckpoint(Vector3 position, float yaw)
        {
            respawn.Reach(position.x, position.y, position.z);
            respawnYaw = yaw;
        }

        /// <summary>Puts the player back at the last checkpoint without hurting them (being seen while sneaking).</summary>
        public void ReturnToCheckpoint() { player.Warp(new Vector3(respawn.X, respawn.Y, respawn.Z)); }

        void OnSwingStarted(float facingX, float facingZ)
        {
            // The core's swing starts now; the weapon resolves the hit after its own wind-up. (x, z) is the ground plane.
            Weapon.TryAttack(new Vec2(facingX, facingZ));
        }

        void OnAttackBlocked()
        {
            var engine = EngineBootstrap.Engine;
            if (engine != null) engine.ShowToast("Equip a weapon first. Open your bag.");
        }

        void OnDied()
        {
            Weapon.CancelAttack();
            player.Core.Kill();
            Puppet.PlayDeath(false);   // stays down until the respawn
            respawnAt = Time.time + respawnDelay;
            var engine = EngineBootstrap.Engine;
            if (engine != null) engine.ShowToast("You were knocked out...");
        }

        void Respawn()
        {
            player.Warp(new Vector3(respawn.X, respawn.Y, respawn.Z));
            if (respawnYaw.HasValue)
            {
                float yaw = respawnYaw.Value * Mathf.Deg2Rad;
                player.Core.FaceToward(Mathf.Sin(yaw), Mathf.Cos(yaw));
            }
            Combatant.Health.Revive(1f);
            player.Core.Revive();
            if (Combatant.Shield != null) Combatant.Shield.Reset();
            Puppet.Revive();
        }

        /// <summary>The 3D player as a combatant: health, stats and level from CombatantBase, position on the ground plane (x, z).</summary>
        public sealed class PlayerCombatant3D : CombatantBase, IKnockbackable
        {
            readonly PlayerCombat3D owner;

            public PlayerCombatant3D(PlayerCombat3D owner) : base(1, CombatWorld.TeamPlayer, EngineBootstrap.Engine != null ? EngineBootstrap.Engine.PlayerLevels : null) { this.owner = owner; }

            public override Vec2 Position { get { return new Vec2(owner.transform.position.x, owner.transform.position.z); } }
            public override Vec2 Facing { get { return new Vec2(owner.player.Core.FacingX, owner.player.Core.FacingY); } }

            bool hitLanded;   // a dodged, blocked or missed hit must not shove either

            public void ApplyKnockback(Vec2 impulse)
            {
                if (!hitLanded || !CanBeShoved(impulse.Length)) return;
                owner.player.Shove(new Vector3(impulse.X, 0f, impulse.Y));
            }

            public override void ApplyDamage(DamageResult result)
            {
                hitLanded = false;
                if (Evades(result)) return;
                // TakeHit returns false when the roll's dodge frames (or death) swallow the hit, and raises the quest Dodge event.
                var enemy = result.Attacker as EnemyController3D.EnemyCombatant3D;
                // Before TakeHit, which flinches: a blocked hit must leave the guard up.
                var from = result.Attacker as CombatantBase;
                if (Shield != null && from != null && !IsStilled &&
                    Shield.TryBlock(Position, Facing, from.Position, result.Amount * (enemy != null ? enemy.DamageMultiplier : 1f))) return;
                if (!owner.player.TakeHit(enemy != null ? enemy.Key : null)) return;
                var source = result.Attacker as EnemyController3D.EnemyCombatant3D;
                if (source != null) result.Amount *= source.DamageMultiplier;
                if (TryGuard(result)) return;   // blocked: no damage, no flinch
                base.ApplyDamage(result);
                hitLanded = true;
                owner.Puppet.PlayHurt();
            }
        }
    }
}
