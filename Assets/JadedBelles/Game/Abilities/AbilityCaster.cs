using System;
using System.Collections.Generic;

using Game.Core;
using Game.Progression;
using Game.Weapons;

namespace Game.Abilities
{
    /// <summary>
    /// Mana for abilities. Capacity is BaseMax plus the character's Mana stat, so skill nodes that give Mana
    /// (the placeholder Dawnbind tree does) grow the pool. Kept apart from the weapons' IManaPool on purpose:
    /// only the AbilityCaster owns one, so weapons with a ManaCost keep behaving exactly as before.
    /// </summary>
    public sealed class ManaPool : IManaPool
    {
        private readonly IStatProvider _stats;
        private float _current;

        public float BaseMax = 100f;
        public float RegenPerSecond = 2f;

        public ManaPool(IStatProvider stats = null, float baseMax = 100f)
        {
            _stats = stats;
            BaseMax = baseMax;
            _current = Max;
        }

        public float Max { get { return Math.Max(0f, BaseMax + (_stats != null ? _stats.GetStat(StatId.Mana) : 0f)); } }
        public float Current { get { return Math.Min(_current, Max); } }
        public float Fraction { get { return Max > 0f ? Current / Max : 0f; } }

        public bool TrySpendMana(float amount)
        {
            if (amount <= 0f) return true;
            if (Current < amount) return false;
            _current = Current - amount;
            return true;
        }

        public void Restore(float amount) { _current = Math.Min(Max, Current + Math.Max(0f, amount)); }
        public void Refill() { _current = Max; }

        public void Tick(float dt)
        {
            if (RegenPerSecond > 0f) _current = Math.Min(Max, Current + RegenPerSecond * dt);
        }
    }

    [Serializable] public sealed class AbilityBookSave
    {
        public List<string> Granted = new List<string>();   // unlocked outside the skill tree (story rewards)
        public List<string> Slots = new List<string>();     // the hotbar, "" for an empty slot
    }

    /// <summary>
    /// Which abilities a character may cast, and the hotbar they sit on.
    /// Abilities come from two places: the skill tree (BindSkillTree: every node with an AbilityId that has a rank)
    /// and direct grants (Grant: a story reward). Slots fill themselves in unlock order; Assign moves them around.
    /// </summary>
    public sealed class AbilityBook
    {
        public const int DefaultSlots = 4;

        private readonly HashSet<string> _granted = new HashSet<string>();
        private readonly HashSet<string> _fromTree = new HashSet<string>();
        private readonly List<string> _order = new List<string>();
        private readonly string[] _slots;
        private SkillTreeState _tree;

        /// <summary>On: a newly unlocked ability takes the first empty slot by itself.</summary>
        public bool AutoAssign = true;

        public event Action Changed;

        public AbilityBook(int slotCount = DefaultSlots)
        {
            _slots = new string[Math.Max(1, slotCount)];
        }

        public int SlotCount { get { return _slots.Length; } }
        public IList<string> Unlocked { get { return _order; } }

        public bool Has(string id)
        {
            return !string.IsNullOrEmpty(id) && (_granted.Contains(id) || _fromTree.Contains(id));
        }

        public string SlotAt(int slot) { return slot >= 0 && slot < _slots.Length ? _slots[slot] : null; }

        public void Grant(string id)
        {
            if (string.IsNullOrEmpty(id) || !_granted.Add(id)) return;
            Reconcile(AutoAssign);
        }

        public void Revoke(string id)
        {
            if (!_granted.Remove(id)) return;
            Reconcile(AutoAssign);
        }

        /// <summary>Follows a character's skill tree from now on: buying or refunding a node updates the book at once.</summary>
        public void BindSkillTree(SkillTreeState tree)
        {
            if (_tree != null) _tree.Changed -= OnTreeChanged;
            _tree = tree;
            if (_tree != null) _tree.Changed += OnTreeChanged;
            SyncTree(AutoAssign);
        }

        private void OnTreeChanged() { SyncTree(AutoAssign); }

        private void SyncTree(bool autoFill)
        {
            _fromTree.Clear();
            if (_tree != null)
            {
                var ids = _tree.UnlockedAbilities();
                for (int i = 0; i < ids.Count; i++) _fromTree.Add(ids[i]);
            }
            Reconcile(autoFill);
        }

