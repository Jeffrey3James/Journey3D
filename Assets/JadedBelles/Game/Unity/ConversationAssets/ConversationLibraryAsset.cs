using System;
using System.Collections.Generic;
using Conversations;
using GameCore;
using UnityEngine;

namespace GameUnity
{
    /// <summary>The list of authored conversations a game registers on its engine. Put one on the EngineBootstrap.</summary>
    [CreateAssetMenu(menuName = "Journey 3D/Conversation/Library", fileName = "ConversationLibrary")]
    public sealed class ConversationLibraryAsset : ScriptableObject
    {
        public List<ConversationAsset> conversations = new List<ConversationAsset>();

        /// <summary>
        /// Registers every conversation. One that fails to build is reported and skipped; the rest still register.
        /// An id that the code already registered is replaced by the asset, so a conversation can move to assets one at a time.
        /// </summary>
        public void RegisterAll(GameEngine engine, IDictionary<Line, AudioClip> voices = null)
        {
            for (int i = 0; i < conversations.Count; i++)
            {
                var asset = conversations[i];
                if (asset == null) { Debug.LogError("[Conversations] '" + name + "' has an empty entry at index " + i + ".", this); continue; }
                try
                {
                    var def = asset.Build(voices);
                    if (engine.ConversationLibrary.ContainsKey(def.Id))
                        Debug.Log("[Conversations] '" + def.Id + "' from asset '" + asset.name + "' replaces the one built in code.", asset);
                    engine.ConversationLibrary[def.Id] = def;
                }
                catch (Exception e) { Debug.LogError("[Conversations] " + e.Message, asset); }
            }
        }
    }
}
