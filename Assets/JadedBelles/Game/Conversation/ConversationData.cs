using System;
using System.Collections.Generic;

namespace Conversations
{
    /// <summary>
    /// One step of a conversation: a Line (someone speaks) or a Branch (routes by game state, shows nothing).
    /// Nodes point at each other directly, so there are no node-id strings to mistype or forget to define.
    /// Only this assembly can create node types, so the runner always knows every kind it may meet.
    /// </summary>
    public abstract class ConversationNode
    {
        internal ConversationNode() { }
    }

    /// <summary>
    /// Someone speaks. Continue to another node with Say / GoTo, or offer Options; a line with neither ends the conversation.
    /// </summary>
    public sealed class Line : ConversationNode
    {
        public readonly Speaker Speaker;
        public readonly string Text;
        public ConversationNode Next { get; private set; }               // null: the conversation ends here (unless there are choices)
        public readonly List<Choice> Choices = new List<Choice>();
        public readonly List<Effect> OnEnter = new List<Effect>();

        public Line(Speaker speaker, string text)
        {
            if (speaker == null) throw new ArgumentNullException("speaker", "Every line needs a Speaker (Speaker.Narrator for none).");
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("A line needs text.", "text");
            Speaker = speaker;
            Text = text;
        }

        public static Line Of(Speaker speaker, string text) { return new Line(speaker, text); }

        /// <summary>Adds a new line after this one and returns the NEW line, so calls chain: a.Say(..).Say(..).</summary>
        public Line Say(Speaker speaker, string text)
        {
            var next = new Line(speaker, text);
            GoTo(next);
            return next;
        }

        /// <summary>Continue to an existing node (a shared outro, a branch, an earlier line to loop back). Returns this line.</summary>
        public Line GoTo(ConversationNode next)
        {
            if (next == null) throw new ArgumentNullException("next", "Leave the line without a next node to end the conversation.");
            if (Next != null) throw new InvalidOperationException("The line \"" + Text + "\" already continues to another node.");
            if (Choices.Count > 0) throw new InvalidOperationException("The line \"" + Text + "\" has options, so it can't also continue on its own.");
            Next = next;
            return this;
        }

        /// <summary>A player choice on this line. A null next ends the conversation when it is picked.</summary>
        public Line Option(string text, ConversationNode next, params Effect[] effects)
        {
            return AddChoice(null, text, next, effects);
        }

        /// <summary>Like Option, but hidden unless the condition holds.</summary>
        public Line OptionIf(Condition when, string text, ConversationNode next, params Effect[] effects)
        {
            if (when == null) throw new ArgumentNullException("when");
            return AddChoice(when, text, next, effects);
        }

        /// <summary>Effects that fire when this line is shown.</summary>
        public Line Enter(params Effect[] effects)
        {
            EffectList.AddAll(OnEnter, effects);
            return this;
        }

        Line AddChoice(Condition when, string text, ConversationNode next, Effect[] effects)
        {
            if (Next != null) throw new InvalidOperationException("The line \"" + Text + "\" already continues on its own, so it can't also have options.");
            if (string.IsNullOrEmpty(text)) throw new ArgumentException("An option needs text.", "text");
            Choices.Add(new Choice(text, next, when, effects));
            return this;
        }
    }

    /// <summary>
    /// Routes to the first case whose condition holds, so one conversation can say different things by game state.
    /// Put Else last. With no Else and no match the conversation simply ends.
    /// </summary>
    public sealed class Branch : ConversationNode
    {
        public readonly List<BranchCase> Cases = new List<BranchCase>();
        public bool HasElse { get; private set; }

        public Branch If(Condition when, ConversationNode next)
        {
            if (when == null) throw new ArgumentNullException("when", "Use Else() for the fallback case.");
            if (HasElse) throw new InvalidOperationException("Else() must be the last case of a Branch.");
            Cases.Add(new BranchCase(when, next));
            return this;
        }

        public Branch Else(ConversationNode next)
        {
            if (HasElse) throw new InvalidOperationException("A Branch can only have one Else().");
            HasElse = true;
            Cases.Add(new BranchCase(null, next));
            return this;
        }
    }

    public sealed class BranchCase
    {
        public readonly Condition When;                  // null = "else"
        public readonly ConversationNode Next;           // null ends the conversation

        internal BranchCase(Condition when, ConversationNode next)
        {
            When = when;
            Next = next;
        }
    }

    public sealed class Choice
    {
        public readonly string Text;
        public readonly ConversationNode Next;           // null ends the conversation
        public readonly Condition When;                  // optional: hidden unless true
        public readonly List<Effect> Effects = new List<Effect>();

        internal Choice(string text, ConversationNode next, Condition when, Effect[] effects)
        {
            Text = text;
            Next = next;
            When = when;
            EffectList.AddAll(Effects, effects);
        }
    }

    /// <summary>
    /// A conversation: an id, the node it starts at, and effects that fire when it ends.
    /// Building one walks the graph once, so a broken conversation fails when the content is created, not mid-dialogue.
    /// </summary>
    public sealed class ConversationDef
    {
        public readonly ConversationId Id;
        public readonly ConversationNode Start;
        public readonly List<Effect> OnEnd = new List<Effect>();

        public ConversationDef(ConversationId id, ConversationNode start)
        {
            if (!id.IsValid) throw new ArgumentException("A conversation needs an id.", "id");
            if (start == null) throw new ArgumentNullException("start");
            Id = id;
            Start = start;
            Validate();
        }

        /// <summary>Effects that fire when the whole conversation ends, however it ends.</summary>
        public ConversationDef Then(params Effect[] effects)
        {
            EffectList.AddAll(OnEnd, effects);
            return this;
        }

        void Validate()
        {
            var seen = new HashSet<ConversationNode>();
            var pending = new Stack<ConversationNode>();
            pending.Push(Start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node)) continue;

                var branch = node as Branch;
                if (branch != null)
                {
                    if (branch.Cases.Count == 0)
                        throw new InvalidOperationException("Conversation '" + Id + "' has a Branch with no cases.");
                    for (int i = 0; i < branch.Cases.Count; i++) pending.Push(branch.Cases[i].Next);
                    continue;
                }

                var line = (Line)node;
                pending.Push(line.Next);
                for (int i = 0; i < line.Choices.Count; i++) pending.Push(line.Choices[i].Next);
            }
        }
    }

    static class EffectList
    {
        internal static void AddAll(List<Effect> into, Effect[] effects)
        {
            if (effects == null) return;
            for (int i = 0; i < effects.Length; i++)
            {
                if (effects[i] == null) throw new ArgumentNullException("effects", "An effect in the list is null.");
                into.Add(effects[i]);
            }
        }
    }
}
