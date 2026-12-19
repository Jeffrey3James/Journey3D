namespace JadedBelles.Trail
{
    /// <summary>One spot on a trail and the time it was left.</summary>
    public readonly struct TrailPoint
    {
        public readonly float X, Y, Z;
        public readonly float Time;

        public TrailPoint(float x, float y, float z, float time)
        {
            X = x; Y = y; Z = z;
            Time = time;
        }
    }
}