        public bool Assign(int slot, string id)
        {
            if (slot < 0 || slot >= _slots.Length || !Has(id)) return false;
            int from = Array.IndexOf(_slots, id);
            if (from == slot) return true;
            string displaced = _slots[slot];
            _slots[slot] = id;
            if (from >= 0) _slots[from] = displaced;   // already on the bar elsewhere: swap, never duplicate
            RaiseChanged();
            return true;
        }

        public void ClearSlot(int slot)
        {
            if (slot < 0 || slot >= _slots.Length || _slots[slot] == null) return;
            _slots[slot] = null;
            RaiseChanged();
        }

        // Drops what is no longer owned, keeps unlock order, and (optionally) puts new abilities on empty slots.
        private void Reconcile(bool autoFill)
        {
            bool changed = false;

            for (int i = _order.Count - 1; i >= 0; i--)
                if (!Has(_order[i])) { _order.RemoveAt(i); changed = true; }

            AddNew(_fromTree, ref changed);
            AddNew(_granted, ref changed);

            for (int s = 0; s < _slots.Length; s++)
                if (_slots[s] != null && !Has(_slots[s])) { _slots[s] = null; changed = true; }

            if (autoFill)
            {
                for (int i = 0; i < _order.Count; i++)
                {
                    if (Array.IndexOf(_slots, _order[i]) >= 0) continue;
                    int free = Array.IndexOf(_slots, null);
                    if (free < 0) break;
                    _slots[free] = _order[i];
                    changed = true;
                }
            }

            if (changed) RaiseChanged();
        }

        private void AddNew(HashSet<string> source, ref bool changed)
        {
            foreach (var id in source)
                if (!_order.Contains(id)) { _order.Add(id); changed = true; }
        }

        private void RaiseChanged() { if (Changed != null) Changed(); }

        // ---- Saving ----

        public AbilityBookSave ToSave()
        {
            var save = new AbilityBookSave();
            foreach (var id in _granted) save.Granted.Add(id);
            for (int i = 0; i < _slots.Length; i++) save.Slots.Add(_slots[i] ?? "");
            return save;
        }

        /// <summary>
        /// Restores grants and the hotbar. Tree-given abilities are not saved here (the skill tree save has them):
        /// load the tree first, or call BindSkillTree before this, so the slots can find their abilities.
        /// </summary>
        public void Load(AbilityBookSave save)
        {
            _granted.Clear();
            for (int i = 0; i < _slots.Length; i++) _slots[i] = null;
            _order.Clear();
            SyncTreeSilently();

            if (save != null)
            {
                for (int i = 0; i < save.Granted.Count; i++)
                    if (!string.IsNullOrEmpty(save.Granted[i])) _granted.Add(save.Granted[i]);

                for (int i = 0; i < save.Slots.Count && i < _slots.Length; i++)
                    _slots[i] = string.IsNullOrEmpty(save.Slots[i]) ? null : save.Slots[i];
            }

            // A saved empty slot stays empty; only slots that name something no longer owned are dropped.
            Reconcile(false);
            RaiseChanged();
        }

        private void SyncTreeSilently()
        {
            _fromTree.Clear();
            if (_tree == null) return;
            var ids = _tree.UnlockedAbilities();
            for (int i = 0; i < ids.Count; i++) _fromTree.Add(ids[i]);
        }
    }

    /// <summary>
    /// One character's casting: checks, mana, cooldowns, cast time, then runs the ability's selector and effects.
    /// Pure C#. Call Tick(dt) from your update (not while paused) and TryCast / CastSlot from input or AI.
    /// Also an IAbilityTrigger, so a weapon's AbilityProcEffect can fire an ability by its ProcId.
    /// </summary>
    public sealed class AbilityCaster : IAbilityTrigger
    {
        private readonly IWielder _owner;
        private readonly AbilityRegistry _registry;
        private readonly AbilityServices _services;
        private readonly Dictionary<string, float> _cooldowns = new Dictionary<string, float>();
        private readonly List<string> _keys = new List<string>();
        private readonly AbilityContext _ctx = new AbilityContext();

        private AbilityDef _casting;
        private float _castTimer;
        private Vec2 _castAim;

        public readonly ManaPool Mana;
        public readonly AbilityBook Book;

        public AbilityCaster(IWielder owner, AbilityRegistry registry, AbilityServices services,
                             ManaPool mana = null, AbilityBook book = null)
        {
            if (owner == null) throw new ArgumentNullException("owner");
            if (registry == null) throw new ArgumentNullException("registry");
            if (services == null) throw new ArgumentNullException("services");
            _owner = owner;
            _registry = registry;
            _services = services;
            Mana = mana ?? new ManaPool(owner);
            Book = book ?? new AbilityBook();
        }

