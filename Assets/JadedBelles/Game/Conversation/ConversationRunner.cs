using System;
using System.Collections.Generic;

namespace Conversations
{
    /// <summary>
    /// Runs one conversation at a time. Pure C#: the UI listens to NodeShown / Ended and calls Advance() or Choose().
    /// </summary>
    public sealed class ConversationRunner
    {
        readonly IConversationHost host;
        ConversationDef def;

        public bool Active { get; private set; }

        /// <summary>The line being shown. Branches never show, so this is always a Line (or null when idle).</summary>
        public Line Current { get; private set; }

        /// <summary>Choices of the current line whose conditions hold. Empty means "tap to continue".</summary>
        public readonly List<Choice> VisibleChoices = new List<Choice>();

        public event Action<ConversationDef> Started;
        public event Action<Line> NodeShown;
        public event Action<ConversationDef> Ended;

        public ConversationRunner(IConversationHost host)
        {
            this.host = host;
        }

        public bool Start(ConversationDef conversation)
        {
            if (conversation == null || Active) return false;
            def = conversation;
            Active = true;
            if (Started != null) Started(def);
            Enter(def.Start);
            return true;
        }

        /// <summary>Continue past a line that has no choices.</summary>
        public void Advance()
        {
            if (!Active || Current == null || VisibleChoices.Count > 0) return;
            Enter(Current.Next);
        }

        public bool Choose(int index)
        {
            if (!Active || index < 0 || index >= VisibleChoices.Count) return false;
            var choice = VisibleChoices[index];
            for (int i = 0; i < choice.Effects.Count; i++) host.Apply(choice.Effects[i]);
            Enter(choice.Next);
            return true;
        }

        void Enter(ConversationNode node)
        {
            int guard = 0;
            while (true)
            {
                if (node == null || ++guard > 64)
                {
                    End();
                    return;
                }

                var branch = node as Branch;
                if (branch != null)
                {
                    ConversationNode next = null;
                    for (int i = 0; i < branch.Cases.Count; i++)
                    {
                        var c = branch.Cases[i];
                        if (c.When == null || host.Check(c.When)) { next = c.Next; break; }
                    }
                    node = next;
                    continue;
                }

                var line = (Line)node;
                for (int i = 0; i < line.OnEnter.Count; i++) host.Apply(line.OnEnter[i]);

                Current = line;
                VisibleChoices.Clear();
                for (int i = 0; i < line.Choices.Count; i++)
                {
                    var ch = line.Choices[i];
                    if (ch.When == null || host.Check(ch.When)) VisibleChoices.Add(ch);
                }
                if (NodeShown != null) NodeShown(line);
                return;
            }
        }

        void End()
        {
            var finished = def;
            Active = false;
            Current = null;
            def = null;
            VisibleChoices.Clear();

            // End effects run after Active is false, so they may raise quest events or even start the next conversation.
            for (int i = 0; i < finished.OnEnd.Count; i++) host.Apply(finished.OnEnd[i]);
            if (Ended != null) Ended(finished);
        }
    }
}
