namespace StroTheGoat.Distraction
{
    /// <summary>A noise somewhere in the world: where, how far it carries (Radius) and how loud it is (Loudness, 0..1).</summary>
    public readonly struct SoundEvent
    {
        public readonly float X, Y, Z;
        public readonly float Radius;
        public readonly float Loudness;

        public SoundEvent(float x, float y, float z, float radius, float loudness)
        {
            X = x; Y = y; Z = z;
            Radius = radius;
            Loudness = loudness;
        }
    }
}
