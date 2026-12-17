using StroTheGoat.Senses;
using UnityEngine;

namespace StroTheGoat.Distraction
{
    /// <summary>
    /// The ears. Put it on anything that should hear (guards, enemies), next to its BrainHost. Listens to the shared sound bus and
    /// reports a Sound stimulus for every noise it can hear. Loudness fades with distance, so the threshold also sets how far it hears.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class HearingSensor : SensorBase
    {
        [Tooltip("Quietest noise it notices, 0..1.")]
        [SerializeField, Range(0f, 1f)] float hearingThreshold = 0.1f;

        public override StimulusKind Kind => StimulusKind.Sound;

        void OnEnable() { DistractionSounds.Bus.Emitted += OnSound; }
        void OnDisable() { DistractionSounds.Bus.Emitted -= OnSound; }

        void OnSound(SoundEvent sound)
        {
            Vector3 me = transform.position;
            float perceived;
            if (!Hearing.TryHear(sound, me.x, me.y, me.z, hearingThreshold, out perceived)) return;
            Emit(new Stimulus(StimulusKind.Sound, sound.X, sound.Y, sound.Z, perceived));
        }
    }
}
