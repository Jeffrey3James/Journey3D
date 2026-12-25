using System;
using System.Collections.Generic;
using System.Text;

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

        /// <summary>Null: always shown. Otherwise the line is skipped when this is false and the conversation carries on at Next.</summary>
        public Condition ShowIf { get; private set; }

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

        /// <summary>
        /// Like Say, but the new line is only shown when the condition holds. When it doesn't, the conversation skips straight
        /// to whatever comes after it, so the story rejoins by itself: no Branch, no hand-wired rejoin. Returns the NEW line.
        ///   greet.SayIf(Condition.HasItem(sword), abraham, "Good steel.").Say(abraham, "Off you go.");
        /// </summary>
        public Line SayIf(Condition when, Speaker speaker, string text)
        {
            var next = new Line(speaker, text).OnlyIf(when);
            GoTo(next);
            return next;
        }

        /// <summary>
        /// Only show this line when the condition holds; otherwise skip it and continue at Next (its effects don't fire either).
        /// Combine several conditions with &amp; and |. A line with options can't be skipped, so it can't have a condition.
        /// </summary>
        public Line OnlyIf(Condition when)
        {
            if (when == null) throw new ArgumentNullException("when");
            if (ShowIf != null) throw new InvalidOperationException("The line \"" + Text + "\" already has a condition; combine them with & or |.");
            ShowIf = when;
            return this;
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
                if (line.ShowIf != null && line.Choices.Count > 0)
                    throw new InvalidOperationException("Conversation '" + Id + "': the line \"" + line.Text + "\" has options and a condition. " +
                        "If the condition failed the options would vanish and the conversation would end. Put the condition on the options (OptionIf) or route to the line with a Branch.");
                pending.Push(line.Next);
                for (int i = 0; i < line.Choices.Count; i++) pending.Push(line.Choices[i].Next);
            }

            CheckNoSilentLoops();
        }

        // A Branch, or a line that can be skipped, shows nothing. Game state can't change while the runner passes through them,
        // so a loop made only of those would repeat forever (the runner would give up after 64 steps and quietly end the talk).
        void CheckNoSilentLoops()
        {
            var state = new Dictionary<ConversationNode, int>();   // 1 = on the current silent path, 2 = finished
            var seen = new HashSet<ConversationNode>();
            var pending = new Stack<ConversationNode>();
            pending.Push(Start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || !seen.Add(node)) continue;
                CheckNoSilentLoops(node, state);

                var branch = node as Branch;
                if (branch != null)
                {
                    for (int i = 0; i < branch.Cases.Count; i++) pending.Push(branch.Cases[i].Next);
                    continue;
                }
                var line = (Line)node;
                pending.Push(line.Next);
                for (int i = 0; i < line.Choices.Count; i++) pending.Push(line.Choices[i].Next);
            }
        }

        // Follows only nodes that can be passed through without showing anything. A shown line ends the path,
        // so a hub that loops back through a Branch after the player picks an option is allowed.
        void CheckNoSilentLoops(ConversationNode node, Dictionary<ConversationNode, int> state)
        {
            if (node == null) return;
            var branch = node as Branch;
            var line = node as Line;
            if (branch == null && !(line.ShowIf != null && line.Choices.Count == 0)) return;

            int seen;
            if (state.TryGetValue(node, out seen))
            {
                if (seen == 1)
                    throw new InvalidOperationException("Conversation '" + Id + "' can loop forever through Branches and conditional lines without showing anything. " +
                        "Make sure at least one line on the loop is always shown.");
                return;
            }

            state[node] = 1;
            if (branch != null)
            {
                for (int i = 0; i < branch.Cases.Count; i++) CheckNoSilentLoops(branch.Cases[i].Next, state);
            }
            else
            {
                CheckNoSilentLoops(line.Next, state);
            }
            state[node] = 2;
        }

        /// <summary>
        /// The whole conversation as a Mermaid flowchart: paste the text into any Mermaid viewer (mermaid.live, GitHub markdown) to
        /// see every fork. Boxes are lines, diamonds are Branches, dotted arrows are "skipped" or "nothing matched".
        /// </summary>
        public string ToMermaid()
        {
            var ids = new Dictionary<ConversationNode, int>();
            var order = new List<ConversationNode>();
            var pending = new Stack<ConversationNode>();
            pending.Push(Start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || ids.ContainsKey(node)) continue;
                ids[node] = order.Count;
                order.Add(node);

                var branch = node as Branch;
                if (branch != null)
                {
                    for (int i = branch.Cases.Count - 1; i >= 0; i--) pending.Push(branch.Cases[i].Next);
                    continue;
                }
                var line = (Line)node;
                for (int i = line.Choices.Count - 1; i >= 0; i--) pending.Push(line.Choices[i].Next);
                pending.Push(line.Next);
            }

            var sb = new StringBuilder();
            sb.AppendLine("flowchart TD");
            sb.AppendLine("  begin_((\"" + MermaidText(Id.Value) + "\")) --> n" + ids[Start]);
            bool usesEnd = false;

            for (int n = 0; n < order.Count; n++)
            {
                var branch = order[n] as Branch;
                if (branch != null)
                {
                    sb.AppendLine("  n" + n + "{\"branch\"}");
                    bool hasElse = false;
                    for (int i = 0; i < branch.Cases.Count; i++)
                    {
                        var c = branch.Cases[i];
                        if (c.When == null) hasElse = true;
                        Edge(sb, "n" + n, c.When == null ? "else" : c.When.Describe(), c.Next, ids, ref usesEnd, false);
                    }
                    if (!hasElse) Edge(sb, "n" + n, "nothing matched", null, ids, ref usesEnd, true);
                    continue;
                }

                var line = (Line)order[n];
                string who = line.Speaker.Name.Length == 0 ? "" : line.Speaker.Name + ": ";
                string guard = line.ShowIf == null ? "" : "[if " + line.ShowIf.Describe() + "] ";
                sb.AppendLine("  n" + n + "[\"" + MermaidText(guard + who + line.Text) + "\"]");

                if (line.Choices.Count == 0)
                {
                    Edge(sb, "n" + n, null, line.Next, ids, ref usesEnd, false);
                    if (line.ShowIf != null) Edge(sb, "n" + n, "skipped", line.Next, ids, ref usesEnd, true);
                }
                for (int i = 0; i < line.Choices.Count; i++)
                {
                    var ch = line.Choices[i];
                    string label = ch.When == null ? ch.Text : ch.Text + " [if " + ch.When.Describe() + "]";
                    Edge(sb, "n" + n, label, ch.Next, ids, ref usesEnd, false);
                }
            }

            if (usesEnd) sb.AppendLine("  end_((\"end\"))");
            return sb.ToString();
        }

        static void Edge(StringBuilder sb, string from, string label, ConversationNode to, Dictionary<ConversationNode, int> ids, ref bool usesEnd, bool dotted)
        {
            string target;
            if (to == null) { target = "end_"; usesEnd = true; }
            else target = "n" + ids[to];

            string arrow = dotted ? "-.->" : "-->";
            if (string.IsNullOrEmpty(label)) sb.AppendLine("  " + from + " " + arrow + " " + target);
            else sb.AppendLine("  " + from + " " + (dotted ? "-." : "--") + " \"" + MermaidText(label) + "\" " + (dotted ? ".->" : "-->") + " " + target);
        }

        // Mermaid labels sit inside double quotes: swap those out, drop line breaks and keep the text short.
        static string MermaidText(string text)
        {
            if (text == null) return "";
            text = text.Replace("\"", "'").Replace("\r", " ").Replace("\n", " ");
            return text.Length > 60 ? text.Substring(0, 57) + "..." : text;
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
