using Game.Combat;
using Game.Core;
using Game.WeaponBridge;
using Game.Weapons;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Puts the player into the weapon system. Add it to the same object as PlayerController.
    /// It builds the player's CombatantBase (health, stats, level) and WeaponController, feeds PlayerController's
    /// swing into the weapon's combo, takes enemy hits through PlayerController.TakeHit (so rolls still dodge and still
    /// raise the quest Dodge event), and hands the controller to engine.Gear so weapons equipped from the bag are the ones used.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerCombat : DamageableBehaviour
    {
        public static PlayerCombat Instance { get; private set; }

        [Header("Start")]
        [Tooltip("Weapon id from the WeaponDatabase to start holding. 0 = start unarmed.")]
        public int startingWeaponId = 0;
        [Tooltip("When nothing is held, equip the first weapon found in the bag (a quest reward, a pickup).")]
        public bool autoEquipFromBag = false;

        [Header("Vitals")]
        public float maxHealth = 100f;
        public float respawnDelay = 2.5f;

        public PlayerCombatant Combatant { get; private set; }
        public WeaponController Weapon { get; private set; }
        public bool IsDead { get { return !Combatant.IsAlive; } }
        public Vector2 Position2D { get { return transform.position; } }

        public override IDamageable Damageable { get { return Combatant; } }

        PlayerController player;
        Vector3 spawnPoint;
        float respawnAt;
        ArmorStatLink armorLink;   // worn armor -> Combatant.Stats (so "Def" reduces damage taken)

        void Awake()
        {
            Instance = this;
            player = GetComponent<PlayerController>();
            spawnPoint = transform.position;

            // The weapon system now decides what a swing hits; turn off the built-in cone check.
            player.useSimpleSword = false;

            Combatant = new PlayerCombatant(this);
            Combatant.Health.BaseMax = maxHealth;
            Combatant.Health.SetFull();
            Combatant.Health.Died += OnDied;

            Weapon = new WeaponController(Combatant, CombatWorld.Services);
            player.Core.AttackStarted += OnSwingStarted;

            // No weapon in the main hand, no attack.
            Weapon.WeaponChanged += (oldWeapon, newWeapon) => player.Core.CanAttack = newWeapon != null;
            player.Core.CanAttack = false;
            player.Core.AttackBlocked += OnAttackBlocked;

            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                engine.Gear.Player = Weapon;   // saves now keep the equipped weapon, and the bag screen can equip into it
                armorLink = new ArmorStatLink(engine.Inventory.Equipment, engine.ItemDb, Combatant.Stats);
                if (startingWeaponId != 0)
                {
                    var w = engine.Gear.Give(startingWeaponId);
                    if (w != null) engine.Gear.EquipFromBag(Weapon, w);
                }
            }
        }

        void OnDestroy()
        {
            if (armorLink != null) { armorLink.Dispose(); armorLink = null; }
            if (Instance == this) Instance = null;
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
        }

        void OnAttackBlocked()
        {
            var engine = EngineBootstrap.Engine;
            if (engine != null) engine.ShowToast("Equip a weapon first. Open your bag.");
        }

        void OnSwingStarted(float facingX, float facingY)
        {
            // PlayerController's swing animation starts now; the weapon resolves the hit after its own wind-up.
            Weapon.TryAttack(new Vec2(facingX, facingY));
        }

        void OnDied()
        {
            Weapon.CancelAttack();
            player.Core.Kill();
            respawnAt = Time.time + respawnDelay;
            var engine = EngineBootstrap.Engine;
            if (engine != null) engine.ShowToast("You were knocked out...");
        }

        void Respawn()
        {
            transform.position = spawnPoint;
            Combatant.Health.Revive(1f);
            player.Core.Revive();
        }

        /// <summary>The player as a combatant: health, stats and level from CombatantBase, position from the Transform.</summary>
        public sealed class PlayerCombatant : CombatantBase
        {
            readonly PlayerCombat owner;

            public PlayerCombatant(PlayerCombat owner) : base(1, CombatWorld.TeamPlayer, EngineBootstrap.Engine != null ? EngineBootstrap.Engine.PlayerLevels : null) { this.owner = owner; }

            public override Vec2 Position { get { return new Vec2(owner.transform.position.x, owner.transform.position.y); } }
            public override Vec2 Facing { get { return new Vec2(owner.player.Core.FacingX, owner.player.Core.FacingY); } }

            public override void ApplyDamage(DamageResult result)
            {
                // PlayerController.TakeHit returns false when the roll's dodge frames (or death) swallow the hit,
                // and raises the quest Dodge event for the attacker's key.
                var enemy = result.Attacker as EnemyController.EnemyCombatant;
                if (!owner.player.TakeHit(enemy != null ? enemy.Key : null)) return;
                base.ApplyDamage(result);
            }
        }
    }
}
