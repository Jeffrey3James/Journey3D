using System;

namespace StroTheGoat.Distraction
{
    /// <summary>Emitters call Emit, listeners subscribe to Emitted. Pure C#, so it can be unit tested and used by the engine.</summary>
    public sealed class SoundBus
    {
        public event Action<SoundEvent> Emitted;

        public void Emit(SoundEvent sound)
        {
            Action<SoundEvent> handler = Emitted;
            if (handler != null) handler(sound);
        }
    }
}
