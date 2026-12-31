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
    /// A 3D enemy for the weapon system (the 3D sibling of EnemyController). It has health, takes weapon damage and knockback,
    /// flinches when hit and falls over when it dies (CombatPuppet: the Animator when it has the parameters, a procedural flinch
    /// and fall otherwise). When it dies it raises the quest Defeat event for its key, drops its loot as a WorldPickup (or straight
    /// into the bag) and gives the player XP. Put an optional BrainHost on the same object (Wander, Flee, Enemy...) to make it move.
    ///
    /// It swings a weapon (Weapon Id) with the same weapon system the player uses: when its BrainHost asks to attack, it swings,
    /// stands still through the wind-up (the dodge window), and the hit lands on the player through PlayerController3D.TakeHit.
    /// Wander and Flee brains never ask, so a rabbit stays harmless.
    ///
    /// Tier makes it an Elite, MiniBoss or Boss: tougher, worth more, with its own default weapon (the numbers are in EnemyTiers).
    /// Phases (on the BrainHost) make it fight differently as it gets hurt.
    ///
    /// Needs a Collider (a CharacterController counts) so weapons can find it.
    /// It is still an IHittable, so PlayerController3D's simple sword (useSimpleSword) keeps working too.
    /// </summary>
    public sealed class EnemyController3D : DamageableBehaviour, IHittable, IPoolable
    {
        [Header("Identity")]
        [Tooltip("The quest Defeat key, for example rabbit. Must match the Defeat(...) leaf in your quest (case-sensitive).")]
        public string key = "rabbit";
        [Tooltip("Normal, Elite, MiniBoss or Boss. Multiplies health and XP, adds Attack and Defense, and sets the default weapon (the numbers are in EnemyTiers). Max Health below is the Normal value.")]
        public EnemyTier tier = EnemyTier.Normal;
        public float maxHealth = 12f;
        [Tooltip("How wide it is to the weapon system: a target is hit when any part of this circle is inside the swing.")]
        public float radius = 0.4f;

        [Header("Combat")]
        [Tooltip("Weapon id from the WeaponDatabase. 0 = the tier's default (Beast Claw, Elite Rend, Brute Slam, Titan Cleave). Keep the BrainHost's Attack Range a little under the weapon's reach.")]
        public int weaponId = 0;
        [Tooltip("The weapon's level, so its damage grows. A spawner's Min/Max Level sets it for pooled enemies.")]
        public int level = 1;

        [Tooltip("Multiplies every hit this enemy lands on the player.")]
        public float damageMultiplier = 1f;

        [Header("Shield (Axe and Shield weapon only)")]
        [Tooltip("Damage the shield stops before it breaks. Multiplied by the tier's health multiplier. 0 = no blocking.")]
        public float guardStrength = 30f;
        [Tooltip("The shield comes up when the player is this close.")]
        public float guardRange = 3.5f;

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
        [Tooltip("Optional. The name of a table in LootTables (a field such as Rabbit). It replaces the single item above, so a Boss can drop several things.")]
        public string lootTableName;

        [Header("Feedback")]
        public float knockbackSpeed = 6f;
        public float knockbackDecay = 14f;
        [Tooltip("Optional. Provoked when hit, so an Enemy or Flee brain reacts.")]
        public BrainHost brain;
        [Tooltip("Optional. Which child is animated and which Animator plays. Empty = the first child, and an Animator found on this object or below.")]
        public CombatPuppet puppet;

        /// <summary>Set this from code to define drops (it wins over Loot Table Name and the single item).</summary>
        public LootTable Loot { get; set; }

        /// <summary>Raised when the BrainHost starts a new phase. The argument is its index in the BrainHost's Phases.</summary>
        public event System.Action<int> PhaseChanged;

        public EnemyCombatant3D Combatant { get; private set; }
        public WeaponController Weapon { get; private set; }
        public EnemyTierProfile Profile { get; private set; }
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
            Profile = EnemyTiers.Get(tier);
            if (key == "jedburg_spar") BecomeRelentless();   // before the weapon is equipped and the brain rebuilt

            Combatant = new EnemyCombatant3D(this);
            Combatant.Health.BaseMax = maxHealth * Profile.HealthMultiplier;
            Combatant.Health.SetFull();
            Combatant.Stats.SetBase(StatId.Attack, Profile.AttackBonus);
            Combatant.Stats.SetBase(StatId.Defense, Profile.DefenseBonus);
            Combatant.Health.Damaged += OnDamaged;
            Combatant.Health.Died += Die;

            if (puppet == null) puppet = GetComponent<CombatPuppet>();
            if (puppet == null) puppet = gameObject.AddComponent<CombatPuppet>();
            puppet.Bind(null, null);

            // The weapon is the player's weapon system, aimed the other way. The puppet shows each swing (its wind-up is the telegraph).
            Weapon = new WeaponController(Combatant, CombatWorld.Services);
            Weapon.AttackStarted += (step, comboIndex) => puppet.PlayAttack(step, comboIndex, Weapon.AttackSpeed);
            EquipWeapon();

            // Taunt: engage even from outside aggro range.
            Combatant.Status.Applied += id => { if (id == Game.Abilities.StatusIds.Taunted && brain != null) brain.Provoke(); };
            // Disarm and Puppet Hand drop a swing already on the way.
            Combatant.Status.Applied += id => { if (id == Game.Abilities.StatusIds.Disarmed || id == Game.Abilities.StatusIds.Puppeted
                || id == Game.Abilities.StatusIds.Feared || id == Game.Abilities.StatusIds.Turned) Weapon.CancelAttack(); };
            if (brain != null)
            {
                brain.AttackRequested += OnBrainAttack;
                brain.PhaseChanged += OnBrainPhaseChanged;
                if (!Mathf.Approximately(Profile.SpeedMultiplier, 1f))
                {
                    brain.walkSpeed *= Profile.SpeedMultiplier;
                    brain.runSpeed *= Profile.SpeedMultiplier;
                    brain.Rebuild();   // the brain was built from the old speeds if its own Awake ran first
                }
            }

            // Remembered so a pooled enemy gets its colliders back when it is put into the world again.
            colliders = GetComponentsInChildren<Collider>(true);
            colliderWasOn = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++) colliderWasOn[i] = colliders[i].enabled;

            if (Loot == null && !string.IsNullOrEmpty(lootTableName))
            {
                Loot = LootTables.Find(lootTableName);
                if (Loot == null)
                    Debug.LogError("'" + name + "' has lootTableName '" + lootTableName + "', but LootTables has no field with that name.", this);
            }

            if (!string.IsNullOrEmpty(lootItemId))
            {
                loot = InteractableIds.FindItem(lootItemId);
                if (loot == null)
                    Debug.LogError("'" + name + "' has lootItemId '" + lootItemId + "', but no Item with that id is declared (see JourneyToTheEndModel.Items).", this);
            }
        }

        // Aggressive, not strong: he charges from anywhere near, never gives up and swings far more often, for a little
        // less per hit. Set here rather than in the scene, so rebuilding the open world keeps it. Tune him with these numbers
        // and with his weapon in CombatWorld.
        void BecomeRelentless()
        {
            weaponId = CombatWorld.FrenzyId;
            knockbackSpeed = 2f;             // hard to shove off you
            if (brain == null) return;
            brain.aggroRange = 45f;          // covers the whole of his trigger
            brain.loseAggroRange = 80f;
            brain.leashRange = 0f;           // 0 = follows you as far as you run
            brain.reactionTime = 0f;
            brain.usesVision = false;        // no sneaking past his eyes
            brain.fleeBelowHealth = 0f;
            brain.runSpeed = 5.5f;           // faster than your walk (2.5), slower than your sprint (6.5)
            brain.turnSpeed = 1080f;
            brain.Rebuild();
        }

        void Start()
        {
            var boss = BossBook.For(key, tier);
            if (boss == null) return;
            var fight = GetComponent<BossEncounter>();
            if (fight == null) fight = gameObject.AddComponent<BossEncounter>();
            fight.Init(this, boss);
        }

        /// <summary>Pool hook: runs each time the spawn pool puts this enemy into the world. Wipes what the last life left behind.</summary>
        public void OnSpawned(SpawnRequest request)
        {
            if (Combatant == null) return;   // Awake does the first setup

            StopAllCoroutines();
            Dead = false;
            knock = Vector3.zero;
            Combatant.Status.Clear();
            if (Combatant.Shield != null) Combatant.Shield.Reset();
            if (request.Level > 0) level = request.Level;
            Combatant.Health.Revive(1f);
            Weapon.CancelAttack();
            EquipWeapon();   // back to the opening weapon: a Boss's last phase must not carry over to its next life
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
            if (Dead) return;

            var engine = EngineBootstrap.Engine;
            bool frozen = engine != null && (engine.UiBlocking || engine.Conversation.Active);
            if (!frozen)
            {
                Combatant.Tick(Time.deltaTime);
                if (!Combatant.IsStilled) Weapon.Tick(Time.deltaTime);   // time stop holds the swing
                if (!Combatant.IsStilled) TickShield(Time.deltaTime);
            }

            if (brain != null)
            {
                brain.SelfHealth01 = Combatant.Health.Fraction;           // phases and Flee Below Health read this
                brain.HoldPosition = Weapon.State != AttackState.Idle || GuardIsBroken    // stand still while swinging or stunned
                                     || Combatant.Status.Has(Game.Abilities.StatusIds.Puppeted) || Combatant.Status.Has(Game.Abilities.StatusIds.Feared) || Combatant.Status.Has(Game.Abilities.StatusIds.Turned);
            }

            // Puppet Hand: walk the way the player is facing.
            var puppeteer = PlayerCombatLink.Combatant;
            if (!frozen && puppeteer != null && !Combatant.IsStilled && cc != null && cc.enabled && Combatant.Status.Has(Game.Abilities.StatusIds.Puppeted))
                cc.SimpleMove(new Vector3(puppeteer.Facing.X, 0f, puppeteer.Facing.Y).normalized * 2f);

            // Fear Thread: run straight away from the player.
            if (!frozen && puppeteer != null && !Combatant.IsStilled && cc != null && cc.enabled && Combatant.Status.Has(Game.Abilities.StatusIds.Feared))
            {
                var away = Combatant.Position - puppeteer.Position;
                cc.SimpleMove(new Vector3(away.X, 0f, away.Y).normalized * 3f);
            }

            if (Combatant.IsStilled || knock.sqrMagnitude < 0.0001f) return;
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
            if (away.sqrMagnitude > 0.0001f) knock = away.normalized * knockbackSpeed * Profile.KnockbackMultiplier;

            Combatant.Health.Damage(damage);   // the same path a weapon hit takes: Damaged, then Died if it was lethal
        }

        void OnDamaged(float amount)
        {
            if (brain != null) brain.Provoke();
            if (Profile.Flinches) puppet.PlayHurt();
        }

        // ------------------------------------------------------------------ attacking

        /// <summary>The weapon this enemy opens with: its Weapon Id, or the tier's default when that is 0.</summary>
        int OpeningWeaponId { get { return weaponId != 0 ? weaponId : Profile.DefaultWeaponId; } }

        void EquipWeapon() { EquipWeapon(OpeningWeaponId); }

        public void EquipWeapon(int id)
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;   // not up yet: the next spawn equips it

            WeaponData data;
            if (!engine.WeaponDb.TryGet(id, out data))
            {
                Debug.LogError("'" + name + "' wants weapon id " + id + ", but no weapon with that id is registered (CombatWorld registers the enemy weapons, see EnemyWeapons).", this);
                return;
            }
            Weapon.Equip(engine.WeaponDb.Create(id, level));   // Equip also cancels a swing in progress
            EquipShield(id);
        }

        bool GuardIsBroken { get { return Combatant.Shield != null && Combatant.Shield.Broken; } }

        // Only the axe and shield weapon carries a shield, so a phase that swaps weapons drops it too.
        void EquipShield(int id)
        {
            if (id != EnemyWeapons.AxeAndShield || guardStrength <= 0f)
            {
                Combatant.Shield = null;
                puppet.SetBlocking(false);
                return;
            }
            var shield = new ShieldGuard { Strength = guardStrength * Profile.HealthMultiplier };
            shield.Blocked += () => { if (brain != null) brain.Provoke(); };
            shield.GuardBroken += () => puppet.PlayGuardBroken();
            Combatant.Shield = shield;
        }

        void TickShield(float dt)
        {
            var shield = Combatant.Shield;
            if (shield == null) return;
            var player = PlayerCombatLink.Combatant;
            bool near = player != null && player.IsAlive && (player.Position - Combatant.Position).Length <= guardRange;
            shield.Tick(dt, near && Weapon.State == AttackState.Idle);
            puppet.SetBlocking(shield.Raised);
        }

        void OnBrainAttack(Vector2 aim)
        {
            if (Dead || Weapon.State != AttackState.Idle || GuardIsBroken) return;
            if (Combatant.Status.Has(Game.Abilities.StatusIds.Disarmed) || Combatant.Status.Has(Game.Abilities.StatusIds.Puppeted)
                || Combatant.Status.Has(Game.Abilities.StatusIds.Feared) || Combatant.Status.Has(Game.Abilities.StatusIds.Turned)) return;
            if (Weapon.TryAttack(new Vec2(aim.x, aim.y)) && brain != null) brain.HoldPosition = true;   // this frame already
        }

        void OnBrainPhaseChanged(int index)
        {
            var phase = brain != null ? brain.CurrentPhase : null;
            if (phase != null && phase.weaponId != 0) EquipWeapon(phase.weaponId);
            if (PhaseChanged != null) PhaseChanged(index);
        }

        void Die()
        {
            Dead = true;
            var engine = EngineBootstrap.Engine;
            if (engine != null)
            {
                engine.RaiseQuestEvent(ConditionTypes.Defeat, key);
                // The Collect quest event is raised when the pickup is collected (WorldPickup calls GiveLoot).
                if (Loot != null)
                {
                    foreach (var drop in Loot.Roll()) Drop(engine, drop.Key, drop.Value);
                }
                else if (loot != null && Random.value <= lootChance)
                {
                    Drop(engine, loot, Mathf.Max(1, lootAmount));
                }
            }

            AwardXp();

            // It stays in the scene while the death plays, but can't be hit, bumped or walked into any more.
            Weapon.CancelAttack();
            if (brain != null) { brain.enabled = false; brain.HoldPosition = false; }
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            StartCoroutine(ReleaseAfter(puppet.PlayDeath(true)));
        }

        /// <summary>Gives the player this enemy's XP. Also used by enemies that retreat instead of dying.</summary>
        public void AwardXp()
        {
            var engine = EngineBootstrap.Engine;
            var player = PlayerCombatLink.Combatant;
            int award = Mathf.RoundToInt(xp * Profile.XpMultiplier);
            award = Mathf.Max(award, XpRewards.Floor(key));
            if (player != null && award > 0 && !player.Levels.IsMaxLevel)
            {
                int gained = player.Levels.AddXp(award);
                if (engine != null)
                    engine.ShowToast("+" + award + " XP" + (gained > 0 ? "  Level " + player.Levels.Level + "!" : "  (" + player.Levels.CurrentXp + " / " + player.Levels.XpToNext + ")"));
            }
        }

        void Drop(GameEngine engine, Item item, int amount)
        {
            if (dropToWorld) WorldPickup.Spawn(item, amount, transform.position, pickupPrefab);
            else engine.GiveLoot(item, amount);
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
        public sealed class EnemyCombatant3D : CombatantBase, IKnockbackable, Game.Abilities.IWeak
        {
            readonly EnemyController3D owner;

            public EnemyCombatant3D(EnemyController3D owner)
                : base(CombatWorld.NextEntityId(), CombatWorld.TeamEnemy, new Game.Progression.LevelSystem())
            {
                this.owner = owner;
            }

            /// <summary>The quest key. PlayerCombat3D reads this so a dodged hit raises the right Dodge event.</summary>
            public string Key { get { return owner.key; } }
            public bool IsWeak { get { return owner.Profile.Tier == EnemyTier.Normal; } }
            public float DamageMultiplier { get { return owner.damageMultiplier; } }

            public override Vec2 Position { get { return new Vec2(owner.transform.position.x, owner.transform.position.z); } }
            public override Vec2 Facing { get { return new Vec2(owner.transform.forward.x, owner.transform.forward.z); } }
            public override float Radius { get { return owner.radius; } }

            public void ApplyKnockback(Vec2 impulse)
            {
                if (IsStilled) return;   // frozen in time: nothing pushes it
                owner.knock += new Vector3(impulse.X, 0f, impulse.Y) * owner.Profile.KnockbackMultiplier;
            }
        }
    }
}
