using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Weapons
{
    public struct DamageResult
    {
        public IWielder Attacker;
        public IDamageable Target;
        public float Amount;
        public bool IsCrit;
        public bool IsBlocked;
        public DamageType Type;
        public WeaponInstance Weapon;
    }

    /// <summary>Mutable scratch object passed through the modifier pipeline (reused per controller, no GC).</summary>
    public sealed class DamageContext
    {
        public IWielder Attacker;
        public IStatProvider AttackerStats;   // attacker stats INCLUDING weapon bonuses
        public IDamageable Target;
        public WeaponInstance Weapon;
        public Random Rng;
        public DamageType Type;
        public float BaseDamage;
        public float Flat;
        public float Multiplier = 1f;
        public bool IsCrit;
        public bool IsBlocked;
    }

    public interface IDamageModifier
    {
        int Order { get; }                 // lower runs first
        void Modify(DamageContext ctx);
    }

    public sealed class DamagePipeline
    {
        private readonly List<IDamageModifier> _mods = new List<IDamageModifier>();

        public void Add(IDamageModifier m)
        {
            int i = _mods.Count;
            while (i > 0 && _mods[i - 1].Order > m.Order) i--;
            _mods.Insert(i, m);
        }

        public bool Remove(IDamageModifier m) { return _mods.Remove(m); }

        public DamageResult Calculate(DamageContext ctx)
        {
            for (int i = 0; i < _mods.Count; i++) _mods[i].Modify(ctx);

            DamageResult r;
            r.Attacker = ctx.Attacker;
            r.Target = ctx.Target;
            r.Amount = Math.Max(0f, (ctx.BaseDamage + ctx.Flat) * ctx.Multiplier);
            r.IsCrit = ctx.IsCrit;
            r.IsBlocked = ctx.IsBlocked;
            r.Type = ctx.Type;
            r.Weapon = ctx.Weapon;
            return r;
        }

        /// <summary>Attack, Crit, Defense, Block. Add your own IDamageModifier for anything else.</summary>
        public static DamagePipeline CreateDefault()
        {
            var p = new DamagePipeline();
            p.Add(new AttackStatModifier());
            p.Add(new CritModifier());
            p.Add(new DefenseModifier());
            p.Add(new BlockModifier());
            return p;
        }
    }

    /// <summary>Adds the attacker's Attack stat as flat damage.</summary>
    public sealed class AttackStatModifier : IDamageModifier
    {
        public int Order { get { return 10; } }
        public void Modify(DamageContext c) { c.Flat += c.AttackerStats.GetStat(StatId.Attack); }
    }

    /// <summary>CritChance is a percent (0-100). Crit multiplier = 1 + (BaseCritBonus + CritDamage stat) / 100.</summary>
    public sealed class CritModifier : IDamageModifier
    {
        public float BaseCritBonus = 50f;
        public int Order { get { return 20; } }

        public void Modify(DamageContext c)
        {
            float chance = c.AttackerStats.GetStat(StatId.CritChance);
            if (chance <= 0f || c.Rng.NextDouble() * 100.0 >= chance) return;
            c.IsCrit = true;
            c.Multiplier *= 1f + (BaseCritBonus + c.AttackerStats.GetStat(StatId.CritDamage)) / 100f;
        }
    }

    /// <summary>Only applies if the target implements IStatProvider. Reduction = 100 / (100 + Defense).</summary>
    public sealed class DefenseModifier : IDamageModifier
    {
        public int Order { get { return 30; } }

        public void Modify(DamageContext c)
        {
            var t = c.Target as IStatProvider;
            if (t == null) return;
            float def = Math.Max(0f, t.GetStat(StatId.Defense));
            c.Multiplier *= 100f / (100f + def);
        }
    }

    /// <summary>Block stat is a percent chance (0-100) to cut the hit by BlockReduction.</summary>
    public sealed class BlockModifier : IDamageModifier
    {
        public float BlockReduction = 0.5f;
        public int Order { get { return 40; } }

        public void Modify(DamageContext c)
        {
            var t = c.Target as IStatProvider;
            if (t == null) return;
            float chance = t.GetStat(StatId.Block);
            if (chance <= 0f || c.Rng.NextDouble() * 100.0 >= chance) return;
            c.IsBlocked = true;
            c.Multiplier *= 1f - BlockReduction;
        }
    }
}
