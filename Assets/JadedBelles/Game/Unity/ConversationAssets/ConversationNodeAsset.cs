using System;
using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// One step of an authored conversation. Nodes point at each other with ordinary Inspector references, so there are
    /// no id strings to mistype. A reference left empty means "the conversation ends here", exactly like null in the C# model.
    /// </summary>
    public abstract class ConversationNodeAsset : ScriptableObject
    {
        /// <summary>Every node this one can lead to (nulls included are skipped by the builder).</summary>
        internal abstract IEnumerable<ConversationNodeAsset> Targets();

        /// <summary>Pass 1: make the pure C# node, with no links yet (so loops and shared nodes are fine).</summary>
        internal abstract ConversationNode Create();

        /// <summary>Pass 2: link it to the other nodes. resolve(null) returns null.</summary>
        internal abstract void Wire(ConversationNode node, Func<ConversationNodeAsset, ConversationNode> resolve);
    }
}
