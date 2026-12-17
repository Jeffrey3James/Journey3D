using UnityEngine;

namespace StroTheGoat.Distraction
{
    /// <summary>The one shared sound bus for the scene. Items emit here, hosts (BrainHost) listen here.</summary>
    public static class DistractionSounds
    {
        public static SoundBus Bus { get; private set; } = new SoundBus();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Bus = new SoundBus(); }

        /// <summary>Plays the item's clip (if it has one) and tells everything in earshot.</summary>
        public static void Emit(Vector3 position, DistractionData data)
        {
            if (data == null) return;
            if (data.Sound != null) AudioSource.PlayClipAtPoint(data.Sound, position);
            Bus.Emit(new SoundEvent(position.x, position.y, position.z, data.Radius, data.Loudness));
        }
    }
}
