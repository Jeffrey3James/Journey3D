using System.Collections;
using Game.Combat;
using Game.Core;
using Game.Spawning;
using Game.Weapons;
using GameCore;
using GameModel;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A 3D target for the weapon system (the 3D sibling of EnemyController, without the attacking). It has health, takes weapon
    /// damage and knockback, flinches when hit and falls over when it dies (CombatPuppet: the Animator when it has the parameters,
    /// a procedural flinch and fall otherwise). When it dies it raises the quest Defeat event for its key, drops its loot as a
    /// WorldPickup (or straight into the bag) and gives the player XP. Put an optional BrainHost on the same object (Wander, Flee...)
    /// to make it move.
    ///
    /// Needs a Collider (a CharacterController counts) so weapons can find it. It does not attack the player yet.
    /// It is still an IHittable, so PlayerController3D's simple sword (useSimpleSword) keeps working too.
    /// </summary>
    public sealed class EnemyController3D : DamageableBehaviour, IHittable, IPoolable
    {
        [Header("Identity")]
        [Tooltip("The quest Defeat key, for example rabbit. Must match the Defeat(...) leaf in your quest (case-sensitive).")]
        public string key = "rabbit";
        public float maxHealth = 12f;
        [Tooltip("How wide it is to the weapon system: a target is hit when any part of this circle is inside the swing.")]
        public float radius = 0.4f;

        [Header("Rewards")]
        public int xp = 10;
        [Tooltip("An Item id declared in a class marked [InteractableIds], e.g. rabbit_meat. Empty = no drop.")]
        public string lootItemId = "rabbit_meat";
        public int lootAmount = 1;
        [Range(0f, 1f)] public float lootChance = 1f;

        [Tooltip("On: loot is left on the ground as a WorldPickup the player walks into (like the 2D EnemyController). Off: it goes straight into the bag.")]
        public bool dropToWorld = true;
        [Tooltip("Optional art for the dropped item (the same prefab you use in 2D works: a SpriteRenderer turns to face the camera). Empty = a small coloured dot.")]
        public GameObject pickupPrefab;

        [Header("Feedback")]
        public float knockbackSpeed = 6f;
        public float knockbackDecay = 14f;
        [Tooltip("Optional. Provoked when hit, so an Enemy or Flee brain reacts.")]
        public BrainHost brain;
        [Tooltip("Optional. Which child is animated and which Animator plays. Empty = the first child, and an Animator found on this object or below.")]
        public CombatPuppet puppet;

        public EnemyCombatant3D Combatant { get; private set; }
        public override IDamageable Damageable { get { return Combatant; } }

        public float CurrentHealth { get { return Combatant.Health.Current; } }
        public bool Dead { get; private set; }

        CharacterController cc;
        Vector3 knock;
        Item loot;
        Collider[] colliders;
        bool[] colliderWasOn;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            if (brain == null) brain = GetComponent<BrainHost>();
            CombatWorld.EnsureExists();

            if (GetComponent<StatusPresenter>() == null) gameObject.AddComponent<StatusPresenter>();   // shows time stop, holds the resistance

            Combatant = new EnemyCombatant3D(this);
            Combatant.Health.BaseMax = maxHealth;
            Combatant.Health.SetFull();
            Combatant.Health.Damaged += OnDamaged;
            Combatant.Health.Died += Die;

            if (puppet == null) puppet = GetComponent<CombatPuppet>();
            if (puppet == null) puppet = gameObject.AddComponent<CombatPuppet>();
            puppet.Bind(null, null);

            // Remembered so a pooled enemy gets its colliders back when it is put into the world again.
            colliders = GetComponentsInChildren<Collider>(true);
            colliderWasOn = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++) colliderWasOn[i] = colliders[i].enabled;

            if (!string.IsNullOrEmpty(lootItemId))
            {
                loot = InteractableIds.FindItem(lootItemId);
                if (loot == null)
                    Debug.LogError("'" + name + "' has lootItemId '" + lootItemId + "', but no Item with that id is declared (see JourneyToTheEndModel.Items).", this);
            }
        }

        /// <summary>Pool hook: runs each time the spawn pool puts this enemy into the world. Wipes what the last life left behind.</summary>
        public void OnSpawned(SpawnRequest request)
        {
            if (Combatant == null) return;   // Awake does the first setup

            StopAllCoroutines();
            Dead = false;
            knock = Vector3.zero;
            Combatant.Status.Clear();
            Combatant.Health.Revive(1f);
            puppet.Revive();

            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = colliderWasOn[i];
            if (brain != null) { brain.enabled = true; brain.ResetForSpawn(); }
        }

        public void OnDespawned()
        {
            knock = Vector3.zero;
            StopAllCoroutines();
        }

        void Update()
        {
            // Statuses tick here (this class did not tick its Combatant before); paused while a menu or conversation is open.
            var engine = EngineBootstrap.Engine;
            bool paused = engine != null && (engine.UiBlocking || engine.Conversation.Active);
            if (!Dead && !paused) Combatant.Tick(Time.deltaTime);

            if (Dead || Combatant.IsStilled || knock.sqrMagnitude < 0.0001f) return;
            var step = knock * Time.deltaTime;
            if (cc != null && cc.enabled) cc.Move(step);
            else transform.position += step;
            knock = Vector3.MoveTowards(knock, Vector3.zero, knockbackDecay * Time.deltaTime);
        }

        /// <summary>IHittable, for the simple sword. 'from' is the attacker's position on the ground plane (x, z).</summary>
        public void Hit(float damage, Vector2 from)
        {
            if (Dead) return;

            var away = new Vector3(transform.position.x - from.x, 0f, transform.position.z - from.y);
            if (away.sqrMagnitude > 0.0001f) knock = away.normalized * knockbackSpeed;

            Combatant.Health.Damage(damage);   // the same path a weapon hit takes: Damaged, then Died if it was lethal
        }

        void OnDamaged(float amount)
        {
            if (brain != null) brain.Provoke();
            puppet.PlayHurt();
        }

        void Die()
        {
            Dead = true;
            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                engine.RaiseQuestEvent(ConditionTypes.Defeat, key);
                // The Collect quest event is raised when the pickup is collected (WorldPickup calls GiveLoot).
                if (loot != null && Random.value <= lootChance)
                {
                    int n = Mathf.Max(1, lootAmount);
                    if (dropToWorld) WorldPickup.Spawn(loot, n, transform.position, pickupPrefab);
                    else engine.GiveLoot(loot, n);
                }
            }

            var player = PlayerCombatLink.Combatant;
            if (player != null && xp > 0) player.Levels.AddXp(xp);

            // It stays in the scene while the death plays, but can't be hit, bumped or walked into any more.
            if (brain != null) brain.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            StartCoroutine(ReleaseAfter(puppet.PlayDeath(true)));
        }

        // Back to the pool when it came from a spawner; destroyed when it was placed by hand. After the death has played.
        IEnumerator ReleaseAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            PooledObject.ReleaseOrDestroy(gameObject, DespawnReason.Died);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius);
        }

        /// <summary>The enemy as a combatant. Knockback from weapon hits pushes it back; position is on the ground plane (x, z).</summary>
        public sealed class EnemyCombatant3D : CombatantBase, IKnockbackable
        {
            readonly EnemyController3D owner;

            public EnemyCombatant3D(EnemyController3D owner)
                : base(CombatWorld.NextEntityId(), CombatWorld.TeamEnemy, new Game.Progression.LevelSystem())
            {
                this.owner = owner;
            }

            /// <summary>The quest key. PlayerCombat3D reads this so a dodged hit raises the right Dodge event.</summary>
            public string Key { get { return owner.key; } }

            public override Vec2 Position { get { return new Vec2(owner.transform.position.x, owner.transform.position.z); } }
            public override Vec2 Facing { get { return new Vec2(owner.transform.forward.x, owner.transform.forward.z); } }
            public override float Radius { get { return owner.radius; } }

            public void ApplyKnockback(Vec2 impulse)
            {
                if (IsStilled) return;   // frozen in time: nothing pushes it
                owner.knock += new Vector3(impulse.X, 0f, impulse.Y);
            }
        }
    }
}
