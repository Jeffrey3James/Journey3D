using Game.Abilities;
using Game.Core;
using Game.Progression;
using Game.Vitals;
using Game.Weapons;

namespace Game.Combat
{
    /// <summary>
    /// Optional glue: stats + health + level wired together and already implementing the weapon system's
    /// interfaces. Subclass it, supply Position/Facing, and you can wield weapons and be hit.
    /// </summary>
    public abstract class CombatantBase : IWielder, IDamageable, IHealthPool, IStatusReceiver, IStatusReadout
    {
        public readonly StatSheet Stats = new StatSheet();
        public readonly Health Health = new Health();
        public readonly LevelSystem Levels;
        public readonly LevelStatGrowth Growth = new LevelStatGrowth();

        /// <summary>Statuses on this combatant (slow, brace, time stop...). Ticked by Tick().</summary>
        public readonly StatusHost Status;

        private readonly int _entityId;
        private readonly int _team;

        protected CombatantBase(int entityId, int team, LevelSystem levels = null)
        {
            _entityId = entityId;
            _team = team;
            Levels = levels ?? new LevelSystem();
            Status = new StatusHost(StatusRegistry.Default, Stats);
            // Damage taken while time is stopped lands in one lump when it resumes.
            Status.DamageReleased += amount => Health.Damage(amount);
            Health.Died += () => Status.Clear();
            Stats.Changed += ApplyHealthStats;
            Levels.LevelUp += (oldLevel, newLevel) => OnLevelChanged(newLevel);
            OnLevelChanged(Levels.Level);
        }

        public float MaxHealth { get { return Health.Max; } }

        private readonly object _healthStats = new object();
        private float _maxHealthPercent, _regenPercent;

        // Buffs that live on Health rather than on the stat sheet.
        private void ApplyHealthStats()
        {
            float max = Stats.GetStat(StatId.MaxHealthPercent), regen = Stats.GetStat(StatId.RegenPercent);
            if (max == _maxHealthPercent && regen == _regenPercent) return;
            _maxHealthPercent = max; _regenPercent = regen;
            Health.RemoveModifiers(_healthStats);
            Health.AddModifier(_healthStats, 0f, max);
            Health.RegenPerSecond = Health.Max * regen / 100f / 5f;   // regen% of max every 5s
            Health.RegenDelay = 5f;
        }

        // Host supplies these (read from your Transform, or your own movement code).
        public abstract Vec2 Position { get; }
        public abstract Vec2 Facing { get; }
        public virtual float Radius { get { return 0.5f; } }

        public int EntityId { get { return _entityId; } }
        public int Team { get { return _team; } }
        public int Level { get { return Levels.Level; } }
        public bool IsAlive { get { return Health.IsAlive; } }

        public float GetStat(StatId stat) { return Stats.GetStat(stat); }
        /// <summary>Set by the ability layer. Returns true when a block swallows the hit.</summary>
        public System.Func<DamageResult, bool> Guard;
        public bool TryGuard(DamageResult result) { return Guard != null && Guard(result); }

        /// <summary>A held shield, if this combatant carries one.</summary>
        public ShieldGuard Shield;

        public virtual void ApplyDamage(DamageResult result)
        {
            var source = result.Attacker as CombatantBase;
            if (source != null && source.Status.Has(StatusIds.Dulled)) result.Amount *= 0.8f;
            if (source != null && source.Status.Has(StatusIds.Beast)) result.Amount *= 1.25f;
            if (Status.Has(StatusIds.Stoneskin)) result.Amount *= 0.75f;
            if (Status.Has(StatusIds.Sundered)) result.Amount *= 1.1f;
            if (TryGuard(result)) return;
            if (Shield != null && source != null && !IsStilled && Shield.TryBlock(Position, Facing, source.Position, result.Amount)) return;
            if (Status.TryBankDamage(result.Amount)) return;   // stilled: banked until time resumes
            Health.Damage(result.Amount);
        }

        public bool IsStilled { get { return Status.IsStilled; } }
        public float MoveScale { get { return Status.MoveScale; } }
        public void ApplyStatus(int statusId, float duration, int sourceEntityId) { Status.ApplyStatus(statusId, duration, sourceEntityId); }
        public void Heal(float amount) { Health.Heal(amount); }

        /// <summary>Call after Load() or when you change Growth/Health scaling so everything matches the current level.</summary>
        public void RefreshForLevel() { OnLevelChanged(Levels.Level); }

        protected virtual void OnLevelChanged(int level)
        {
            Growth.Apply(Stats, level);
            Health.Level = level;
        }

        public virtual void Tick(float dt) { Health.Tick(dt); Status.Tick(dt); }
    }
}
