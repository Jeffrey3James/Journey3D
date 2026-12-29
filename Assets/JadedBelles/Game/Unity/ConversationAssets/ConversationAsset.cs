using System;
using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// An authored conversation: an id, the node it starts at, and effects that fire when it ends.
    /// The engine never sees this class. Build() turns it into the same pure C# ConversationDef the code-built
    /// conversations use, so validation, the runner and the engine are unchanged.
    /// </summary>
    [CreateAssetMenu(menuName = "Journey 3D/Conversation/Conversation", fileName = "Conversation")]
    public sealed class ConversationAsset : ScriptableObject
    {
        [Tooltip("What TalkAuthoring.conversation (or an interruption) refers to, e.g. \"abraham_1\". Never rename a shipped id.")]
        public string conversationId;

        public ConversationNodeAsset start;

        [Tooltip("Fire when the whole conversation ends, however it ends.")]
        public List<EffectSpec> onEnd = new List<EffectSpec>();

        public ConversationId Id { get { return new ConversationId(conversationId); } }

        /// <param name="voices">Optional. Filled with the voice clip of every line that has one.</param>
        public ConversationDef Build(IDictionary<Line, AudioClip> voices = null) { return ConversationAssetBuilder.Build(this, voices); }

        [ContextMenu("Check conversation")]
        void Check()
        {
            try
            {
                var def = Build();
                Debug.Log("Conversation '" + conversationId + "' is valid.", this);
            }
            catch (Exception e) { Debug.LogError(e.Message, this); }
        }

        [ContextMenu("Copy flowchart (Mermaid) to clipboard")]
        void CopyMermaid()
        {
            try
            {
                GUIUtility.systemCopyBuffer = Build().ToMermaid();
                Debug.Log("Flowchart for '" + conversationId + "' copied. Paste it into mermaid.live or a GitHub markdown block.", this);
            }
            catch (Exception e) { Debug.LogError(e.Message, this); }
        }
    }
}
