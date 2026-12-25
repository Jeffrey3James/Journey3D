using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Vitals
{
    /// <summary>
    /// Hit points with level scaling, modifiers, regen and death.
    /// Max = (BaseMax + PerLevel * (Level - 1) + sum(flat)) * (1 + sum(percent) / 100).
    /// </summary>
    public sealed class Health : IHealable
    {
        private struct Modifier { public object Source; public float Flat; public float Percent; }

        private readonly List<Modifier> _mods = new List<Modifier>();
        private float _baseMax = 100f;
        private float _perLevel = 10f;
        private int _level = 1;
        private float _max;
        private float _sinceDamage;

        public float Current { get; private set; }
        public float Max { get { return _max; } }
        public bool IsAlive { get { return Current > 0f; } }
        public float Fraction { get { return _max > 0f ? Current / _max : 0f; } }

        public bool Invulnerable;
        /// <summary>Damage can't take Current below this. 0 = no floor. For fights the player can't die in.</summary>
        public float Floor;
        public float RegenPerSecond = 0f;
        public float RegenDelay = 3f;   // seconds after taking damage before regen resumes

        public event Action<float> Damaged;   // actual amount lost
        public event Action<float> Healed;    // actual amount restored
        public event Action Died;
        public event Action Changed;          // any change to Current or Max (drive your health bar from this)

        public Health() { _max = _baseMax; Current = _max; }

        public float BaseMax { get { return _baseMax; } set { _baseMax = value; Recalculate(); } }
        public float PerLevel { get { return _perLevel; } set { _perLevel = value; Recalculate(); } }
        public int Level { get { return _level; } set { _level = Math.Max(1, value); Recalculate(); } }

        public void AddModifier(object source, float flat, float percent = 0f)
        {
            _mods.Add(new Modifier { Source = source, Flat = flat, Percent = percent });
            Recalculate();
        }

        public void RemoveModifiers(object source)
        {
            if (_mods.RemoveAll(m => ReferenceEquals(m.Source, source)) > 0) Recalculate();
        }

        /// <summary>Returns the amount actually lost. Fires Died once when it hits zero.</summary>
        public float Damage(float amount)
        {
            if (amount <= 0f || !IsAlive || Invulnerable) return 0f;
            float taken = Math.Min(Current - Floor, amount);
            if (taken <= 0f) return 0f;
            Current -= taken;
            _sinceDamage = 0f;
            if (Damaged != null) Damaged(taken);
            if (Changed != null) Changed();
            if (Current <= 0f && Died != null) Died();
            return taken;
        }

        /// <summary>Dead characters can't be healed; use Revive.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || !IsAlive) return;
            float restored = Math.Min(_max - Current, amount);
            if (restored <= 0f) return;
            Current += restored;
            if (Healed != null) Healed(restored);
            if (Changed != null) Changed();
        }

        public void Kill() { Damage(Current + 1f); }

        public void SetFull()
        {
            Current = _max;
            if (Changed != null) Changed();
        }

        public void Revive(float fraction = 1f)
        {
            Current = Math.Max(1f, _max * Math.Min(1f, Math.Max(0f, fraction)));
            _sinceDamage = 0f;
            if (Changed != null) Changed();
        }

        /// <summary>For loading saves.</summary>
        public void SetCurrent(float value)
        {
            Current = Math.Max(0f, Math.Min(_max, value));
            if (Changed != null) Changed();
        }

        public void Tick(float dt)
        {
            if (!IsAlive || RegenPerSecond <= 0f || Current >= _max) return;
            _sinceDamage += dt;
            if (_sinceDamage >= RegenDelay) Heal(RegenPerSecond * dt);
        }

        private void Recalculate()
        {
            float flat = 0f, pct = 0f;
            for (int i = 0; i < _mods.Count; i++) { flat += _mods[i].Flat; pct += _mods[i].Percent; }

            float old = _max;
            _max = Math.Max(1f, (_baseMax + _perLevel * (_level - 1) + flat) * (1f + pct / 100f));

            // Growing max also grows current by the same amount; shrinking clamps it.
            if (IsAlive)
            {
                if (_max > old) Current += _max - old;
                else if (Current > _max) Current = _max;
            }
            if (Changed != null) Changed();
        }
    }
}
