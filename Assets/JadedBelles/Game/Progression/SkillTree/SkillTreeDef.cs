using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Progression
{
    /// <summary>
    /// Names one skill node. Declare each once (static readonly) and pass the value everywhere, so a typo is a compile error.
    /// The text inside is what a save stores, so never change it once players have saves.
    /// Same idea as GameModel.QuestId (kept separate so Progression stays free of the Model assembly).
    /// </summary>
    public readonly struct SkillId : IEquatable<SkillId>
    {
        public readonly string Value;

        public SkillId(string value)
        {
            if (string.IsNullOrEmpty(value)) throw new ArgumentException("A skill needs an id.", "value");
            Value = value;
        }

        public bool IsValid { get { return !string.IsNullOrEmpty(Value); } }
        public bool Equals(SkillId other) { return string.Equals(Value, other.Value); }
        public override bool Equals(object obj) { return obj is SkillId && Equals((SkillId)obj); }
        public override int GetHashCode() { return Value == null ? 0 : Value.GetHashCode(); }
        public override string ToString() { return Value ?? string.Empty; }
        public static bool operator ==(SkillId a, SkillId b) { return a.Equals(b); }
        public static bool operator !=(SkillId a, SkillId b) { return !a.Equals(b); }
    }

    /// <summary>"Needs skill X at rank N or more before this node opens."</summary>
    public readonly struct SkillPrereq
    {
        public readonly SkillId Id;
        public readonly int MinRank;
        public SkillPrereq(SkillId id, int minRank = 1) { Id = id; MinRank = Math.Max(1, minRank); }
    }

    /// <summary>A stat change a node gives per rank. Total = per-rank value * current rank.</summary>
    public readonly struct SkillStatEffect
    {
        public readonly StatId Stat;
        public readonly float FlatPerRank;
        public readonly float PercentPerRank;
        public SkillStatEffect(StatId stat, float flatPerRank, float percentPerRank = 0f)
        {
            Stat = stat; FlatPerRank = flatPerRank; PercentPerRank = percentPerRank;
        }
    }

    /// <summary>One node. Plain data: build it in code, or fill it from a ScriptableObject in the Unity layer.</summary>
    public sealed class SkillNodeDef
    {
        public SkillId Id;
        public AuraBranch Branch;
        public string Name;
        public string Description;

        public int MaxRank = 1;
        public int CostPerRank = 1;

        /// <summary>Player level needed to put points in (0 = none).</summary>
        public int RequiredLevel;

        /// <summary>Points already spent in THIS branch before the node opens (the usual "tier gate").</summary>
        public int RequiredBranchPoints;

        /// <summary>
        /// Optional "tier gate": a label for a set of nodes (for example "Dawnbind.t2"). Nodes with no group are not counted.
        /// </summary>
        public string Group;

        /// <summary>
        /// Optional: this node opens only when at least GateRanks ranks are bought across the nodes whose Group is GateGroup
        /// (the hemdawn rule "6 of the 10 nodes of a tier open the next"). Empty = no gate.
        /// </summary>
        public string GateGroup;
        public int GateRanks;

        public List<SkillPrereq> Prerequisites = new List<SkillPrereq>();
        public List<SkillStatEffect> Effects = new List<SkillStatEffect>();

        /// <summary>Optional: an ability this node unlocks at rank 1 or more. The Unity/ability layer reads SkillTreeState.HasAbility.</summary>
        public string AbilityId;

        /// <summary>true = nothing is built for this node yet, so it can't be bought. See ComingSoonLock.</summary>
        public bool ComingSoon;

        /// <summary>Layout hint for the UI only (column = tier, row = slot). The engine never reads it.</summary>
        public int UiTier;
        public int UiSlot;
    }

    /// <summary>
    /// Locks Active and Pinnacle nodes that have no ability yet, so a player can't spend a point on nothing.
    /// A tier gate that asks for more nodes than can still be bought is lowered to that number, so the lock never
    /// blocks progress. Both undo themselves: once a node gets an ability it is open and counts toward the gate again.
    /// </summary>
    public static class ComingSoonLock
    {
        /// <summary>Call once, after import. Returns how many nodes were locked.</summary>
        public static int Apply(SkillTreeDef tree, ICollection<string> activeNodeIds)
        {
            int locked = 0;
            foreach (var node in tree.Nodes)
            {
                node.ComingSoon = string.IsNullOrEmpty(node.AbilityId) && activeNodeIds.Contains(node.Id.Value);
                if (node.ComingSoon) locked++;
            }
            foreach (var node in tree.Nodes)
            {
                if (string.IsNullOrEmpty(node.GateGroup)) continue;
                int open = 0;
                foreach (var other in tree.Nodes)
                    if (other.Group == node.GateGroup && !other.ComingSoon) open += other.MaxRank;
                if (open < node.GateRanks) node.GateRanks = open;
            }
            return locked;
        }
    }

    /// <summary>The whole tree: every node, all branches. Build once at startup, then keep it read-only.</summary>
    public sealed class SkillTreeDef
    {
        private readonly Dictionary<SkillId, SkillNodeDef> _nodes = new Dictionary<SkillId, SkillNodeDef>();
        private readonly List<SkillNodeDef> _ordered = new List<SkillNodeDef>();

        public IReadOnlyList<SkillNodeDef> Nodes { get { return _ordered; } }

        public SkillTreeDef Add(SkillNodeDef node)
        {
            if (node == null) throw new ArgumentNullException("node");
            if (!node.Id.IsValid) throw new ArgumentException("Node has no id.");
            if (_nodes.ContainsKey(node.Id)) throw new ArgumentException("Duplicate skill id: " + node.Id);
            _nodes.Add(node.Id, node);
            _ordered.Add(node);
            return this;
        }

        public bool TryGet(SkillId id, out SkillNodeDef node) { return _nodes.TryGetValue(id, out node); }

        public SkillNodeDef Get(SkillId id)
        {
            SkillNodeDef n;
            if (!_nodes.TryGetValue(id, out n)) throw new KeyNotFoundException("No skill: " + id);
            return n;
        }

        public List<SkillNodeDef> InBranch(AuraBranch branch)
        {
            var list = new List<SkillNodeDef>();
            for (int i = 0; i < _ordered.Count; i++)
                if (_ordered[i].Branch == branch) list.Add(_ordered[i]);
            return list;
        }

        /// <summary>Checks the data. Returns one line per problem; an empty list means the tree is sound. Run it at startup / in a content validator.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            for (int i = 0; i < _ordered.Count; i++)
            {
                var n = _ordered[i];
                if (n.MaxRank < 1) errors.Add(n.Id + ": MaxRank must be at least 1.");
                if (n.CostPerRank < 1) errors.Add(n.Id + ": CostPerRank must be at least 1.");
                if (n.RequiredLevel < 0 || n.RequiredBranchPoints < 0) errors.Add(n.Id + ": requirements cannot be negative.");
                for (int p = 0; p < n.Prerequisites.Count; p++)
                {
                    var pre = n.Prerequisites[p];
                    SkillNodeDef target;
                    if (pre.Id == n.Id) { errors.Add(n.Id + ": lists itself as a prerequisite."); continue; }
                    if (!_nodes.TryGetValue(pre.Id, out target)) { errors.Add(n.Id + ": prerequisite '" + pre.Id + "' does not exist."); continue; }
                    if (pre.MinRank > target.MaxRank) errors.Add(n.Id + ": needs '" + pre.Id + "' at rank " + pre.MinRank + " but its max is " + target.MaxRank + ".");
                }
            }
            var groupSize = new Dictionary<string, int>();
            for (int i = 0; i < _ordered.Count; i++)
            {
                string g = _ordered[i].Group;
                if (string.IsNullOrEmpty(g)) continue;
                int c; groupSize.TryGetValue(g, out c);
                groupSize[g] = c + _ordered[i].MaxRank;
            }
            for (int i = 0; i < _ordered.Count; i++)
            {
                var n = _ordered[i];
                if (string.IsNullOrEmpty(n.GateGroup)) continue;
                int size;
                if (!groupSize.TryGetValue(n.GateGroup, out size)) errors.Add(n.Id + ": gate group '" + n.GateGroup + "' has no nodes.");
                else if (n.GateRanks > size) errors.Add(n.Id + ": needs " + n.GateRanks + " ranks in '" + n.GateGroup + "' but it only has " + size + ".");
                if (n.GateGroup == n.Group) errors.Add(n.Id + ": gated by its own group.");
            }
            FindCycles(errors);
            return errors;
        }

        private void FindCycles(List<string> errors)
        {
            // 0 = unseen, 1 = on the current path, 2 = done
            var state = new Dictionary<SkillId, int>();
            for (int i = 0; i < _ordered.Count; i++)
                Visit(_ordered[i], state, errors);
        }

        private void Visit(SkillNodeDef n, Dictionary<SkillId, int> state, List<string> errors)
        {
            int s;
            state.TryGetValue(n.Id, out s);
            if (s == 2) return;
            if (s == 1) { errors.Add(n.Id + ": prerequisites loop back to this skill."); return; }
            state[n.Id] = 1;
            for (int p = 0; p < n.Prerequisites.Count; p++)
            {
                SkillNodeDef next;
                if (_nodes.TryGetValue(n.Prerequisites[p].Id, out next) && next != n) Visit(next, state, errors);
            }
            state[n.Id] = 2;
        }
    }
}
