using System.Collections.Generic;
using Conversations;
using UnityEngine;

namespace GameUnity
{
    /// <summary>Plays the voice clip of the line on screen. A new line, or the end of the talk, cuts the old clip.</summary>
    public sealed class ConversationVoicePlayer : MonoBehaviour
    {
        ConversationRunner runner;
        IDictionary<Line, AudioClip> voices;
        AudioSource source;

        public void Init(ConversationRunner conversation, IDictionary<Line, AudioClip> clips)
        {
            runner = conversation;
            voices = clips;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // 2D: same volume wherever the camera is
            runner.NodeShown += OnLine;
            runner.Ended += OnEnded;
        }

        void OnDestroy()
        {
            if (runner == null) return;
            runner.NodeShown -= OnLine;
            runner.Ended -= OnEnded;
        }

        void OnLine(Line line)
        {
            source.Stop();
            AudioClip clip;
            if (!voices.TryGetValue(line, out clip)) return;
            source.clip = clip;
            source.Play();
        }

        void OnEnded(ConversationDef finished)
        {
            // An end effect may already have started the next conversation; don't cut its first line.
            if (!runner.Active) source.Stop();
        }
    }
}
