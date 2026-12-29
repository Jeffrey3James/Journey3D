using System;
using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    /// <summary>Turns a ConversationAsset graph into a pure C# ConversationDef. Errors name the asset and node that caused them.</summary>
    public static class ConversationAssetBuilder
    {
        public static ConversationDef Build(ConversationAsset asset, IDictionary<Line, AudioClip> voices = null)
        {
            if (asset == null) throw new ArgumentNullException("asset");
            string who = "Conversation asset '" + asset.name + "'";
            if (string.IsNullOrEmpty(asset.conversationId)) throw new InvalidOperationException(who + " has no Conversation Id.");
            if (asset.start == null) throw new InvalidOperationException(who + " has no Start node.");

            // Pass 1: find every reachable node and make its pure C# twin (no links yet, so loops and shared nodes just work).
            var built = new Dictionary<ConversationNodeAsset, ConversationNode>();
            var order = new List<ConversationNodeAsset>();
            var pending = new Stack<ConversationNodeAsset>();
            pending.Push(asset.start);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node == null || built.ContainsKey(node)) continue;
                built[node] = Run(who, node, delegate { return node.Create(); });
                order.Add(node);
                foreach (var target in node.Targets()) pending.Push(target);
            }

            // Pass 2: link them. An empty reference resolves to null, which the model reads as "end".
            Func<ConversationNodeAsset, ConversationNode> resolve = delegate (ConversationNodeAsset n) { return n == null ? null : built[n]; };
            for (int i = 0; i < order.Count; i++)
            {
                var node = order[i];
                Run<object>(who, node, delegate { node.Wire(built[node], resolve); return null; });

                // Audio stays on the Unity side: the pure C# Line is only the key.
                var lineAsset = node as LineAsset;
                if (voices != null && lineAsset != null && lineAsset.voice != null)
                    voices[(Line)built[node]] = lineAsset.voice;
            }

            ConversationDef def;
            try
            {
                def = new ConversationDef(new ConversationId(asset.conversationId), built[asset.start]);   // walks the graph: bad loops etc. throw here
                def.Then(EffectSpec.BuildAll(asset.onEnd));
            }
            catch (Exception e) { throw new InvalidOperationException(who + ": " + e.Message, e); }
            return def;
        }

        static T Run<T>(string who, ConversationNodeAsset node, Func<T> work)
        {
            try { return work(); }
            catch (Exception e) { throw new InvalidOperationException(who + ", node '" + node.name + "': " + e.Message, e); }
        }
    }
}