        public IWielder Owner { get { return _owner; } }
        public bool IsCasting { get { return _casting != null; } }
        public AbilityDef Casting { get { return _casting; } }
        public float CastProgress { get { return _casting != null && _casting.CastTime > 0f ? 1f - _castTimer / _casting.CastTime : 0f; } }

        public event Action<AbilityDef> CastStarted;   // a cast with a wind-up began
        public event Action<AbilityDef> Cast;          // the effects just landed
        /// <summary>Just before the effects land: the aim, and where each target stands. For visuals.</summary>
        public event Action<AbilityDef, Vec2, IList<Vec2>> Targeted;
        public event Action<AbilityDef> CastCancelled; // the wind-up was interrupted (the cast is refunded)
        public event Action<string, CastFail> CastFailed;

        public float CooldownRemaining(string id)
        {
            float r;
            return _cooldowns.TryGetValue(id, out r) ? r : 0f;
        }

        /// <summary>1 = just cast, 0 = ready. For a radial cooldown on the HUD.</summary>
        public float CooldownFraction(string id)
        {
            AbilityDef def;
            if (!_registry.TryGet(id, out def) || def.Cooldown <= 0f) return 0f;
            return Math.Min(1f, CooldownRemaining(id) / def.Cooldown);
        }

        public void ResetCooldowns() { _cooldowns.Clear(); }

        /// <summary>Mana this ability costs this character, after branch discounts.</summary>
        public float CostOf(AbilityDef def)
        {
            float off = 0f;
            if (def.Branch == AuraBranch.Dawnreach) off = _owner.GetStat(StatId.EmissionDiscount);
            else if (def.Branch == AuraBranch.Dawnbind) off = _owner.GetStat(StatId.BindDiscount);
            else if (def.Branch == AuraBranch.Dawnforge) off = _owner.GetStat(StatId.ConstructDiscount);
            if (IsImbue(def)) off += _owner.GetStat(StatId.ImbueDiscount);
            return def.ManaCost * Math.Max(0f, 1f - off / 100f);
        }

        private float BranchBonus(AbilityDef def, AuraBranch branch, StatId stat)
        {
            return def.Branch == branch ? _owner.GetStat(stat) / 100f : 0f;
        }

        private static bool IsImbue(AbilityDef def)
        {
            for (int i = 0; i < def.Effects.Count; i++) if (def.Effects[i] is ImbueEffect) return true;
            return false;
        }

        /// <summary>Why this cast would fail right now, or None. Changes nothing.</summary>
        public CastFail CanCast(string id, Vec2 aim)
        {
            AbilityDef def;
            return Check(id, aim, out def);
        }

        public CastFail CastSlot(int slot, Vec2 aim)
        {
            string id = Book.SlotAt(slot);
            if (id == null) return CastFail.UnknownAbility;   // an empty slot is not an event worth a message
            return TryCast(id, aim);
        }

        public CastFail TryCast(string id, Vec2 aim, float charge = 0f)
        {
            _ctx.Charge = Math.Max(0f, Math.Min(1f, charge));
            AbilityDef def;
            CastFail fail = Check(id, aim, out def);
            if (fail != CastFail.None)
            {
                if (CastFailed != null) CastFailed(id, fail);
                return fail;
            }

            Mana.TrySpendMana(CostOf(def));
            _cooldowns[def.Id] = def.Cooldown * (1f - BranchBonus(def, AuraBranch.Dawnreach, StatId.ReachHaste))
                               * (1f - (IsImbue(def) ? _owner.GetStat(StatId.ImbueHaste) / 100f : 0f));

            if (def.CastTime > 0f)
            {
                _casting = def;
                _castTimer = def.CastTime * (1f - BranchBonus(def, AuraBranch.Dawnforge, StatId.ConstructHaste));
                _castAim = aim;
                if (CastStarted != null) CastStarted(def);
            }
            else Execute(def, aim);
            return CastFail.None;
        }

        /// <summary>Stops a cast in its wind-up. The mana comes back and the cooldown is cleared: an interrupted cast is free.</summary>
        public void CancelCast()
        {
            if (_casting == null) return;
            var def = _casting;
            _casting = null;
            Mana.Restore(CostOf(def));
            _cooldowns.Remove(def.Id);
            if (CastCancelled != null) CastCancelled(def);
        }

