using System;
using System.Collections.Generic;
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
    public abstract class CombatantBase : IWielder, IDamageable, IHealthPool, IStatusReceiver, IStatusReadout, IImbueWielder, ILinkable, IDamageMemory, IGuarded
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

        // ---- Tier II passives ----
        private int _corrosion;
        private readonly object _imbueStats = new object();
        private float _imbueLeft, _stillTime, _linkLeft;
        private DamageType? _lastElement;
        private Vec2 _lastPosition;
        private List<ILinkable> _linked;
        private readonly object _beastStats = new object();
        private bool _beastHealth;

        private struct Owed { public float Amount, Wait; }
        private readonly List<Owed> _owed = new List<Owed>();

        // ---- Tier IV and V ----
        private struct Taken { public float Amount, Age; }
        private readonly List<Taken> _taken = new List<Taken>();
        private int _ironStacks, _powerStacks, _cycleStacks;
        private float _ironTime, _powerTime, _cycleTime, _lastLightWait, _undawnWait, _safeTime;

        public float RecentDamage
        {
            get { float sum = 0f; for (int i = 0; i < _taken.Count; i++) sum += _taken[i].Amount; return sum; }
        }

        /// <summary>Every hit reaches health through here, so the death-savers cannot be bypassed.</summary>
        private void TakeHealth(float amount)
        {
            if (_safeTime > 0f || amount <= 0f) return;
            _taken.Add(new Taken { Amount = amount });
            if (amount >= Health.Current)
            {
                if (Status.Has(StatusIds.Undying)) amount = Health.Current - 1f;
                else if (Stats.GetStat(StatId.Undawning) > 0f && _undawnWait <= 0f)
                {
                    _undawnWait = 180f;
                    _safeTime = 5f;
                    _owed.Clear();
                    float half = Health.Max * 0.5f;
                    if (Health.Current > half) Health.Damage(Health.Current - half);
                    else Health.Heal(half - Health.Current);
                    return;
                }
                else if (Stats.GetStat(StatId.LastLight) > 0f && _lastLightWait <= 0f)
                {
                    _lastLightWait = 180f;
                    amount = Health.Current - 1f;
                }
            }
            if (amount > 0f) Health.Damage(amount);
        }

        private void TickLate(float dt)
        {
            for (int i = _taken.Count - 1; i >= 0; i--)
            {
                var t = _taken[i];
                t.Age += dt;
                if (t.Age > 6f) _taken.RemoveAt(i); else _taken[i] = t;
            }
            if (_ironTime > 0f && (_ironTime -= dt) <= 0f) _ironStacks = 0;
            if (_powerTime > 0f && (_powerTime -= dt) <= 0f) _powerStacks = 0;
            if (_cycleTime > 0f && (_cycleTime -= dt) <= 0f) _cycleStacks = 0;
            if (_lastLightWait > 0f) _lastLightWait -= dt;
            if (_undawnWait > 0f) _undawnWait -= dt;
            if (_safeTime > 0f) _safeTime -= dt;
            float regrow = Stats.GetStat(StatId.Regrowth);
            if (regrow > 0f && IsAlive && Health.Fraction < 0.3f) Health.Heal(Health.Max * regrow / 100f * dt);
        }

        // Borrowed Hurt: damage that has been taken but has not landed yet.
        private void TickOwed(float dt)
        {
            if (!IsAlive) { _owed.Clear(); return; }
            for (int i = _owed.Count - 1; i >= 0; i--)
            {
                var owed = _owed[i];
                owed.Wait -= dt;
                if (owed.Wait > 0f) { _owed[i] = owed; continue; }
                _owed.RemoveAt(i);
                TakeHealth(owed.Amount);
                if (!IsAlive) { _owed.Clear(); return; }
            }
        }

        // Hardened Hide: beast form comes with more health.
        private void TickHardenedHide()
        {
            bool on = Status.Has(StatusIds.Beast) && Stats.GetStat(StatId.ResHardenedHide) > 0f;
            if (on == _beastHealth) return;
            _beastHealth = on;
            if (on) Stats.AddModifier(_beastStats, StatId.MaxHealthPercent, 20f, 0f);
            else Stats.RemoveModifiers(_beastStats);
        }

        public void OnImbue(DamageType element, float duration)
        {
            if (_lastElement != element) _cycleStacks = Math.Min(3, _cycleStacks + 1);
            _cycleTime = 20f;
            _lastElement = element;
            _imbueLeft = duration;
            Stats.RemoveModifiers(_imbueStats);
            float crit = Stats.GetStat(StatId.ImbueCrit);
            if (crit > 0f) Stats.AddModifier(_imbueStats, StatId.CritChance, crit, 0f);
        }

        public bool IsTethered
        {
            get { return Status.Has(StatusIds.Slowed) || Status.Has(StatusIds.Rooted) || Status.Has(StatusIds.Shackled); }
        }

        public void Link(List<ILinkable> group, float seconds) { _linked = group; _linkLeft = seconds; }

        public void TakeShared(float amount)
        {
            if (!IsAlive || Status.TryBankDamage(amount)) return;
            TakeHealth(amount);
        }

        /// <summary>What this attacker's passives do to a hit on the target.</summary>
        private float OutgoingScale(CombatantBase target, DamageResult result)
        {
            float bonus = 0f;
            var weapon = result.Weapon;
            bool melee = weapon != null && weapon.Data.Type != WeaponType.Bow && weapon.Data.Type != WeaponType.Crossbow
                         && weapon.Data.Type != WeaponType.Staff && weapon.Data.Type != WeaponType.Wand;
            if (melee && Health.Fraction > 0.5f) bonus += Stats.GetStat(StatId.MeleeBonusHealthy);
            if (_stillTime >= 0.25f) bonus += Stats.GetStat(StatId.StillDamage);
            if ((target.Position - Position).Length >= 7f) bonus += Stats.GetStat(StatId.LongRangeDamage);
            if (_lastElement == result.Type) bonus += Stats.GetStat(StatId.ElementMemory);
            if (Health.Fraction < 0.25f) bonus += Stats.GetStat(StatId.LastStand);
            bonus += Stats.GetStat(StatId.DamageBonus);
            bonus += _powerStacks * Stats.GetStat(StatId.HitPowerStacks);
            bonus += _cycleStacks * Stats.GetStat(StatId.ElementCycle);
            float distance = (target.Position - Position).Length;
            bonus += distance * Stats.GetStat(StatId.DistanceDamage);
            if (result.IsCrit && distance >= 7f) bonus += Stats.GetStat(StatId.RangedCrit);
            return 1f + bonus / 100f;
        }

        private void TickPassives(float dt)
        {
            if ((Position - _lastPosition).Length > 0.005f) _stillTime = 0f;
            else _stillTime += dt;
            _lastPosition = Position;
            TickOwed(dt);
            TickHardenedHide();
            TickLate(dt);
            if (_imbueLeft > 0f && (_imbueLeft -= dt) <= 0f) Stats.RemoveModifiers(_imbueStats);
            if (_linkLeft > 0f && (_linkLeft -= dt) <= 0f) _linked = null;
        }

        private readonly System.Random _evadeRng = new System.Random();

        /// <summary>Light Touch: an attacker held by a tether sometimes misses.</summary>
        public bool Evades(DamageResult result)
        {
            if (_evadeRng.NextDouble() * 100.0 < Stats.GetStat(StatId.DodgeChance)) return true;
            float chance = Stats.GetStat(StatId.TetheredMiss);
            var source = result.Attacker as CombatantBase;
            if (chance <= 0f || source == null) return false;
            bool tethered = source.Status.Has(StatusIds.Slowed) || source.Status.Has(StatusIds.Rooted) || source.Status.Has(StatusIds.Shackled);
            return tethered && _evadeRng.NextDouble() * 100.0 < chance;
        }

        public void BreakGuard() { if (Shield != null) Shield.Break(); }

        /// <summary>False when a shove of this strength should not move the character.</summary>
        public bool CanBeShoved(float strength)
        {
            return !IsStilled && !Status.Has(StatusIds.Anchored) && !Status.Has(StatusIds.Braced) && !Status.Has(StatusIds.Fortress) && strength > Stats.GetStat(StatId.KnockbackResist);
        }

        public virtual void ApplyDamage(DamageResult result)
        {
            var source = result.Attacker as CombatantBase;
            if (source != null && source.Status.Has(StatusIds.Dulled)) result.Amount *= 0.8f;
            if (source != null && source.Status.Has(StatusIds.Beast)) result.Amount *= 1.25f;
            if (Status.Has(StatusIds.Stoneskin)) result.Amount *= 0.75f;
            // Corrosion eats 10% per application, up to three.
            if (Status.Has(StatusIds.Sundered)) result.Amount *= 1f + 0.1f * Math.Max(1, _corrosion);
            bool blunt = result.Weapon != null
                ? result.Weapon.Data.Type == WeaponType.Hammer || result.Weapon.Data.Type == WeaponType.Staff
                : result.Type == DamageType.Physical;
            if (blunt && Status.Has(StatusIds.Brittle)) result.Amount *= 1.25f;
            if (TryGuard(result)) return;
            if (Shield != null && source != null && !IsStilled && Shield.TryBlock(Position, Facing, source.Position, result.Amount)) return;
            if (source != null) result.Amount *= source.OutgoingScale(this, result);
            if (_stillTime >= 2f) result.Amount *= 100f / (100f + Stats.GetStat(StatId.StillDefense));
            if (Health.Fraction < 0.25f) result.Amount *= 100f / (100f + Stats.GetStat(StatId.LastStand));
            float reflect = Stats.GetStat(StatId.MeleeReflect);
            if (reflect > 0f && source != null && result.Weapon != null && (source.Position - Position).Length < 3f)
                source.TakeShared(result.Amount * reflect / 100f);
            float defense = Stats.GetStat(StatId.DefensePercent) + _ironStacks;
            if (defense > 0f) result.Amount *= 100f / (100f + defense);
            result.Amount *= Math.Max(0f, 1f - Stats.GetStat(StatId.DamageCut) / 100f);
            int maxIron = (int)Stats.GetStat(StatId.HitDefenseStacks);
            if (maxIron > 0) { _ironStacks = Math.Min(maxIron, _ironStacks + 1); _ironTime = 10f; }
            if (Stats.GetStat(StatId.HitPowerStacks) > 0f) { _powerStacks = Math.Min(15, _powerStacks + 1); _powerTime = 10f; }
            if (_linked != null)
                foreach (var other in _linked)
                    if (other != this) other.TakeShared(result.Amount * 0.5f);
            if (Status.TryBankDamage(result.Amount)) return;   // stilled: banked until time resumes
            if (Stats.GetStat(StatId.ResBorrowedHurt) > 0f) _owed.Add(new Owed { Amount = result.Amount * 0.75f, Wait = 3f });
            else if (Status.Has(StatusIds.Delayed)) _owed.Add(new Owed { Amount = result.Amount, Wait = 3f });
            else TakeHealth(result.Amount);
        }

        public bool IsStilled { get { return Status.IsStilled; } }
        public float MoveScale { get { return Status.MoveScale; } }
        public void ApplyStatus(int statusId, float duration, int sourceEntityId)
        {
            if (statusId == StatusIds.Sundered) _corrosion = Status.Has(StatusIds.Sundered) ? Math.Min(3, _corrosion + 1) : 1;
            Status.ApplyStatus(statusId, duration, sourceEntityId);
        }
        public void Heal(float amount) { Health.Heal(amount); }

        /// <summary>Call after Load() or when you change Growth/Health scaling so everything matches the current level.</summary>
        public void RefreshForLevel() { OnLevelChanged(Levels.Level); }

        protected virtual void OnLevelChanged(int level)
        {
            Growth.Apply(Stats, level);
            Health.Level = level;
        }

        public virtual void Tick(float dt) { Health.Tick(dt); Status.Tick(dt); TickPassives(dt); }
    }
}
