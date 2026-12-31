using System;
using System.Collections.Generic;

using Game.Core;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// The status ids the ability content uses. Statuses are plain ints because the weapon system's IStatusReceiver
    /// (and its ApplyStatusEffect on-hit proc) already speaks ints. Add yours here and in StatusRegistry.CreateDefault.
    /// </summary>
    public static class StatusIds
    {
        public const int Slowed = 1;
        public const int Stilled = 2;   // time stopped: the target does nothing at all
        public const int Braced = 3;
        public const int Rooted = 4;    // cannot move, can still think and swing
        public const int Chilled = 5;
        public const int Dulled = 6;    // deals 20% less damage
        public const int Stoneskin = 7; // takes 25% less, moves slower
        public const int Sundered = 8;  // takes 10% more
        public const int Mired = 9;     // 30% slower
        public const int Shackled = 11; // half speed
        public const int Beast = 10;    // beast form: deals 25% more
        public const int Anchored = 12; // cannot be knocked back
        public const int Taunted = 13;  // drawn into the fight with whoever taunted it
        public const int Disarmed = 14; // cannot attack
        public const int Puppeted = 15; // walked about by the caster
        public const int Feared = 16;   // runs from the caster
        public const int Turned = 17;   // fights its own side
        public const int Posture = 18;
        public const int Fortress = 19;
        public const int Colossus = 20;
        public const int Undying = 21;
        public const int Softened = 22;
        public const int Unmade = 23;
        public const int Delayed = 24;
        public const int Bogged = 25;
        public const int Hushed = 26;
        public const int Brittle = 27;   // blunt hits land 25% harder
    }

    /// <summary>
    /// What the rest of the game needs to know about a character's statuses, without knowing which ones exist.
    /// Movement code multiplies its speed by MoveScale; AI and attack code stop entirely while IsStilled.
    /// </summary>
    public interface IStatusReadout
    {
        bool IsStilled { get; }
        /// <summary>1 = normal, 0.85 = 15% slower, 0 = cannot move (always 0 while stilled).</summary>
        float MoveScale { get; }
    }

    public readonly struct StatusStat
    {
        public readonly StatId Stat;
        public readonly float Flat;
        public readonly float Percent;
        public StatusStat(StatId stat, float flat, float percent = 0f) { Stat = stat; Flat = flat; Percent = percent; }
    }

    /// <summary>One kind of status. Data only: what it does while it is on a character.</summary>
    public sealed class StatusDef
    {
        public readonly int Id;
        public readonly string Name;

        /// <summary>Multiplies movement speed while active (several statuses multiply together).</summary>
        public float MoveScale = 1f;

        /// <summary>Time stop: the character cannot move, think, swing or cast, and is frozen in place.</summary>
        public bool Stills;

        /// <summary>
        /// Only for statuses that Still. true = damage taken meanwhile is banked and lands all at once when time resumes.
        /// false = the target is untouchable while stilled.
        /// </summary>
        public bool BanksDamage = true;

        public readonly List<StatusStat> Stats = new List<StatusStat>();

        public StatusDef(int id, string name) { Id = id; Name = name; }
    }

    public sealed class StatusRegistry
    {
        private readonly Dictionary<int, StatusDef> _defs = new Dictionary<int, StatusDef>();

        public StatusRegistry Register(StatusDef def)
        {
            if (def == null) throw new ArgumentNullException("def");
            if (_defs.ContainsKey(def.Id)) throw new ArgumentException("Duplicate status id: " + def.Id);
            _defs.Add(def.Id, def);
            return this;
        }

        public bool TryGet(int id, out StatusDef def) { return _defs.TryGetValue(id, out def); }

        private static StatusRegistry _default;

        /// <summary>One shared, read-only registry that every character uses unless you hand it another.</summary>
        public static StatusRegistry Default { get { return _default ?? (_default = CreateDefault()); } }

        public static StatusRegistry CreateDefault()
        {
            var r = new StatusRegistry();
            r.Register(new StatusDef(StatusIds.Slowed, "Slowed") { MoveScale = 0.85f });
            r.Register(new StatusDef(StatusIds.Stilled, "Stilled") { Stills = true, BanksDamage = true });

            var braced = new StatusDef(StatusIds.Braced, "Braced");
            braced.Stats.Add(new StatusStat(StatId.Defense, 30f));
            r.Register(braced);
            r.Register(new StatusDef(StatusIds.Rooted, "Rooted") { MoveScale = 0f });
            r.Register(new StatusDef(StatusIds.Stoneskin, "Stoneskin") { MoveScale = 0.9f });
            r.Register(new StatusDef(StatusIds.Sundered, "Sundered"));
            r.Register(new StatusDef(StatusIds.Mired, "Mired") { MoveScale = 0.7f });
            r.Register(new StatusDef(StatusIds.Beast, "Beast Form"));
            r.Register(new StatusDef(StatusIds.Anchored, "Anchored"));
            r.Register(new StatusDef(StatusIds.Taunted, "Taunted"));
            r.Register(new StatusDef(StatusIds.Disarmed, "Disarmed"));
            r.Register(new StatusDef(StatusIds.Puppeted, "Puppeted"));
            r.Register(new StatusDef(StatusIds.Feared, "Feared"));
            r.Register(new StatusDef(StatusIds.Turned, "Turned"));
            r.Register(new StatusDef(StatusIds.Brittle, "Brittle"));
            var posture = new StatusDef(StatusIds.Posture, "Posture"); posture.MoveScale = 1f;
            posture.Stats.Add(new StatusStat(StatId.DamageCut, 40f));
            r.Register(posture);
            var fortress = new StatusDef(StatusIds.Fortress, "Fortress"); fortress.MoveScale = 0f;
            fortress.Stats.Add(new StatusStat(StatId.DamageCut, 70f));
            r.Register(fortress);
            var colossus = new StatusDef(StatusIds.Colossus, "Colossus"); colossus.MoveScale = 1f;
            colossus.Stats.Add(new StatusStat(StatId.MaxHealthPercent, 40f));
            colossus.Stats.Add(new StatusStat(StatId.DamageBonus, 40f));
            r.Register(colossus);
            var undying = new StatusDef(StatusIds.Undying, "Undying"); undying.MoveScale = 1f;
            r.Register(undying);
            var softened = new StatusDef(StatusIds.Softened, "Softened"); softened.MoveScale = 1f;
            softened.Stats.Add(new StatusStat(StatId.DamageCut, -40f));
            r.Register(softened);
            var unmade = new StatusDef(StatusIds.Unmade, "Unmade"); unmade.MoveScale = 1f;
            unmade.Stats.Add(new StatusStat(StatId.DamageCut, -25f));
            r.Register(unmade);
            var delayed = new StatusDef(StatusIds.Delayed, "Delayed"); delayed.MoveScale = 1f;
            r.Register(delayed);
            var bogged = new StatusDef(StatusIds.Bogged, "Bogged"); bogged.MoveScale = 0.6f;
            r.Register(bogged);
            var hushed = new StatusDef(StatusIds.Hushed, "Hushed"); hushed.MoveScale = 0.1f;
            r.Register(hushed);
            r.Register(new StatusDef(StatusIds.Shackled, "Shackled") { MoveScale = 0.5f });
            r.Register(new StatusDef(StatusIds.Dulled, "Dulled"));
            r.Register(new StatusDef(StatusIds.Chilled, "Chilled") { MoveScale = 0.8f });
            return r;
        }
    }

    /// <summary>
    /// A character's active statuses. Implements the weapon system's IStatusReceiver, so a weapon proc and an ability
    /// both hand statuses over the same way. Tick it every frame the character is not paused.
    /// </summary>
    public sealed class StatusHost : IStatusReceiver, IStatusReadout
    {
        private sealed class Active : IStatSource
        {
            public string StatSourceName { get { return Def.Name; } }
            public StatusDef Def;
            public float Remaining;
            public int SourceId;
        }

        private readonly StatusRegistry _registry;
        private readonly StatSheet _stats;
        private readonly List<Active> _active = new List<Active>();
        private readonly List<Active> _expired = new List<Active>();
        private readonly Dictionary<int, float> _resist = new Dictionary<int, float>();
        private float _banked;
        private bool _banks;

        public StatusHost(StatusRegistry registry, StatSheet stats = null)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            _registry = registry;
            _stats = stats;
            MoveScale = 1f;
        }

        public bool IsStilled { get; private set; }
        public float MoveScale { get; private set; }

        /// <summary>Damage waiting to land when time resumes.</summary>
        public float BankedDamage { get { return _banked; } }

        public event Action<int> Applied;
        public event Action<int> Expired;
        /// <summary>The banked damage, delivered in one lump when the stasis ends. The owner applies it to its Health.</summary>
        public event Action<float> DamageReleased;

        public bool Has(int statusId) { return Find(statusId) != null; }

        /// <summary>Name and seconds left of every status on this character.</summary>
        public List<KeyValuePair<string, float>> Snapshot()
        {
            var list = new List<KeyValuePair<string, float>>(_active.Count);
            for (int i = 0; i < _active.Count; i++) list.Add(new KeyValuePair<string, float>(_active[i].Def.Name, _active[i].Remaining));
            return list;
        }

        public float RemainingOf(int statusId)
        {
            var a = Find(statusId);
            return a != null ? a.Remaining : 0f;
        }

        /// <summary>fraction 0..1 off the duration of one status on this character. 1 = immune. Bosses use this against Stilled.</summary>
        public void SetResistance(int statusId, float fraction)
        {
            _resist[statusId] = Math.Max(0f, Math.Min(1f, fraction));
        }

        public float GetResistance(int statusId)
        {
            float r;
            return _resist.TryGetValue(statusId, out r) ? r : 0f;
        }

        public void ApplyStatus(int statusId, float duration, int sourceEntityId)
        {
            StatusDef def;
            if (!_registry.TryGet(statusId, out def)) return;   // an id nobody registered: ignore, never throw in combat

            duration *= 1f - GetResistance(statusId);
            if (duration <= 0f) return;

            var a = Find(statusId);
            if (a != null)
            {
                // Same status again: never shorten it, never stack it, just keep the longer time.
                if (duration > a.Remaining) a.Remaining = duration;
                a.SourceId = sourceEntityId;
                return;
            }

            a = new Active { Def = def, Remaining = duration, SourceId = sourceEntityId };
            _active.Add(a);
            if (_stats != null)
                for (int i = 0; i < def.Stats.Count; i++)
                    _stats.AddModifier(a, def.Stats[i].Stat, def.Stats[i].Flat, def.Stats[i].Percent);

            Recalculate();
            if (Applied != null) Applied(statusId);
        }

        /// <summary>
        /// While stilled, damage does not hurt yet. Returns true when the hit was taken over (banked, or ignored for an
        /// untouchable stasis); the caller must then NOT apply it. Returns false when the target is not stilled.
        /// </summary>
        public bool TryBankDamage(float amount)
        {
            if (!IsStilled) return false;
            if (_banks && amount > 0f) _banked += amount;
            return true;
        }

        public void Tick(float dt)
        {
            if (_active.Count == 0) return;

            _expired.Clear();
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].Remaining -= dt;
                if (_active[i].Remaining <= 0f) { _expired.Add(_active[i]); _active.RemoveAt(i); }
            }
            if (_expired.Count == 0) return;

            bool wasStilled = IsStilled;
            for (int i = 0; i < _expired.Count; i++) RemoveStats(_expired[i]);
            Recalculate();

            // Events last, once the lists are settled, so a handler that clears or kills this character is safe.
            for (int i = 0; i < _expired.Count; i++)
                if (Expired != null) Expired(_expired[i].Def.Id);
            if (wasStilled && !IsStilled) ReleaseBank();
        }

        /// <summary>Takes one status off early. Ending a stasis early still delivers what it banked.</summary>
        public void Remove(int statusId)
        {
            var a = Find(statusId);
            if (a == null) return;
            bool wasStilled = IsStilled;
            _active.Remove(a);
            RemoveStats(a);
            Recalculate();
            if (Expired != null) Expired(statusId);
            if (wasStilled && !IsStilled) ReleaseBank();
        }

        /// <summary>Wipes everything, banked damage included (death, respawn, a pooled enemy going back into the world).</summary>
        public void Clear()
        {
            for (int i = 0; i < _active.Count; i++) RemoveStats(_active[i]);
            _active.Clear();
            _banked = 0f;
            Recalculate();
        }

        private Active Find(int statusId)
        {
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].Def.Id == statusId) return _active[i];
            return null;
        }

        private void RemoveStats(Active a)
        {
            if (_stats != null && a.Def.Stats.Count > 0) _stats.RemoveModifiers(a);
        }

        private void Recalculate()
        {
            bool stilled = false, banks = false;
            float scale = 1f;
            for (int i = 0; i < _active.Count; i++)
            {
                var d = _active[i].Def;
                scale *= d.MoveScale;
                if (d.Stills) { stilled = true; if (d.BanksDamage) banks = true; }
            }
            IsStilled = stilled;
            _banks = banks;
            MoveScale = stilled ? 0f : Math.Max(0f, scale);
        }

        private void ReleaseBank()
        {
            float lump = _banked;
            _banked = 0f;
            if (lump > 0f && DamageReleased != null) DamageReleased(lump);
        }
    }
}
