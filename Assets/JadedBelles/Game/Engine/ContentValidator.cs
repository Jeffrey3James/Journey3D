using System.Collections.Generic;
using Conversations;
using Interactions;

namespace GameCore
{
    /// <summary>
    /// Finds content mistakes before anyone plays: a conversation, recipe or interactable that names a quest step which
    /// does not exist. These fail silently otherwise (the branch never fires, the recipe can never be crafted).
    /// Run it after the world is built: EngineBootstrap does, and the self-tests check the sample worlds.
    /// </summary>
    public static class ContentValidator
    {
        /// <returns>One readable line per problem. Empty means nothing was found.</returns>
        public static List<string> Validate(GameEngine e)
        {
            var problems = new List<string>();

            foreach (var kv in e.ConversationLibrary) CheckConversation(e, kv.Value, problems);

            for (int i = 0; i < e.Recipes.Count; i++)
            {
                var r = e.Recipes[i];
                if (!string.IsNullOrEmpty(r.QuestNodeId) && e.Quests.Get(r.QuestNodeId) == null)
                    problems.Add("Recipe '" + r.Id + "' serves quest step '" + r.QuestNodeId + "', which does not exist, so it can never be crafted.");
            }

            for (int i = 0; i < e.Interactions.All.Count; i++)
            {
                var it = e.Interactions.All[i];
                CheckNode(e, it.RequiresActive, "Interactable '" + it.Id + "' (requiresActive)", problems);
                CheckNode(e, it.RequiresStarted, "Interactable '" + it.Id + "' (requiresStarted)", problems);
                var pursue = it.Action as PursueAction;
                if (pursue != null) CheckNode(e, pursue.QuestNodeId, "Interactable '" + it.Id + "' (pursue)", problems);
            }

            for (int i = 0; i < e.InterruptTriggers.Count; i++)
            {
                var t = e.InterruptTriggers[i];
                string where = "Interruption on quest step '" + t.NodeId + "'";
                CheckNode(e, t.NodeId, where, problems);
                if (!e.HasConversation(t.Conversation))
                    problems.Add(where + " plays conversation '" + t.Conversation + "', which is not registered.");
                if (t.Speaker.IsValid && !GameModel.InteractableIds.IsDeclared(t.Speaker.Value))
                    problems.Add(where + " names speaker '" + t.Speaker + "', but no InteractableId with that value is declared.");
            }

            CheckOpeningUnlocks(e.Quests.Root, problems);

            return problems;
        }

        // A mistyped opening id in a quest would never unlock the real gate, and nothing would say why.
        static void CheckOpeningUnlocks(Quests.QuestNode node, List<string> problems)
        {
            for (int i = 0; i < node.Def.Rewards.Count; i++)
            {
                var unlock = node.Def.Rewards[i].Type as GameModel.OpeningUnlock;
                if (unlock != null && !GameModel.InteractableIds.IsDeclared(unlock.Opening.Value))
                    problems.Add("Quest step '" + node.Id + "' unlocks opening '" + unlock.Opening + "', but no InteractableId with that value is declared.");
            }
            for (int i = 0; i < node.Children.Count; i++) CheckOpeningUnlocks(node.Children[i], problems);
        }

        static void CheckNode(GameEngine e, string nodeId, string where, List<string> problems)
        {
            if (string.IsNullOrEmpty(nodeId)) return;
            if (e.Quests.Get(nodeId) == null)
                problems.Add(where + " names quest step '" + nodeId + "', but no step has that id.");
        }

        static void CheckConversation(GameEngine e, ConversationDef def, List<string> problems)
        {
            string where = "Conversation '" + def.Id + "'";
            var seen = new HashSet<ConversationNode>();
            var pending = new Stack<ConversationNode>();
            pending.Push(def.Start);

            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node)) continue;

                var branch = node as Branch;
                if (branch != null)
                {
                    for (int i = 0; i < branch.Cases.Count; i++)
                    {
                        CheckCondition(e, branch.Cases[i].When, where, problems);
                        pending.Push(branch.Cases[i].Next);
                    }
                    continue;
                }

                var line = node as Line;
                if (line == null) continue;
                CheckCondition(e, line.ShowIf, where, problems);
                CheckEffects(e, line.OnEnter, where, problems);
                pending.Push(line.Next);
                for (int i = 0; i < line.Choices.Count; i++)
                {
                    CheckCondition(e, line.Choices[i].When, where, problems);
                    CheckEffects(e, line.Choices[i].Effects, where, problems);
                    pending.Push(line.Choices[i].Next);
                }
            }

            CheckEffects(e, def.OnEnd, where, problems);
        }

        static void CheckCondition(GameEngine e, Condition c, string where, List<string> problems)
        {
            if (c == null) return;
            var active = c as QuestActiveCondition;
            if (active != null) CheckNode(e, active.NodeId, where, problems);
            var done = c as QuestDoneCondition;
            if (done != null) CheckNode(e, done.NodeId, where, problems);
            var negated = c as NegatedCondition;
            if (negated != null) CheckCondition(e, negated.Inner, where, problems);
            var compound = c as CompoundCondition;
            if (compound != null)
                for (int i = 0; i < compound.Parts.Count; i++) CheckCondition(e, compound.Parts[i], where, problems);
        }

        static void CheckEffects(GameEngine e, List<Effect> effects, string where, List<string> problems)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                var complete = effects[i] as CompleteQuestEffect;
                if (complete != null) CheckNode(e, complete.NodeId, where, problems);
            }
        }
    }
}
