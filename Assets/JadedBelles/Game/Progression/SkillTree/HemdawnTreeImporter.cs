using System;
using System.Collections.Generic;

namespace Game.Progression
{
    // The shape of hemdawn_skill_tree.json. Plain public fields so Unity's JsonUtility can fill it in
    // (HemdawnTreeAsset does that), and so tests can build it by hand. Extra JSON keys (role, theme...) are simply ignored.

    [Serializable] public sealed class HemdawnNodeData
    {
        public string id;
        public int index;
        public int tier;
        public string name;
        public string type;     // Active, Buff or Pinnacle
        public string effect;
    }

    [Serializable] public sealed class HemdawnBranchData
    {
        public string branch;   // Dawnward ... Dawnbind
        public string pinnacle;
        public List<HemdawnNodeData> nodes = new List<HemdawnNodeData>();
    }

    [Serializable] public sealed class HemdawnTreeData
    {
        public List<HemdawnBranchData> branches = new List<HemdawnBranchData>();
    }

    public sealed class HemdawnImportResult
    {
        public SkillTreeDef Tree;
        /// <summary>Problems with the data itself. If this is not empty, Tree is null.</summary>
        public readonly List<string> Errors = new List<string>();
        /// <summary>Things worth knowing but not fatal (an Active node with no ability behind it yet, for example).</summary>
        public readonly List<string> Notes = new List<string>();
        public int ActivesWithoutAbility;
        public int AbilitiesLinked;
        public bool Ok { get { return Errors.Count == 0 && Tree != null; } }
    }

    /// <summary>
    /// Turns the Hemdawn design data (5 branches x 50 nodes) into a SkillTreeDef.
    ///
    /// Rules taken from the design README:
    ///  - 5 tiers of 10 nodes; the gate is 6 bought nodes from the tier before (exact, via SkillNodeDef.GateGroup).
    ///  - The pinnacle (node 50) needs 8 bought nodes from tier V.
    ///  - Every node is one rank costing one point. Who may use a branch is SkillTreeState's job (the ring), not the importer's.
    ///
    /// Abilities: pass a map from node id to ability id (see Game.Abilities.AbilityTreeLinks.Default). Mapped nodes get AbilityId.
    /// Not mapped here: the passive stat effects ("+10% max mana"); the data holds them as text only. Add SkillStatEffect
    /// entries to the nodes after import (or extend this) when you decide the real numbers.
    /// </summary>
    public static class HemdawnTreeImporter
    {
        public const int TiersPerBranch = 5;
        public const int NodesPerTier = 10;
        public const int GateNodes = 6;
        public const int PinnacleGateNodes = 8;

        public static string Group(AuraBranch branch, int tier) { return branch + ".t" + tier; }
        public static string PinnacleGroup(AuraBranch branch) { return branch + ".pinnacle"; }

