using Cutscenes.Core;
using UnityEngine;

namespace Cutscenes.Runtime
{
    /// <summary>Plays cutscene audio. Missing sources are created; missing clips are silent.</summary>
    public sealed class UnityCutsceneAudio : MonoBehaviour, ICutsceneAudio
    {
        [Tooltip("Optional. Created automatically if empty.")]
        [SerializeField] private AudioSource voiceSource;
        [Tooltip("Optional. Created automatically if empty. Must differ from the voice source.")]
        [SerializeField] private AudioSource musicSource;

        private CutsceneContent _content;

        public void SetContent(CutsceneContent content) => _content = content;

        public void PlayMusic(string key) { Play(ref musicSource, key, true); Settings.AudioChannel.Tag(musicSource, Settings.Channel.Music); }
        public void PlayVoice(string key) { Play(ref voiceSource, key, false); Settings.AudioChannel.Tag(voiceSource, Settings.Channel.Voice); }
        public void StopMusic() => Stop(musicSource);
        public void StopVoice() => Stop(voiceSource);

        private void Play(ref AudioSource source, string key, bool loop)
        {
            Stop(source);

            var clip = _content?.GetClip(key);
            if (clip == null) return;

            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }

            if (!source.isActiveAndEnabled) return; // Unity logs a warning if we try

            source.clip = clip;
            source.loop = loop;
            source.Play();
        }

        private static void Stop(AudioSource source)
        {
            if (source != null) source.Stop();
        }
    }
}
