using System;
using System.Collections.Generic;

namespace Cutscenes.Core
{
    public enum Speaker
    {
        None = 0,   // narrator: both portraits dimmed
        Left = 1,
        Right = 2
    }

    public sealed class CutsceneCharacter
    {
        public string Name { get; }
        public string PortraitKey { get; }

        public CutsceneCharacter(string name = null, string portraitKey = null)
        {
            Name = name ?? string.Empty;
            PortraitKey = portraitKey;
        }
    }

    public sealed class CutsceneLine
    {
        public Speaker Speaker { get; }
        public string Text { get; }
        public string NameOverride { get; }
        public string PortraitKey { get; }  // optional expression for the speaker
        public string VoiceKey { get; }     // optional

        public CutsceneLine(Speaker speaker, string text, string nameOverride = null,
                            string portraitKey = null, string voiceKey = null)
        {
            Speaker = speaker;
            Text = text ?? string.Empty;
            NameOverride = nameOverride;
            PortraitKey = portraitKey;
            VoiceKey = voiceKey;
        }
    }

    /// <summary>Immutable description of one cutscene. Assets are referred to by string key.</summary>
    public sealed class CutsceneScript
    {
        public CutsceneCharacter Left { get; }
        public CutsceneCharacter Right { get; }
        public string MusicKey { get; }
        public IReadOnlyList<CutsceneLine> Lines { get; }

        public CutsceneScript(CutsceneCharacter left, CutsceneCharacter right,
                              IEnumerable<CutsceneLine> lines, string musicKey = null)
        {
            Left = left ?? new CutsceneCharacter();
            Right = right ?? new CutsceneCharacter();
            MusicKey = musicKey;

            var copy = new List<CutsceneLine>();
            if (lines != null)
                foreach (var line in lines)
                    if (line != null) copy.Add(line);
            Lines = copy.AsReadOnly();
        }

        public CutsceneCharacter GetCharacter(Speaker side)
        {
            switch (side)
            {
                case Speaker.Left: return Left;
                case Speaker.Right: return Right;
                default: return null;
            }
        }

        public string GetSpeakerName(CutsceneLine line)
        {
            if (line == null) return string.Empty;
            if (!string.IsNullOrEmpty(line.NameOverride)) return line.NameOverride;
            return GetCharacter(line.Speaker)?.Name ?? string.Empty;
        }

        /// <summary>
        /// Portrait a side should show on a given line. An expression sticks until that
        /// side speaks again. A line with no override goes back to the default portrait.
        /// </summary>
        public string GetPortraitKey(Speaker side, int lineIndex)
        {
            var character = GetCharacter(side);
            if (character == null) return null;

            for (int i = Math.Min(lineIndex, Lines.Count - 1); i >= 0; i--)
            {
                if (Lines[i].Speaker != side) continue;
                return string.IsNullOrEmpty(Lines[i].PortraitKey)
                    ? character.PortraitKey
                    : Lines[i].PortraitKey;
            }
            return character.PortraitKey;
        }
    }
}
