using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// One sound effect as the Inspector shows it: a few clips (one is picked at random, so repeats don't sound identical),
    /// a volume, and a pitch range that is varied a little each time.
    /// </summary>
    [System.Serializable]
    public sealed class CueSound
    {
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Pitch is picked between these two each time. 1 and 1 = never varied.")]
        public Vector2 pitch = new Vector2(0.95f, 1.05f);

        public bool HasClip { get { return clips != null && clips.Length > 0; } }
    }

    /// <summary>Plays CueSounds through an AudioSource that the component creates for itself.</summary>
    public static class CueAudio
    {
        public static AudioSource CreateSource(GameObject host, float spatialBlend, float minDistance, float maxDistance)
        {
            var source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = spatialBlend;   // 1 = heard from where the object is, 0 = same everywhere
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            return source;
        }

        public static void Play(AudioSource source, CueSound sound)
        {
            if (source == null || sound == null || !sound.HasClip) return;
            var clip = sound.clips[Random.Range(0, sound.clips.Length)];
            if (clip == null) return;
            source.pitch = Random.Range(Mathf.Min(sound.pitch.x, sound.pitch.y), Mathf.Max(sound.pitch.x, sound.pitch.y));
            source.PlayOneShot(clip, sound.volume);
        }
    }
}
