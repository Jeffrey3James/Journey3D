using System.Collections.Generic;

namespace Cutscenes.Core
{
    public readonly struct CutsceneIssue
    {
        public int LineIndex { get; }   // -1 means the whole cutscene
        public string Message { get; }

        public CutsceneIssue(int lineIndex, string message)
        {
            LineIndex = lineIndex;
            Message = message;
        }

        public override string ToString() =>
            LineIndex < 0 ? Message : $"Line {LineIndex + 1}: {Message}";
    }

    /// <summary>Authoring warnings. Missing audio is deliberately not one: audio is optional.</summary>
    public static class CutsceneValidator
    {
        public static List<CutsceneIssue> Validate(CutsceneScript script)
        {
            var issues = new List<CutsceneIssue>();
            if (script == null || script.Lines.Count == 0)
            {
                issues.Add(new CutsceneIssue(-1, "No lines, so this cutscene will not play."));
                return issues;
            }

            for (int i = 0; i < script.Lines.Count; i++)
            {
                var line = script.Lines[i];
                if (string.IsNullOrWhiteSpace(line.Text))
                    issues.Add(new CutsceneIssue(i, "Text is empty."));

                if (line.Speaker == Speaker.None) continue;

                if (string.IsNullOrEmpty(script.GetSpeakerName(line)))
                    issues.Add(new CutsceneIssue(i, $"{line.Speaker} speaker has no name."));
                if (string.IsNullOrEmpty(script.GetPortraitKey(line.Speaker, i)))
                    issues.Add(new CutsceneIssue(i, $"{line.Speaker} speaker has no portrait."));
            }
            return issues;
        }
    }
}
