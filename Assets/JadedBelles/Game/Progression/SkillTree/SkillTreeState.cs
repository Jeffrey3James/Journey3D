using System;
using System.Collections.Generic;

using Game.Core;

namespace Game.Progression
{
    /// <summary>Why a skill cannot take another rank right now. None means it can.</summary>
    public enum SkillBlock
    {
        None,
        UnknownSkill,
        MaxRank,
        BranchLocked,        // the player's affinity cannot use this branch
        LevelTooLow,
        PrereqMissing,
        BranchPointsTooLow,  // not enough points in the rest of this branch yet
        NotEnoughPoints,     // no skill points left to spend
        ComingSoon           // nothing is built behind this node yet
    }

    [Serializable] public sealed class SkillRankSave
    {
        public string Id;
        public int Rank;
    }

    /// <summary>Plain data for the save file. Primary is the branch name, or empty for the anomaly (Dawnbreak).</summary>
    [Serializable] public sealed class SkillTreeSave
    {
        public string Primary = "";
        public List<SkillRankSave> Ranks = new List<SkillRankSave>();
    }

    /// <summary>
    /// One character's progress through a SkillTreeDef: which ranks are bought, and what that does.
    /// Skill points come from (and go back to) the LevelSystem, so levelling stays the single source of points.
    /// Pass a StatSheet to have node effects applied to it automatically.
    /// </summary>
    public sealed class SkillTreeState : IStatSource
    {
        public string StatSourceName { get { return "Skills"; } }

        private readonly SkillTreeDef _tree;
        private readonly LevelSystem _levels;
        private readonly StatSheet _stats;
        private readonly Dictionary<SkillId, int> _ranks = new Dictionary<SkillId, int>();

        /// <summary>The branch this character is attuned to, or null for the anomaly who can use every branch.</summary>
        public AuraBranch? Primary { get; private set; }

        /// <summary>Total skill points currently sitting in the tree.</summary>
        public int PointsSpent { get; private set; }

        /// <summary>(skill, newRank) after a rank is bought or refunded.</summary>
        public event Action<SkillId, int> RankChanged;

        /// <summary>Fires after anything changes (ranks, respec, primary, load). The UI refreshes on this.</summary>
        public event Action Changed;

        public SkillTreeState(SkillTreeDef tree, LevelSystem levels, StatSheet stats = null)
        {
            if (tree == null) throw new ArgumentNullException("tree");
            if (levels == null) throw new ArgumentNullException("levels");
            _tree = tree;
            _levels = levels;
            _stats = stats;
        }

        public SkillTreeDef Tree { get { return _tree; } }

        public int RankOf(SkillId id)
        {
            int r;
            return _ranks.TryGetValue(id, out r) ? r : 0;
        }

        public bool CanUseBranch(AuraBranch branch) { return AuraRing.CanUse(Primary, branch); }

        public int BranchPoints(AuraBranch branch)
        {
            int total = 0;
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (n.Branch == branch) total += RankOf(n.Id) * n.CostPerRank;
            }
            return total;
        }

        // Points in the same branch EXCLUDING the node itself, so a node can never open itself by its own points.
        private int BranchPointsBelow(SkillNodeDef node)
        {
            return BranchPoints(node.Branch) - RankOf(node.Id) * node.CostPerRank;
        }

        private bool PrereqsMet(SkillNodeDef node)
        {
            for (int i = 0; i < node.Prerequisites.Count; i++)
                if (RankOf(node.Prerequisites[i].Id) < node.Prerequisites[i].MinRank) return false;
            return GateMet(node);
        }

