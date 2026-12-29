using UnityEngine;

namespace Settings
{
    public enum Channel { Music, Effects, Voice }

    /// <summary>
    /// Scales one AudioSource by its channel's volume. Sources without one get it automatically
    /// (looping = Music, otherwise Effects); add it yourself to say otherwise.
    /// </summary>
    public sealed class AudioChannel : MonoBehaviour
    {
        public Channel channel = Channel.Effects;
        public AudioSource source;
        float baseVolume = -1f, applied;

        public static void Tag(AudioSource source, Channel channel)
        {
            if (source == null) return;
            foreach (var c in source.GetComponents<AudioChannel>())
                if (c.source == source) { c.channel = channel; return; }
            var added = source.gameObject.AddComponent<AudioChannel>();
            added.source = source;
            added.channel = channel;
        }

        void LateUpdate()
        {
            if (source == null) return;
            // If something else set the volume (a fade, a script), that becomes the new full volume.
            if (baseVolume < 0f || !Mathf.Approximately(source.volume, applied)) baseVolume = source.volume;
            var d = GameSettings.Data;
            float scale = channel == Channel.Music ? d.music : channel == Channel.Voice ? d.voice : d.effects;
            applied = baseVolume * scale;
            source.volume = applied;
            applied = source.volume;   // Unity clamps to 0..1, so remember what the source really holds
        }
    }
}
