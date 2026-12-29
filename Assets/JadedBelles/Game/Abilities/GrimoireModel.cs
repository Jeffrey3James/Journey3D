using System;
using System.Collections.Generic;

using Game.Progression;

namespace Game.Abilities
{
    public enum GrimoireMark { Unwritten, Sealed, Ready, Inscribed }

    /// <summary>
    /// What the grimoire screen is showing and what the buttons do. No Unity: the view only draws this.
    /// One chapter per branch, five tiers of ten nodes; the last cell of tier V is the pinnacle.
    /// </summary>
    public sealed class GrimoireModel
    {
        public const int Rows = 5, Cols = 10;

        public static readonly AuraBranch[] Chapters =
            { AuraBranch.Dawnward, AuraBranch.Dawnshift, AuraBranch.Dawnreach, AuraBranch.Dawnforge, AuraBranch.Dawnbind };

        private readonly List<SkillNodeDef>[] _pages = new List<SkillNodeDef>[5];

        public readonly SkillTreeState State;
        public readonly SkillTreeDef Tree;
        public readonly AbilityBook Book;

        public int Chapter { get; private set; }
        public int Row { get; private set; }
        public int Col { get; private set; }
        /// <summary>True while waiting for a slot to put the selected spell in.</summary>
        public bool Preparing { get; private set; }

        public GrimoireModel(SkillTreeState state, SkillTreeDef tree, AbilityBook book)
        {
            State = state; Tree = tree; Book = book;
            for (int i = 0; i < Chapters.Length; i++)
            {
                _pages[i] = new List<SkillNodeDef>(tree.InBranch(Chapters[i]));
                _pages[i].Sort((a, b) => Number(a).CompareTo(Number(b)));
            }
        }

        private static int Number(SkillNodeDef node)
        {
            return int.Parse(node.Id.Value.Substring(node.Id.Value.LastIndexOf('_') + 1));
        }

        public SkillNodeDef NodeAt(int row, int col)
        {
            var page = _pages[Chapter];
            int i = row * Cols + col;
            return i < page.Count ? page[i] : null;
        }

        public SkillNodeDef Selected { get { return NodeAt(Row, Col); } }

        public GrimoireMark Mark(SkillNodeDef node)
        {
            if (State.RankOf(node.Id) > 0 || HasSpell(node)) return GrimoireMark.Inscribed;
            var block = State.CanInvest(node.Id);
            if (block == SkillBlock.ComingSoon) return GrimoireMark.Unwritten;
            return block == SkillBlock.None ? GrimoireMark.Ready : GrimoireMark.Sealed;
        }

        private bool HasSpell(SkillNodeDef node) { return !string.IsNullOrEmpty(node.AbilityId) && Book.Has(node.AbilityId); }

        /// <summary>One line on where the selected node stands.</summary>
        public string Explain(SkillNodeDef node)
        {
            if (Mark(node) == GrimoireMark.Inscribed) return "Inscribed";
            switch (State.CanInvest(node.Id))
            {
                case SkillBlock.None: return "Ready to inscribe: " + node.CostPerRank + " point" + (node.CostPerRank == 1 ? "" : "s");
                case SkillBlock.ComingSoon: return "This page is still blank (not built yet)";
                case SkillBlock.BranchLocked: return "Your affinity cannot read this chapter";
                case SkillBlock.LevelTooLow: return "Needs level " + node.RequiredLevel;
                case SkillBlock.NotEnoughPoints: return "No skill points to spend";
                default:
                    if (!string.IsNullOrEmpty(node.GateGroup))
                    {
                        int have = 0;
                        foreach (var other in Tree.Nodes)
                            if (other.Group == node.GateGroup) have += State.RankOf(other.Id);
                        if (have < node.GateRanks) return "Inscribe " + (node.GateRanks - have) + " more from the tier before";
                    }
                    return "Sealed: an earlier page comes first";
            }
        }

        public void Move(int dx, int dy)
        {
            if (Preparing) return;
            Col = (Col + dx + Cols) % Cols;
            Row = (Row + dy + Rows) % Rows;
        }

        public void Select(int row, int col)
        {
            Preparing = false;
            Row = Math.Max(0, Math.Min(Rows - 1, row));
            Col = Math.Max(0, Math.Min(Cols - 1, col));
        }

        public void TurnTo(int chapter)
        {
            Preparing = false;
            Chapter = (chapter + Chapters.Length) % Chapters.Length;
        }

        /// <summary>Buys the selected node, or starts preparing its spell if it is already owned.</summary>
        public void Confirm()
        {
            var node = Selected;
            if (node == null) return;
            if (HasSpell(node)) Preparing = !Preparing;
            else State.Invest(node.Id);
        }

        public void Prepare(int slot)
        {
            var node = Selected;
            if (!Preparing || node == null) return;
            Book.Assign(slot, node.AbilityId);
            Preparing = false;
        }

        public void Unmake()
        {
            var node = Selected;
            Preparing = false;
            if (node != null) State.Refund(node.Id);
        }

        /// <summary>False when there was nothing to back out of, so the book should close.</summary>
        public bool Back()
        {
            if (!Preparing) return false;
            Preparing = false;
            return true;
        }
    }
}
