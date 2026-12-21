using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// Ids for the abilities in AbilityLibrary. A skill node unlocks one by setting SkillNodeDef.AbilityId to the same text.
    /// The text is what saves store, so never change it once players have saves.
    /// </summary>
    public static class AbilityIds
    {
        public const string Stilldawn = "ability.stilldawn";   // Dawnbind pinnacle: time stop
        public const string Thread = "ability.thread";         // Dawnbind tier I
        public const string IronStance = "ability.iron_stance"; // Dawnward tier I
        public const string GuardBreak = "ability.guard_break";
        public const string StickyPalm = "ability.sticky_palm";
        public const string AuraShot = "ability.aura_shot";
        public const string TwinShot = "ability.twin_shot";
        public const string SnapFire = "ability.snap_fire";
        public const string AuraBlade = "ability.aura_blade";
        public const string HammerStrike = "ability.hammer_strike";
        public const string Pull = "ability.pull";
        public const string Tangle = "ability.tangle";
        public const string AuraPulse = "ability.aura_pulse";   // Dawnreach tier I
    }

    /// <summary>Why a cast did not happen. None means it did (or can).</summary>
    public enum CastFail
    {
        None,
        UnknownAbility,   // no such ability in the registry
        NotUnlocked,      // the character has not earned it
        Dead,
        Stilled,          // a stilled caster cannot cast
        Busy,             // already in the middle of a cast
        OnCooldown,
        NotEnoughMana,
        NoTargets         // the ability needs someone to hit and nobody is in reach
    }

    /// <summary>The world services an ability needs. The host (Unity layer) fills these in once.</summary>
    public sealed class AbilityServices
    {
        /// <summary>"Who is inside this circle?" Same interface weapons use, so the same physics query serves both.</summary>
        public ITargetQuery Query;

        /// <summary>Optional. Null = nothing blocks sight.</summary>
        public ILineOfSight LineOfSight;

        public Random Rng = new Random();

        /// <summary>Damage from abilities goes through the same Attack / Crit / Defense / Block rules as weapon hits.</summary>
        public DamagePipeline Damage = DamagePipeline.CreateDefault();

        /// <summary>How far past a selector's reach to ask the query, so big targets whose centre is just outside are still found.</summary>
        public float QueryPadding = 1f;
    }

    public interface ILineOfSight
    {
        bool HasLine(Vec2 from, Vec2 to);
    }

    /// <summary>Everything one cast carries. Effects read it; they never keep it (it is reused).</summary>
    public sealed class AbilityContext
    {
        public AbilityDef Def;
        public IWielder Caster;
        public AbilityServices Services;
        public Vec2 Aim;
        public readonly List<IDamageable> Targets = new List<IDamageable>();
        internal readonly List<IDamageable> Scratch = new List<IDamageable>();
    }

    /// <summary>One thing an ability does. Each implementation does exactly one thing; an ability stacks several.</summary>
    public interface IAbilityEffect
    {
        void Apply(AbilityContext ctx);
    }

    /// <summary>
    /// One ability, as plain data: who it hits (Selector) and what happens to them (Effects).
    /// Build it in code (see AbilityLibrary) or from a ScriptableObject in the Unity layer; nothing else needs to change.
    /// </summary>
    public sealed class AbilityDef
    {
        public readonly string Id;
        public string Name;
        public string Description;

        /// <summary>Optional number so a weapon on-hit proc (AbilityProcEffect, which speaks ints) can fire this ability. 0 = none.</summary>
        public int ProcId;

        public float ManaCost;
        public float Cooldown;

        /// <summary>Seconds between pressing the button and the effects landing. The cast can be interrupted in this time.</summary>
        public float CastTime;

        /// <summary>true = the ability that ends a branch. The UI gives it a special slot or colour.</summary>
        public bool Pinnacle;

        /// <summary>true = refuse the cast (nothing spent) when the selector finds nobody. false = it fires anyway (self buffs).</summary>
        public bool RequireTargets;

        public TargetSelector Selector = new SelfSelector();
        public readonly List<IAbilityEffect> Effects = new List<IAbilityEffect>();

        public AbilityDef(string id, string name)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("An ability needs an id.", "id");
            Id = id;
            Name = name;
        }

        public AbilityDef Add(IAbilityEffect effect)
        {
            if (effect == null) throw new ArgumentNullException("effect");
            Effects.Add(effect);
            return this;
        }
    }

    public sealed class AbilityRegistry
    {
        private readonly Dictionary<string, AbilityDef> _byId = new Dictionary<string, AbilityDef>();
        private readonly Dictionary<int, AbilityDef> _byProc = new Dictionary<int, AbilityDef>();
        private readonly List<AbilityDef> _all = new List<AbilityDef>();

        public IList<AbilityDef> All { get { return _all; } }

        public AbilityRegistry Register(AbilityDef def)
        {
            if (def == null) throw new ArgumentNullException("def");
            if (_byId.ContainsKey(def.Id)) throw new ArgumentException("Duplicate ability id: " + def.Id);
            if (def.ProcId != 0 && _byProc.ContainsKey(def.ProcId)) throw new ArgumentException("Duplicate proc id: " + def.ProcId);
            _byId.Add(def.Id, def);
            if (def.ProcId != 0) _byProc.Add(def.ProcId, def);
            _all.Add(def);
            return this;
        }

        public bool TryGet(string id, out AbilityDef def)
        {
            if (id == null) { def = null; return false; }
            return _byId.TryGetValue(id, out def);
        }

        public bool TryGetByProc(int procId, out AbilityDef def) { return _byProc.TryGetValue(procId, out def); }

        /// <summary>One line per problem; empty means the content is sound. Run it at startup / in a content validator.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            for (int i = 0; i < _all.Count; i++)
            {
                var d = _all[i];
                if (string.IsNullOrEmpty(d.Name)) errors.Add(d.Id + ": has no name.");
                if (d.ManaCost < 0f || d.Cooldown < 0f || d.CastTime < 0f) errors.Add(d.Id + ": mana cost, cooldown and cast time cannot be negative.");
                if (d.Selector == null) errors.Add(d.Id + ": has no target selector.");
                if (d.Effects.Count == 0) errors.Add(d.Id + ": has no effects, so casting it does nothing.");
                for (int e = 0; e < d.Effects.Count; e++)
                    if (d.Effects[e] == null) errors.Add(d.Id + ": effect " + e + " is null.");
            }
            return errors;
        }
    }
}
