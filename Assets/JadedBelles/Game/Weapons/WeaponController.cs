using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    public enum AttackState { Idle, WindUp, Recovery }

    /// <summary>Everything a controller needs from the host world. Build once, share across all wielders.</summary>
    public sealed class WeaponServices
    {
        public ITargetQuery Query;
        public DamagePipeline Pipeline = DamagePipeline.CreateDefault();
        public ProjectileManager Projectiles;
        public Random Rng = new Random();
        public IAbilityTrigger AbilityTrigger;   // optional

        // Attack speed multiplier from stats. Default: each point of Speed = +1% attack speed
        // (Speed 50 = 1.5x faster). Replace with your own formula if you want a different curve.
        public Func<IStatProvider, float> AttackSpeedFormula =
            s => Math.Max(0.1f, 1f + s.GetStat(StatId.Speed) / 100f);
    }

    /// <summary>
    /// Per-character weapon brain: equip, attack, combo chain, hit resolution.
    /// Pure C#. Call Tick(dt) from your update loop and TryAttack(aim) from input/AI.
    /// </summary>
    public sealed class WeaponController : IProjectileListener
    {
        private readonly IWielder _owner;
        private readonly WeaponServices _svc;
        private readonly WeaponStatProvider _stats;
        private readonly DamageContext _dmg = new DamageContext();
        private readonly HitContext _hit = new HitContext();
        private readonly List<IDamageable> _buffer = new List<IDamageable>();
        private readonly DistanceComparer _cmp = new DistanceComparer();

        private AttackStep _step;
        private int _comboIndex;
        private float _timer;
        private float _comboTimer;
        private bool _buffered;
        private Vec2 _bufferedAim;
        private Vec2 _aim;

        public float QueryPadding = 1f;   // should be >= your largest target radius

        public IWielder Owner { get { return _owner; } }
        public WeaponInstance Weapon { get; private set; }
        public AttackState State { get; private set; }
        public int ComboIndex { get { return _comboIndex; } }
        public Vec2 AimDirection { get { return _aim; } }

        /// <summary>Fires when a step begins. Drive your animation from step.WindUp / step.Style.</summary>
        public event Action<AttackStep, int> AttackStarted;
        public event Action<DamageResult> Hit;
        public event Action<IDamageable> Killed;
        public event Action<WeaponInstance, WeaponInstance> WeaponChanged;   // (old, new)

        public WeaponController(IWielder owner, WeaponServices services)
        {
            _owner = owner;
            _svc = services;
            _stats = new WeaponStatProvider(owner);
        }

        /// <summary>Stats including the equipped weapon's bonuses. Feed this to UI / other systems if you like.</summary>
        public IStatProvider StatsWithWeapon { get { return _stats; } }

        public float AttackSpeed
        {
            get
            {
                if (Weapon == null) return 1f;
                return Math.Max(0.1f, Weapon.Data.AttackSpeed * _svc.AttackSpeedFormula(_stats));
            }
        }

        public WeaponInstance Equip(WeaponInstance weapon)
        {
            var old = Weapon;
            CancelAttack();
            _comboIndex = 0;
            Weapon = weapon;
            _stats.Weapon = weapon;
            if (WeaponChanged != null) WeaponChanged(old, weapon);
            return old;
        }

        public WeaponInstance Unequip() { return Equip(null); }

        public void CancelAttack()
        {
            State = AttackState.Idle;
            _buffered = false;
            _timer = 0f;
        }

        /// <summary>Returns true if an attack started now. If mid-attack, the press is buffered for the next combo step.</summary>
        public bool TryAttack(Vec2 aim)
        {
            if (Weapon == null || Weapon.Data.Combo == null || Weapon.Data.Combo.Count == 0) return false;
            if (State == AttackState.Idle) return StartAttack(aim);

            _buffered = true;
            _bufferedAim = aim;
            return false;
        }

        public void Tick(float dt)
        {
            if (Weapon == null) return;

            switch (State)
            {
                case AttackState.Idle:
                    if (_comboIndex > 0)
                    {
                        _comboTimer -= dt;
                        if (_comboTimer <= 0f) _comboIndex = 0;
                    }
                    break;

                case AttackState.WindUp:
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        ResolveStep();
                        // Events may have swapped/unequipped the weapon or cancelled the attack.
                        if (State != AttackState.WindUp || Weapon == null) return;
                        State = AttackState.Recovery;
                        _timer = _step.Recovery / AttackSpeed;
                    }
                    break;

                case AttackState.Recovery:
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        State = AttackState.Idle;
                        _comboTimer = _step.ComboWindow;
                        _comboIndex = (_comboIndex + 1) % Weapon.Data.Combo.Count;

                        if (_buffered)
                        {
                            Vec2 aim = _bufferedAim;
                            _buffered = false;
                            StartAttack(aim);
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// Runs a hit the host detected itself (the 3D shooter's raycasts and flights) through the same damage pipeline,
        /// knockback and on-hit effects as a melee swing. The weapon is passed in so a shot still counts as the weapon that
        /// fired it if the player has switched since.
        /// </summary>
        public void ApplyHit(WeaponInstance weapon, IDamageable target, float damageMultiplier, float knockback, Vec2 direction)
        {
            if (target == null || !target.IsAlive || target.Team == _owner.Team) return;
            HitTarget(weapon, target, damageMultiplier, knockback, direction);
        }

        // ------------------------------------------------------------------

        private bool StartAttack(Vec2 aim)
        {
            var combo = Weapon.Data.Combo;
            if (_comboIndex >= combo.Count) _comboIndex = 0;
            var step = combo[_comboIndex];

            if (step.ManaCost > 0f)
            {
                var mana = _owner as IManaPool;
                if (mana != null && !mana.TrySpendMana(step.ManaCost)) { _buffered = false; return false; }
            }

            Vec2 dir = aim.Normalized;
            if (dir.SqrLength < 1e-6f) dir = _owner.Facing.Normalized;
            if (dir.SqrLength < 1e-6f) dir = new Vec2(1f, 0f);

            _step = step;
            _aim = dir;
            _buffered = false;
            State = AttackState.WindUp;
            _timer = step.WindUp / AttackSpeed;

            if (AttackStarted != null) AttackStarted(step, _comboIndex);
            return true;
        }

        private void ResolveStep()
        {
            if (_step.Style == AttackStyle.Projectile) FireProjectiles(_step);
            else ResolveMelee(_step);
        }

        private void ResolveMelee(AttackStep step)
        {
            var weapon = Weapon;
            var shape = step.Shape;
            Vec2 origin = _owner.Position;

            _buffer.Clear();
            _svc.Query.QueryCircle(origin, shape.Range + shape.Width * 0.5f + QueryPadding, _buffer);

            int j = 0;
            for (int i = 0; i < _buffer.Count; i++)
            {
                var t = _buffer[i];
                if (t == null || !t.IsAlive) continue;
                if (t.Team == _owner.Team || t.EntityId == _owner.EntityId) continue;
                if (!shape.Contains(origin, _aim, t.Position, t.Radius)) continue;
                _buffer[j++] = t;
            }
            _buffer.RemoveRange(j, _buffer.Count - j);

            if (step.MaxTargets > 0 && _buffer.Count > step.MaxTargets)
            {
                _cmp.Origin = origin;
                _buffer.Sort(_cmp);
                _buffer.RemoveRange(step.MaxTargets, _buffer.Count - step.MaxTargets);
            }

            for (int i = 0; i < _buffer.Count; i++)
            {
                var t = _buffer[i];
                Vec2 dir = (t.Position - origin).Normalized;
                if (dir.SqrLength < 1e-6f) dir = _aim;
                HitTarget(weapon, t, step.DamageMultiplier, step.Knockback, dir);
            }
        }

        private void FireProjectiles(AttackStep step)
        {
            var pd = step.Projectile;
            if (pd == null || _svc.Projectiles == null) return;

            int count = Math.Max(1, pd.Count);
            for (int i = 0; i < count; i++)
            {
                float offset = count == 1 ? 0f : -pd.SpreadDegrees * 0.5f + pd.SpreadDegrees * i / (count - 1);
                _svc.Projectiles.Spawn(_owner, Weapon, _owner.Position, _aim.Rotated(offset),
                                       pd, step.DamageMultiplier, step.Knockback, this);
            }
        }

        void IProjectileListener.OnProjectileHit(Projectile p, IDamageable target)
        {
            HitTarget(p.Weapon, target, p.DamageMultiplier, p.Knockback, p.Direction);
        }

        private void HitTarget(WeaponInstance weapon, IDamageable target, float mult, float knockback, Vec2 dir)
        {
            if (weapon == null || target == null) return;

            var c = _dmg;
            c.Attacker = _owner;
            c.AttackerStats = _stats;
            c.Target = target;
            c.Weapon = weapon;
            c.Rng = _svc.Rng;
            c.Type = weapon.Data.DamageType;
            c.BaseDamage = weapon.BaseDamage * mult;
            c.Flat = 0f;
            c.Multiplier = 1f;
            c.IsCrit = false;
            c.IsBlocked = false;

            DamageResult result = _svc.Pipeline.Calculate(c);
            target.ApplyDamage(result);
            if (Hit != null) Hit(result);

            if (knockback > 0f)
            {
                var k = target as IKnockbackable;
                if (k != null) k.ApplyKnockback(dir * knockback);
            }

            var effects = weapon.Data.OnHitEffects;
            if (effects != null && effects.Count > 0)
            {
                var h = _hit;
                h.Attacker = _owner;
                h.Target = target;
                h.Result = result;
                h.Weapon = weapon;
                h.Direction = dir;
                h.AbilityTrigger = _svc.AbilityTrigger;

                for (int i = 0; i < effects.Count; i++)
                {
                    var e = effects[i];
                    if (e == null) continue;
                    if (e.Chance < 1f && _svc.Rng.NextDouble() > e.Chance) continue;
                    e.Apply(h);
                }
            }

            if (!target.IsAlive && Killed != null) Killed(target);
        }

        private sealed class DistanceComparer : IComparer<IDamageable>
        {
            public Vec2 Origin;
            public int Compare(IDamageable a, IDamageable b)
            {
                float da = (a.Position - Origin).SqrLength;
                float db = (b.Position - Origin).SqrLength;
                return da.CompareTo(db);
            }
        }
    }
}
