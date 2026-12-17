using System.Text;
using StroTheGoat.Senses;

namespace StroTheGoat.Vision
{
    /// <summary>Same style as the other self-tests: call Run() and read the report. Ends with "ALL PASSED".</summary>
    public static class VisionSelfTest
    {
        sealed class Wall : ILineOfSight
        {
            public bool Up;
            public bool IsBlocked(float a, float b, float c, float d, float e, float f) { return Up; }
        }

        public static string Run()
        {
            var log = new StringBuilder("vision\n");
            int failures = 0;
            System.Action<bool, string> check = delegate (bool ok, string what)
            {
                if (!ok) failures++;
                log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
            };

            var p = new VisionProfile { ViewDistance = 10f, ViewAngle = 90f };
            var wall = new Wall();

            // looking down +Z from the origin
            check(Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 0, 0, 5), "straight ahead and close: seen");
            check(!Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 0, 0, 11), "too far: not seen");
            check(!Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 0, 0, -5), "directly behind: not seen");
            check(Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 4, 0, 5), "inside the cone edge (39 degrees off): seen");
            check(!Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 5, 0, 4), "outside the cone edge (51 degrees off): not seen");
            wall.Up = true;
            check(!Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 0, 0, 5), "a wall in the way: not seen");
            wall.Up = false;
            check(Sight.Sees(new VisionProfile { ViewDistance = 10f, ViewAngle = 360f }, null, 0, 0, 0, 0, 0, 1, 0, 0, -5), "360 degrees sees behind it, and null line of sight means nothing blocks");
            check(Sight.Sees(p, wall, 0, 0, 0, 0, 0, 1, 0, 0, 0), "standing on the target: seen");

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }
    }
}