        public static HemdawnImportResult Import(HemdawnTreeData data, IDictionary<string, string> abilityByNodeId = null)
        {
            var r = new HemdawnImportResult();
            if (data == null || data.branches == null || data.branches.Count == 0)
            {
                r.Errors.Add("No branches in the data.");
                return r;
            }

            var tree = new SkillTreeDef();
            var seenBranches = new HashSet<AuraBranch>();
            var seenIds = new HashSet<string>();

            for (int b = 0; b < data.branches.Count; b++)
            {
                var bd = data.branches[b];
                AuraBranch branch;
                if (bd == null || !TryParseBranch(bd.branch, out branch))
                {
                    r.Errors.Add("Unknown branch '" + (bd == null ? "null" : bd.branch) + "'.");
                    continue;
                }
                if (!seenBranches.Add(branch)) { r.Errors.Add("Branch " + branch + " appears twice."); continue; }
                if (bd.nodes == null || bd.nodes.Count != TiersPerBranch * NodesPerTier)
                {
                    r.Errors.Add(branch + " has " + (bd.nodes == null ? 0 : bd.nodes.Count) + " nodes, expected " + TiersPerBranch * NodesPerTier + ".");
                    continue;
                }

                var perTier = new int[TiersPerBranch + 1];
                for (int n = 0; n < bd.nodes.Count; n++)
                {
                    var nd = bd.nodes[n];
                    if (string.IsNullOrEmpty(nd.id)) { r.Errors.Add(branch + " node #" + (n + 1) + " has no id."); continue; }
                    if (!seenIds.Add(nd.id)) { r.Errors.Add("Duplicate node id " + nd.id + "."); continue; }
                    if (nd.tier < 1 || nd.tier > TiersPerBranch) { r.Errors.Add(nd.id + ": tier " + nd.tier + " is outside 1-" + TiersPerBranch + "."); continue; }

                    perTier[nd.tier]++;
                    bool pinnacle = string.Equals(nd.type, "Pinnacle", StringComparison.OrdinalIgnoreCase);

                    var node = new SkillNodeDef
                    {
                        Id = new SkillId(nd.id),
                        Branch = branch,
                        Name = nd.name,
                        Description = nd.effect,
                        MaxRank = 1,
                        CostPerRank = 1,
                        UiTier = nd.tier,
                        UiSlot = ((nd.index > 0 ? nd.index : n + 1) - 1) % NodesPerTier,
                        // The pinnacle is counted apart from tier V, so "8 of tier V" never includes itself.
                        Group = pinnacle ? PinnacleGroup(branch) : Group(branch, nd.tier)
                    };

                    if (pinnacle)
                    {
                        node.GateGroup = Group(branch, TiersPerBranch);
                        node.GateRanks = PinnacleGateNodes;
                    }
                    else if (nd.tier > 1)
                    {
                        node.GateGroup = Group(branch, nd.tier - 1);
                        node.GateRanks = GateNodes;
                    }

                    string ability;
                    if (abilityByNodeId != null && abilityByNodeId.TryGetValue(nd.id, out ability) && !string.IsNullOrEmpty(ability))
                    {
                        node.AbilityId = ability;
                        r.AbilitiesLinked++;
                    }
                    else if (string.Equals(nd.type, "Active", StringComparison.OrdinalIgnoreCase) || pinnacle)
                        r.ActivesWithoutAbility++;

                    tree.Add(node);
                }

                for (int t = 1; t <= TiersPerBranch; t++)
                {
                    if (perTier[t] != NodesPerTier) r.Errors.Add(branch + " tier " + t + " has " + perTier[t] + " nodes, expected " + NodesPerTier + ".");
                }
            }

            for (int b = 0; b < AuraRing.Count; b++)
                if (!seenBranches.Contains((AuraBranch)b)) r.Errors.Add("Branch " + (AuraBranch)b + " is missing.");

            if (abilityByNodeId != null)
                foreach (var key in abilityByNodeId.Keys)
                {
                    SkillNodeDef missing;
                    if (!tree.TryGet(new SkillId(key), out missing)) r.Errors.Add("Ability link names node '" + key + "', which is not in the data.");
                }

            if (r.Errors.Count > 0) return r;

            var treeErrors = tree.Validate();
            for (int i = 0; i < treeErrors.Count; i++) r.Errors.Add(treeErrors[i]);
            if (r.Errors.Count > 0) return r;

            r.Tree = tree;
            if (r.ActivesWithoutAbility > 0)
                r.Notes.Add(r.ActivesWithoutAbility + " active/pinnacle nodes have no ability behind them yet; buying them gives nothing until you add one.");
            return r;
        }

        private static bool TryParseBranch(string name, out AuraBranch branch)
        {
            for (int i = 0; i < AuraRing.Count; i++)
                if (string.Equals(((AuraBranch)i).ToString(), name, StringComparison.OrdinalIgnoreCase)) { branch = (AuraBranch)i; return true; }
            branch = AuraBranch.Dawnward;
            return false;
        }
    }
}
