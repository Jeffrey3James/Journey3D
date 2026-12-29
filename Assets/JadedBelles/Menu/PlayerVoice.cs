using GameUnity;
using UnityEngine;

namespace GameMenus
{
    /// <summary>Plays the chosen voice when the player jumps or attacks.</summary>
    public sealed class PlayerVoice : MonoBehaviour
    {
        AudioSource source;
        AudioClip[] clips;
        float next;

        public void Init(PlayerController3D player, CharacterCatalog.Voice voice)
        {
            clips = voice.clips;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.pitch = voice.pitch;
            Settings.AudioChannel.Tag(source, Settings.Channel.Voice);
            player.Core.Jumped += delegate { Play(); };
            player.Core.AttackStarted += delegate { Play(); };
        }

        void Play()
        {
            if (source == null || clips == null || clips.Length == 0 || Time.time < next) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null) return;
            next = Time.time + 0.6f;
            source.PlayOneShot(clip);
        }
    }
}
