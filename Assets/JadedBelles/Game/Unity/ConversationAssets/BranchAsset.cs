using System;
using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    [Serializable]
    public sealed class BranchCaseData
    {
        [Tooltip("Required: the first case whose condition holds wins.")]
        public ConditionSpec when = new ConditionSpec();
        public ConversationNodeAsset next;            // empty ends the conversation
    }

    /// <summary>Routes to the first case whose condition holds. Shows nothing. With no Else and no match the conversation ends.</summary>
    [CreateAssetMenu(menuName = "Journey 3D/Conversation/Branch", fileName = "Branch")]
    public sealed class BranchAsset : ConversationNodeAsset
    {
        public List<BranchCaseData> cases = new List<BranchCaseData>();

        [Tooltip("Tick to add a fallback that runs when no case matched.")]
        public bool hasElse;
        public ConversationNodeAsset elseNext;

        internal override IEnumerable<ConversationNodeAsset> Targets()
        {
            if (cases != null)
                for (int i = 0; i < cases.Count; i++) yield return cases[i].next;
            if (hasElse) yield return elseNext;
        }

        internal override ConversationNode Create() { return new Branch(); }

        internal override void Wire(ConversationNode node, Func<ConversationNodeAsset, ConversationNode> resolve)
        {
            var branch = (Branch)node;
            for (int i = 0; i < cases.Count; i++)
            {
                if (cases[i].when.IsEmpty)
                    throw new InvalidOperationException("Case " + i + " has no condition. Use the Else box for the fallback.");
                branch.If(cases[i].when.Build(), resolve(cases[i].next));
            }
            if (hasElse) branch.Else(resolve(elseNext));
        }
    }
}