        // The tier gate: enough ranks bought across the nodes of node.GateGroup.
        private bool GateMet(SkillNodeDef node)
        {
            if (string.IsNullOrEmpty(node.GateGroup) || node.GateRanks <= 0) return true;
            int have = 0;
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (n.Group == node.GateGroup) have += RankOf(n.Id);
            }
            return have >= node.GateRanks;
        }

        /// <summary>The first thing stopping another rank, or None. The UI uses this to grey a node out and say why.</summary>
        public SkillBlock CanInvest(SkillId id)
        {
            SkillNodeDef node;
            if (!_tree.TryGet(id, out node)) return SkillBlock.UnknownSkill;
            if (RankOf(id) >= node.MaxRank) return SkillBlock.MaxRank;
            if (node.ComingSoon) return SkillBlock.ComingSoon;
            if (!CanUseBranch(node.Branch)) return SkillBlock.BranchLocked;
            if (_levels.Level < node.RequiredLevel) return SkillBlock.LevelTooLow;
            if (!PrereqsMet(node)) return SkillBlock.PrereqMissing;
            if (BranchPointsBelow(node) < node.RequiredBranchPoints) return SkillBlock.BranchPointsTooLow;
            if (_levels.SkillPoints < node.CostPerRank) return SkillBlock.NotEnoughPoints;
            return SkillBlock.None;
        }

        public bool Invest(SkillId id)
        {
            if (CanInvest(id) != SkillBlock.None) return false;
            var node = _tree.Get(id);
            if (!_levels.SpendSkillPoints(node.CostPerRank)) return false;

            int rank = RankOf(id) + 1;
            _ranks[id] = rank;
            PointsSpent += node.CostPerRank;
            ApplyStats();
            if (RankChanged != null) RankChanged(id, rank);
            if (Changed != null) Changed();
            return true;
        }

        // After a hypothetical change, is every bought node still allowed to stand?
        private bool EverythingStillValid()
        {
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (RankOf(n.Id) <= 0) continue;
                if (!PrereqsMet(n)) return false;
                if (BranchPointsBelow(n) < n.RequiredBranchPoints) return false;
            }
            return true;
        }

        /// <summary>True when taking one rank back would not strand anything that depends on it.</summary>
        public bool CanRefund(SkillId id)
        {
            int rank = RankOf(id);
            if (rank <= 0) return false;
            SetRank(id, rank - 1);
            bool ok = EverythingStillValid();
            SetRank(id, rank);
            return ok;
        }

        public bool Refund(SkillId id)
        {
            if (!CanRefund(id)) return false;
            var node = _tree.Get(id);
            int rank = RankOf(id) - 1;
            SetRank(id, rank);
            PointsSpent -= node.CostPerRank;
            _levels.RefundSkillPoints(node.CostPerRank);
            ApplyStats();
            if (RankChanged != null) RankChanged(id, rank);
            if (Changed != null) Changed();
            return true;
        }

        private void SetRank(SkillId id, int rank)
        {
            if (rank <= 0) _ranks.Remove(id); else _ranks[id] = rank;
        }

        /// <summary>Free respec: every point goes back to the LevelSystem and the tree is empty.</summary>
        public void RespecAll()
        {
            if (PointsSpent > 0) _levels.RefundSkillPoints(PointsSpent);
            PointsSpent = 0;
            _ranks.Clear();
            ApplyStats();
            if (Changed != null) Changed();
        }

        /// <summary>
        /// Sets the affinity (null = anomaly). Refused if points already sit in a branch the new affinity cannot use:
        /// RespecAll first. This stops a character ending up with branches they are not allowed to have.
        /// </summary>
        public bool SetPrimary(AuraBranch? primary)
        {
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (RankOf(n.Id) > 0 && !AuraRing.CanUse(primary, n.Branch)) return false;
            }
            Primary = primary;
            if (Changed != null) Changed();
            return true;
        }

        /// <summary>True when any bought node with rank 1+ unlocks this ability id.</summary>
        public bool HasAbility(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return false;
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (n.AbilityId == abilityId && RankOf(n.Id) > 0) return true;
            }
            return false;
        }

        public List<string> UnlockedAbilities()
        {
            var list = new List<string>();
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                if (!string.IsNullOrEmpty(n.AbilityId) && RankOf(n.Id) > 0 && !list.Contains(n.AbilityId)) list.Add(n.AbilityId);
            }
            return list;
        }

        private void ApplyStats()
        {
            if (_stats == null) return;
            _stats.RemoveModifiers(this);
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                var n = _tree.Nodes[i];
                int rank = RankOf(n.Id);
                if (rank <= 0) continue;
                for (int e = 0; e < n.Effects.Count; e++)
                {
                    var fx = n.Effects[e];
                    _stats.AddModifier(this, fx.Stat, fx.FlatPerRank * rank, fx.PercentPerRank * rank);
                }
            }
        }

        // ---- Saving ----

        public SkillTreeSave ToSave()
        {
            var save = new SkillTreeSave();
            save.Primary = Primary.HasValue ? Primary.Value.ToString() : "";
            for (int i = 0; i < _tree.Nodes.Count; i++)
            {
                int rank = RankOf(_tree.Nodes[i].Id);
                if (rank > 0) save.Ranks.Add(new SkillRankSave { Id = _tree.Nodes[i].Id.Value, Rank = rank });
            }
            return save;
        }

        /// <summary>
        /// Restores ranks from a save. Like LevelSystem.Load it does NOT touch skill points (the level save already holds
        /// the unspent ones) and does not re-check rules, so a tree rebalance never rejects an old save.
        /// Returns how many saved skills no longer exist in the tree (their points are not refunded: keep skill ids stable).
        /// </summary>
        public int Load(SkillTreeSave save)
        {
            _ranks.Clear();
            PointsSpent = 0;
            Primary = null;
            int dropped = 0;

            if (save != null)
            {
                AuraBranch parsed;
                if (!string.IsNullOrEmpty(save.Primary) && Enum.TryParse(save.Primary, out parsed)) Primary = parsed;

                for (int i = 0; i < save.Ranks.Count; i++)
                {
                    var r = save.Ranks[i];
                    SkillNodeDef node;
                    if (r == null || string.IsNullOrEmpty(r.Id) || !_tree.TryGet(new SkillId(r.Id), out node)) { dropped++; continue; }
                    int rank = Math.Max(0, Math.Min(node.MaxRank, r.Rank));
                    if (rank == 0) continue;
                    _ranks[node.Id] = rank;
                    PointsSpent += rank * node.CostPerRank;
                }
            }

            ApplyStats();
            if (Changed != null) Changed();
            return dropped;
        }
    }
}
