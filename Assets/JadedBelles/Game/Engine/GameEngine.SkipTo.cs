using System.Collections.Generic;
using Quests;

namespace GameCore
{
    public sealed partial class GameEngine
    {
        /// <summary>
        /// Testing aid: completes every step before the given one, so a scene can start at a later chapter.
        /// Rewards and .Sets flags are applied; cutscenes and interruptions belonging to skipped steps do not play.
        /// Returns true when the target ends up Active.
        /// </summary>
        public bool SkipTo(string nodeId)
        {
            var target = Quests.Get(nodeId);
            if (target == null) return false;

            var before = new Dictionary<string, QuestNode>();
            CollectBefore(Quests.Root, target, before);

            // Mark them as already seen BEFORE completing anything, or completing a step queues its scene.
            foreach (var node in before.Values)
            {
                var c = node.Def.Condition;
                if (c != null && c.Type == GameModel.ConditionTypes.Cutscene) Facts.SetFlag(SeenPrefix + c.Key);
            }
            foreach (var t in cutsceneTriggers)
                if (before.ContainsKey(t.NodeId)) Facts.SetFlag(SeenPrefix + t.CutsceneId);
            foreach (var t in interruptTriggers)
                if (before.ContainsKey(t.NodeId)) Facts.SetFlag(t.SeenFlag);

            for (int guard = 0; guard < 500 && target.State != NodeState.Active; guard++)
            {
                QuestNode next = null;
                foreach (var leaf in Quests.ActiveLeaves())
                    if (before.ContainsKey(leaf.Id)) { next = leaf; break; }
                if (next == null) break;
                Quests.Complete(next.Id);
            }
            return target.State == NodeState.Active;
        }

        // Tree order, stopping at the target. True once it has been reached.
        static bool CollectBefore(QuestNode node, QuestNode target, Dictionary<string, QuestNode> into)
        {
            if (node == target) return true;
            into[node.Id] = node;
            for (int i = 0; i < node.Children.Count; i++)
                if (CollectBefore(node.Children[i], target, into)) return true;
            return false;
        }
    }
}
