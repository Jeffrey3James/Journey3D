using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Minimal stat container so you can ship before a full stat system exists.
    /// value = (base + sum(flat)) * (1 + sum(percent) / 100). Implements IStatProvider,
    /// so a character's IWielder.GetStat can simply return sheet.GetStat(stat).
    /// </summary>
    public sealed class StatSheet : IStatProvider
    {
        private struct Modifier
        {
            public object Source;
            public StatId Stat;
            public float Flat;
            public float Percent;
        }

        private static readonly int StatCount = Enum.GetValues(typeof(StatId)).Length;

        private readonly float[] _base = new float[StatCount];
        private readonly float[] _flat = new float[StatCount];
        private readonly float[] _percent = new float[StatCount];
        private readonly List<Modifier> _mods = new List<Modifier>();

        public event Action Changed;

        public void SetBase(StatId stat, float value)
        {
            _base[(int)stat] = value;
            if (Changed != null) Changed();
        }

        public float GetBase(StatId stat) { return _base[(int)stat]; }

        /// <summary>Add a modifier tagged with its source (gear, buff, etc.) so it can be removed in one call.</summary>
        public void AddModifier(object source, StatId stat, float flat, float percent = 0f)
        {
            _mods.Add(new Modifier { Source = source, Stat = stat, Flat = flat, Percent = percent });
            Recalculate();
        }

        public void RemoveModifiers(object source)
        {
            if (_mods.RemoveAll(m => ReferenceEquals(m.Source, source)) > 0) Recalculate();
        }

        public float GetStat(StatId stat)
        {
            int i = (int)stat;
            return (_base[i] + _flat[i]) * (1f + _percent[i] / 100f);
        }

        private void Recalculate()
        {
            Array.Clear(_flat, 0, _flat.Length);
            Array.Clear(_percent, 0, _percent.Length);
            for (int i = 0; i < _mods.Count; i++)
            {
                _flat[(int)_mods[i].Stat] += _mods[i].Flat;
                _percent[(int)_mods[i].Stat] += _mods[i].Percent;
            }
            if (Changed != null) Changed();
        }
    }
}
