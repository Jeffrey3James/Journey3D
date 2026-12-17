using System;

namespace StroTheGoat.Vision
{
    /// <summary>How far and how wide something can see. ViewAngle is the full width of the cone in degrees (360 = all around).</summary>
    [Serializable]
    public class VisionProfile
    {
        public float ViewDistance = 10f;
        public float ViewAngle = 90f;
    }
}
