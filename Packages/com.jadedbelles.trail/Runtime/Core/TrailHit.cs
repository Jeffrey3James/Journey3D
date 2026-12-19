namespace JadedBelles.Trail
{
    /// <summary>Where a nose at some position meets the trail's line. Made by TrailPath.TryProject.</summary>
    public readonly struct TrailHit
    {
        /// <summary>The closest spot on the line.</summary>
        public readonly float X, Y, Z;
        /// <summary>How far the nose is from that spot.</summary>
        public readonly float Distance;
        /// <summary>1 where the scent is fresh, fading to 0 where it has gone (interpolated along the line).</summary>
        public readonly float Freshness;
        /// <summary>What the nose smells: freshness, fading to nothing at the edge of the radius. This is the value to sniff and follow uphill.</summary>
        public readonly float Strength;
        /// <summary>Meters along the line from its oldest end to this spot.</summary>
        public readonly float Along;
        /// <summary>The segment this spot is on (it runs from point Segment to Segment + 1) and how far along it, 0..1.</summary>
        public readonly int Segment;
        public readonly float T;

        public TrailHit(float x, float y, float z, float distance, float freshness, float strength, float along, int segment, float t)
        {
            X = x; Y = y; Z = z;
            Distance = distance;
            Freshness = freshness;
            Strength = strength;
            Along = along;
            Segment = segment;
            T = t;
        }
    }
}
