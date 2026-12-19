using Conversations;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Who is talking. One asset per character, shared by every line, so a name can't drift between lines
    /// and a portrait or color can be added here later. Leave a line's speaker empty for the narrator.
    /// </summary>
    [CreateAssetMenu(menuName = "Journey 3D/Conversation/Speaker", fileName = "Speaker")]
    public sealed class SpeakerAsset : ScriptableObject
    {
        public string displayName;

        [System.NonSerialized] Speaker cached;

        public Speaker ToSpeaker()
        {
            if (cached == null || cached.Name != displayName) cached = new Speaker(displayName);   // throws on an empty name
            return cached;
        }
    }
}
