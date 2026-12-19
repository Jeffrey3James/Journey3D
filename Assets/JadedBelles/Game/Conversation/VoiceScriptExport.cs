using System;
using System.Collections.Generic;
using System.Text;

namespace Conversations
{
    /// <summary>
    /// Turns conversations into a recording sheet for voice actors: one CSV row per spoken line, in reading order.
    /// Pure C#: hand it conversations, get text back. The editor menu only decides where the file is saved.
    ///
    /// LineId is "{conversationId}_{001, 002, ...}" in reading order (follow Next first, then each option in order).
    /// Note: inserting a line in the middle renumbers the lines after it, so export again and re-check recorded files before
    /// you rename audio. (Stable per-line ids would fix that; see the PR description.)
    /// </summary>
    public static class VoiceScriptExport
    {
        public static readonly string[] Columns =
        {
            "LineId", "Character", "Dialogue", "Conversation", "Reply To", "Only If", "Direction", "Notes", "Status"
        };

        /// <summary>All the given conversations as one CSV (sorted by conversation id so the file is stable between exports).</summary>
        public static string ToCsv(IEnumerable<ConversationDef> conversations)
        {
            if (conversations == null) throw new ArgumentNullException("conversations");

            var sorted = new List<ConversationDef>(conversations);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Id.Value, b.Id.Value));

            var sb = new StringBuilder();
            WriteRow(sb, Columns);
            for (int i = 0; i < sorted.Count; i++) AppendConversation(sb, sorted[i]);
            return sb.ToString();
        }

        static void AppendConversation(StringBuilder sb, ConversationDef def)
        {
            // 1. Number every line in reading order. Branches show nothing, so they get no row.
            var ids = new Dictionary<Line, string>();
            var order = new List<Line>();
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
                    for (int i = branch.Cases.Count - 1; i >= 0; i--) pending.Push(branch.Cases[i].Next);
                    continue;
                }

                var line = (Line)node;
                ids[line] = def.Id.Value + "_" + (order.Count + 1).ToString("000");
                order.Add(line);
                for (int i = line.Choices.Count - 1; i >= 0; i--) pending.Push(line.Choices[i].Next);
                pending.Push(line.Next);   // pushed last, so it is read first
            }

            // 2. Work out what each line is a reply to (the previous line, or the option the player picked).
            var replyTo = new Dictionary<Line, List<string>>();
            Incoming(def.Start, "conversation start", replyTo, new HashSet<Branch>());
            for (int n = 0; n < order.Count; n++)
            {
                var line = order[n];
                Incoming(line.Next, "after " + ids[line], replyTo, new HashSet<Branch>());
                for (int c = 0; c < line.Choices.Count; c++)
                {
                    var choice = line.Choices[c];
                    string how = "after " + ids[line] + ", player picks \"" + choice.Text + "\"";
                    if (choice.When != null) how += " [if " + choice.When.Describe() + "]";
                    Incoming(choice.Next, how, replyTo, new HashSet<Branch>());
                }
            }

            // 3. One row per line.
            for (int n = 0; n < order.Count; n++)
            {
                var line = order[n];
                List<string> from;
                replyTo.TryGetValue(line, out from);

                var notes = new List<string>();
                if (line.Speaker.Name.Length == 0) notes.Add("No speaker: narration or scene-setting text");
                if (line.Text.IndexOf('{') >= 0) notes.Add("Text contains { }: may be filled in by the game");
                if (line.Choices.Count > 0) notes.Add("Player chooses next: " + line.Choices.Count + " option(s)");

                WriteRow(sb, new[]
                {
                    ids[line],
                    line.Speaker.Name.Length == 0 ? "(Narrator)" : line.Speaker.Name,
                    line.Text,
                    def.Id.Value,
                    from == null ? "" : string.Join(" | ", from.ToArray()),
                    line.ShowIf == null ? "" : line.ShowIf.Describe(),
                    "",                                   // Direction: for you to fill in
                    string.Join("; ", notes.ToArray()),
                    "To record"
                });
            }
        }

        // Records "how we get to this line". A Branch is looked through: each of its cases adds its condition to the description.
        static void Incoming(ConversationNode target, string how, Dictionary<Line, List<string>> into, HashSet<Branch> path)
        {
            if (target == null) return;

            var branch = target as Branch;
            if (branch != null)
            {
                if (!path.Add(branch)) return;
                for (int i = 0; i < branch.Cases.Count; i++)
                {
                    var c = branch.Cases[i];
                    Incoming(c.Next, how + (c.When == null ? ", otherwise" : ", if " + c.When.Describe()), into, path);
                }
                path.Remove(branch);
                return;
            }

            var line = (Line)target;
            List<string> list;
            if (!into.TryGetValue(line, out list)) { list = new List<string>(); into[line] = list; }
            if (!list.Contains(how)) list.Add(how);
        }

        static void WriteRow(StringBuilder sb, string[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(Escape(cells[i]));
            }
            sb.Append("\r\n");
        }

        static string Escape(string cell)
        {
            if (string.IsNullOrEmpty(cell)) return "";
            bool needsQuotes = cell.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            return needsQuotes ? "\"" + cell.Replace("\"", "\"\"") + "\"" : cell;
        }
    }
}