        public void Tick(float dt)
        {
            Mana.Tick(dt);

            if (_cooldowns.Count > 0)
            {
                _keys.Clear();
                _keys.AddRange(_cooldowns.Keys);
                for (int i = 0; i < _keys.Count; i++)
                {
                    float left = _cooldowns[_keys[i]] - dt;
                    if (left <= 0f) _cooldowns.Remove(_keys[i]); else _cooldowns[_keys[i]] = left;
                }
            }

            if (_casting == null) return;
            if (!IsAlive() || IsStilled()) { CancelCast(); return; }

            _castTimer -= dt;
            if (_castTimer > 0f) return;
            var def = _casting;
            _casting = null;
            Execute(def, _castAim);
        }

        /// <summary>IAbilityTrigger: a weapon proc casts this ability for free on the thing it hit.</summary>
        public void TriggerAbility(int abilityId, IWielder caster, IDamageable target)
        {
            AbilityDef def;
            if (!_registry.TryGetByProc(abilityId, out def)) return;

            var wielder = caster ?? _owner;
            var ctx = new AbilityContext { Def = def, Caster = wielder, Services = _services };
            ctx.Aim = target != null ? (target.Position - wielder.Position).Normalized : wielder.Facing.Normalized;
            if (target != null && target.IsAlive) ctx.Targets.Add(target);
            for (int i = 0; i < def.Effects.Count; i++) def.Effects[i].Apply(ctx);
        }

        // ------------------------------------------------------------------ internals

        private CastFail Check(string id, Vec2 aim, out AbilityDef def)
        {
            if (!_registry.TryGet(id, out def)) return CastFail.UnknownAbility;
            if (!Book.Has(id)) return CastFail.NotUnlocked;
            if (!IsAlive()) return CastFail.Dead;
            if (IsStilled()) return CastFail.Stilled;
            if (_casting != null) return CastFail.Busy;
            if (CooldownRemaining(id) > 0f) return CastFail.OnCooldown;
            if (Mana.Current < CostOf(def)) return CastFail.NotEnoughMana;
            if (def.RequireTargets && !AnyTarget(def, aim)) return CastFail.NoTargets;
            return CastFail.None;
        }

        private bool AnyTarget(AbilityDef def, Vec2 aim)
        {
            Prepare(def, aim);
            def.Selector.Select(_ctx, _ctx.Targets);
            return _ctx.Targets.Count > 0;
        }

        private void Prepare(AbilityDef def, Vec2 aim)
        {
            _ctx.Def = def;
            _ctx.RangeScale = 1f + BranchBonus(def, AuraBranch.Dawnreach, StatId.ReachRange) + BranchBonus(def, AuraBranch.Dawnbind, StatId.BindRange);
            _ctx.ArcScale = 1f + BranchBonus(def, AuraBranch.Dawnreach, StatId.AimWidth);
            _ctx.Caster = _owner;
            _ctx.Services = _services;
            _ctx.Aim = aim.SqrLength > 0.0001f ? aim.Normalized : _owner.Facing.Normalized;
            _ctx.Targets.Clear();
        }

        private void Execute(AbilityDef def, Vec2 aim)
        {
            Prepare(def, aim);
            _ctx.ManaFraction = Mana.Max > 0f ? (Mana.Current + CostOf(def)) / Mana.Max : 0f;
            def.Selector.Select(_ctx, _ctx.Targets);

            if (def.RequireTargets && _ctx.Targets.Count == 0)
            {
                // Somebody left while the cast wound up: nothing was cast, so nothing is spent.
                Mana.Restore(CostOf(def));
                _cooldowns.Remove(def.Id);
                if (CastFailed != null) CastFailed(def.Id, CastFail.NoTargets);
                return;
            }

            if (Targeted != null)
            {
                var points = new List<Vec2>(_ctx.Targets.Count);
                for (int i = 0; i < _ctx.Targets.Count; i++) points.Add(_ctx.Targets[i].Position);   // before a push moves them
                Targeted(def, _ctx.Aim, points);
            }
            for (int i = 0; i < def.Effects.Count; i++) def.Effects[i].Apply(_ctx);
            if (Cast != null) Cast(def);
        }

        private bool IsAlive()
        {
            var d = _owner as IDamageable;
            return d == null || d.IsAlive;
        }

        private bool IsStilled()
        {
            var s = _owner as IStatusReadout;
            return s != null && s.IsStilled;
        }
    }
}
