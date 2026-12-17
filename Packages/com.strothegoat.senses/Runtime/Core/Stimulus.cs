namespace StroTheGoat.Senses
{
    /// <summary>
    /// One thing a sense noticed: what kind, where in the world, how strongly (0..1), and what it was (SourceId, 0 = unspecified;
    /// reserved for senses that notice specific objects, like a door that was left open).
    /// </summary>
    public readonly struct Stimulus
    {
        public readonly StimulusKind Kind;
        public readonly float X, Y, Z;
        public readonly float Intensity;
        public readonly int SourceId;

        public Stimulus(StimulusKind kind, float x, float y, float z, float intensity, int sourceId = 0)
        {
            Kind = kind;
            X = x; Y = y; Z = z;
            Intensity = intensity;
            SourceId = sourceId;
        }
    }
}
