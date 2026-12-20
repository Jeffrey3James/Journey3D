using GameCore;
using Game.Combat;
using Game.Core;
using Game.Spawning;
using Game.Weapons;
using GameModel;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A basic enemy that uses the same weapon system as the player: chases when the player is in aggro range, stops
    /// and swings when in attack range (the wind-up is the dodge window). Needs a Collider2D so weapons can hit it.
    /// When it dies it raises the quest Defeat event for its key, drops loot into the bag and gives the player XP.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyController : DamageableBehaviour, IPoolable
    {
        [Header("Identity")]
        [Tooltip("The quest Defeat key, for example rabbit, crow, boar. Must match the Defeat(...) leaf in your quest.")]
        public string key = "rabbit";
        public int level = 1;
        public float maxHealth = 20f;
        public float radius = 0.5f;

        [Header("Behaviour")]
        public float moveSpeed = 2f;
        public float aggroRange = 6f;
        public float attackRange = 1.1f;
        [Tooltip("Weapon id from the WeaponDatabase. 100 is the built-in Beast Claw.")]
        public int weaponId = CombatWorld.BeastClawId;
        public float knockbackDecay = 12f;

        [Header("Brain (optional)")]
        [Tooltip("Optional. When set (or found on this object), the BrainHost decides movement and attacks instead of the built-in chase logic.")]
        public BrainHost brain;

        [Header("Rewards")]
        public int xp = 10;
        [Tooltip("Item id (an ItemDefinition id such as rabbit_meat). Empty = no drop.")]
        public string lootItemId;
        public int lootAmount = 1;
        [Range(0f, 1f)] public float lootChance = 1f;
        [Tooltip("On: loot is left on the ground as WorldPickups. Off: it goes straight into the bag.")]
        public bool dropToWorld = true;
        [Tooltip("Optional art for dropped items (a prefab with a SpriteRenderer). Empty = a small coloured dot.")]
        public GameObject pickupPrefab;

        /// <summary>
        /// Set this from code to define drops, e.g. enemy.Loot = new LootTable().Always(Items.rabbitMeat, 1, 3).
        /// When set it replaces the single-item fields above.
        /// </summary>
        public LootTable Loot { get; set; }

        public EnemyCombatant Combatant { get; private set; }
        public WeaponController Weapon { get; private set; }
        public override IDamageable Damageable { get { return Combatant; } }

        Rigidbody2D rb;
        Vector2 desired;
        Vector2 knock;
        Vector2 facing = Vector2.right;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            if (GetComponent<StatusPresenter>() == null) gameObject.AddComponent<StatusPresenter>();   // shows time stop, holds the resistance

            Combatant = new EnemyCombatant(this);
            Combatant.Health.BaseMax = maxHealth;
            Combatant.Health.SetFull();
            Combatant.Health.Died += OnDied;

            Weapon = new WeaponController(Combatant, CombatWorld.Services);

            if (brain == null) brain = GetComponent<BrainHost>();
            if (brain != null)
            {
                brain.drivesMovement = false;   // this class moves the body; the brain only decides
                Combatant.Health.Damaged += delegate (float amount) { brain.Provoke(); };
            }

            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                // Equipped by hand (not from the bag), so it has no item and can't be dropped as one.
                Weapon.Equip(engine.WeaponDb.Create(weaponId, level));
            }
        }

        // ------------------------------------------------------------------ pooling

        /// <summary>
        /// Runs every time the spawn pool puts this enemy into the world (the first time too, right after Awake).
        /// Wipes what the last life left behind: health, swing in progress, knockback, brain memory, weapon level.
        /// </summary>
        public void OnSpawned(SpawnRequest request)
        {
            if (Combatant == null) return;   // not built yet; Awake does the first setup
            if (request.Level > 0) level = request.Level;

            desired = Vector2.zero;
            knock = Vector2.zero;
            facing = Vector2.right;

            Combatant.Status.Clear();
            Weapon.CancelAttack();
            Combatant.Health.Revive(1f);

            var engine = EngineBootstrap.Engine;
            if (engine != null) Weapon.Equip(engine.WeaponDb.Create(weaponId, level));

            if (brain != null) brain.ResetForSpawn();
        }

        public void OnDespawned()
        {
            desired = Vector2.zero;
            knock = Vector2.zero;
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            bool frozen = engine != null && (engine.UiBlocking || engine.Conversation.Active);
            float dt = Time.deltaTime;

            desired = Vector2.zero;
            if (frozen) return;

            Combatant.Tick(dt);
            if (Combatant.IsStilled) { knock = Vector2.zero; return; }   // time stop: no thinking, no swinging, no sliding
            Weapon.Tick(dt);
            knock = Vector2.MoveTowards(knock, Vector2.zero, knockbackDecay * dt);

            if (brain != null)
            {
                brain.SelfHealth01 = Combatant.Health.Fraction;
                var cmd = brain.Think(dt);
                if (cmd.Face.SqrLength > 0.0001f) facing = new Vector2(cmd.Face.X, cmd.Face.Y).normalized;
                if (Weapon.State != AttackState.Idle) return;   // stand still while swinging
                if (cmd.Attack) Weapon.TryAttack(cmd.Aim);
                else desired = new Vector2(cmd.Move.X, cmd.Move.Y);
                return;
            }

            var target = PlayerCombat.Instance;
            if (target == null || target.IsDead) return;
            if (Weapon.State != AttackState.Idle) return;   // stand still while swinging

            Vector2 to = target.Position2D - (Vector2)transform.position;
            float dist = to.magnitude;
            if (dist > aggroRange) return;

            Vector2 dir = dist > 0.001f ? to / dist : facing;
            facing = dir;

            if (dist > attackRange) desired = dir * moveSpeed;
            else Weapon.TryAttack(new Vec2(dir.x, dir.y));
        }

        void FixedUpdate()
        {
            var v = desired * Combatant.MoveScale + knock;
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }

        void OnDied()
        {
            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                engine.RaiseQuestEvent(ConditionTypes.Defeat, key);

                // GiveLoot (used by WorldPickup too) raises the quest Collect event, so "bring home 2 rabbit meat" counts.
                if (Loot != null)
                {
                    foreach (var drop in Loot.Roll())
                        Drop(engine, drop.Key, drop.Value);
                }
                else if (!string.IsNullOrEmpty(lootItemId) && UnityEngine.Random.value <= lootChance)
                    Drop(engine, new Item(lootItemId), Mathf.Max(1, lootAmount));
            }

            var player = PlayerCombat.Instance;
            if (player != null && xp > 0) player.Combatant.Levels.AddXp(xp);

            // Back to the pool when it came from a spawner; destroyed as before when it was placed by hand.
            PooledObject.ReleaseOrDestroy(gameObject, DespawnReason.Died);
        }

        void Drop(GameEngine engine, Item item, int amount)
        {
            if (dropToWorld) WorldPickup.Spawn(item, amount, transform.position, pickupPrefab);
            else engine.GiveLoot(item, amount);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, aggroRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }

        /// <summary>The enemy as a combatant. Knockback from weapon hits pushes it back.</summary>
        public sealed class EnemyCombatant : CombatantBase, IKnockbackable
        {
            readonly EnemyController owner;

            public EnemyCombatant(EnemyController owner)
                : base(CombatWorld.NextEntityId(), CombatWorld.TeamEnemy, new Game.Progression.LevelSystem())
            {
                this.owner = owner;
            }

            /// <summary>The quest key. PlayerCombat reads this so a dodged hit raises the right Dodge event.</summary>
            public string Key { get { return owner.key; } }

            public override Vec2 Position { get { return new Vec2(owner.transform.position.x, owner.transform.position.y); } }
            public override Vec2 Facing { get { return new Vec2(owner.facing.x, owner.facing.y); } }
            public override float Radius { get { return owner.radius; } }

            public void ApplyKnockback(Vec2 impulse)
            {
                if (IsStilled) return;   // frozen in time: nothing pushes it
                owner.knock += new Vector2(impulse.X, impulse.Y);
            }
        }
    }
}
