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
    public abstract class CombatantBase : IWielder, IDamageable, IHealable
    {
        public readonly StatSheet Stats = new StatSheet();
        public readonly Health Health = new Health();
        public readonly LevelSystem Levels;
        public readonly LevelStatGrowth Growth = new LevelStatGrowth();

        private readonly int _entityId;
        private readonly int _team;

        protected CombatantBase(int entityId, int team, LevelSystem levels = null)
        {
            _entityId = entityId;
            _team = team;
            Levels = levels ?? new LevelSystem();
            Levels.LevelUp += (oldLevel, newLevel) => OnLevelChanged(newLevel);
            OnLevelChanged(Levels.Level);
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
        public virtual void ApplyDamage(DamageResult result) { Health.Damage(result.Amount); }
        public void Heal(float amount) { Health.Heal(amount); }

        /// <summary>Call after Load() or when you change Growth/Health scaling so everything matches the current level.</summary>
        public void RefreshForLevel() { OnLevelChanged(Levels.Level); }

        protected virtual void OnLevelChanged(int level)
        {
            Growth.Apply(Stats, level);
            Health.Level = level;
        }

        public virtual void Tick(float dt) { Health.Tick(dt); }
    }
}
