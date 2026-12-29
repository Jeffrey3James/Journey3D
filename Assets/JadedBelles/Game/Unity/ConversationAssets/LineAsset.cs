using System;
using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    [Serializable]
    public sealed class ChoiceData
    {
        public string text;
        public ConversationNodeAsset next;            // empty ends the conversation when picked
        [Tooltip("Optional. The option is hidden unless this holds.")]
        public ConditionSpec showIf = new ConditionSpec();
        public List<EffectSpec> effects = new List<EffectSpec>();
    }

    /// <summary>Someone speaks. Continue with Next, or offer Choices; a line with neither ends the conversation.</summary>
    [CreateAssetMenu(menuName = "Journey 3D/Conversation/Line", fileName = "Line")]
    public sealed class LineAsset : ConversationNodeAsset
    {
        [Tooltip("Empty = narrator (no name shown).")]
        public SpeakerAsset speaker;

        [TextArea(2, 6)] public string text;

        [Tooltip("Optional. Voice clip played while this line is on screen.")]
        public AudioClip voice;

        [Tooltip("Where the conversation goes after this line. Leave empty if the line has Choices, or to end the conversation.")]
        public ConversationNodeAsset next;

        [Tooltip("Optional. When it doesn't hold the line is skipped (its effects too) and the talk carries on at Next. Not allowed on a line with Choices.")]
        public ConditionSpec showIf = new ConditionSpec();

        [Tooltip("Fire when this line is shown.")]
        public List<EffectSpec> onEnter = new List<EffectSpec>();

        public List<ChoiceData> choices = new List<ChoiceData>();

        internal override IEnumerable<ConversationNodeAsset> Targets()
        {
            yield return next;
            if (choices != null)
                for (int i = 0; i < choices.Count; i++) yield return choices[i].next;
        }

        internal override ConversationNode Create()
        {
            var line = new Line(speaker != null ? speaker.ToSpeaker() : Speaker.Narrator, text);
            if (!showIf.IsEmpty) line.OnlyIf(showIf.Build());
            line.Enter(EffectSpec.BuildAll(onEnter));
            return line;
        }

        internal override void Wire(ConversationNode node, Func<ConversationNodeAsset, ConversationNode> resolve)
        {
            var line = (Line)node;
            if (next != null) line.GoTo(resolve(next));
            if (choices == null) return;
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                var effects = EffectSpec.BuildAll(c.effects);
                if (c.showIf.IsEmpty) line.Option(c.text, resolve(c.next), effects);
                else line.OptionIf(c.showIf.Build(), c.text, resolve(c.next), effects);
            }
        }
    }
}
