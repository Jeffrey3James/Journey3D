using System.Text;

namespace JadedBelles.Trail
{
    /// <summary>Same style as the other self-tests: call Run() and read the report. Ends with "ALL PASSED".</summary>
    public static class TrailSelfTest
    {
        static bool Near(float a, float b) { return System.Math.Abs(a - b) < 0.001f; }

        public static string Run()
        {
            var log = new StringBuilder("trail\n");
            int failures = 0;
            System.Action<bool, string> check = delegate (bool ok, string what)
            {
                if (!ok) failures++;
                log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
            };

            // spacing
            var t = new TrailPath(8, 10f, 0.5f);
            t.Record(0f, 0f, 0f, 0f);
            t.Record(0.2f, 0f, 0f, 0.1f);
            check(t.Count == 1, "a point too close to the last one is skipped");
            t.Record(1f, 0f, 0f, 0.2f);
            check(t.Count == 2, "a point far enough away is recorded");

            // full: oldest drops
            var r = new TrailPath(4, 100f, 0.5f);
            for (int i = 0; i < 6; i++) r.Record(i, 0f, 0f, i);
            check(r.Count == 4 && r[0].X == 2f && r[3].X == 5f, "when full the oldest points drop and order is kept");

            // decay
            var d = new TrailPath(8, 10f, 0.5f);
            d.Record(0f, 0f, 0f, 0f);
            d.Record(1f, 0f, 0f, 5f);
            d.Record(2f, 0f, 0f, 12f);
            check(Near(d.Strength(1, 10f), 0.5f), "strength fades linearly with age");
            d.Prune(12f);
            check(d.Count == 2 && d[0].X == 1f, "points older than the lifetime are pruned");

            // by points
            var n = new TrailPath(16, 100f, 0.5f);
            for (int i = 0; i < 6; i++) n.Record(i, 0f, 0f, 0f);
            int idx;
            check(n.TryFindNearest(3.2f, 0.5f, 0f, 2f, 0f, out idx) && idx == 3, "finds the nearest point in reach");
            check(!n.TryFindNearest(3f, 9f, 0f, 2f, 0f, out idx), "nothing in reach means the trail is lost");
            var old = new TrailPath(16, 10f, 0.5f);
            old.Record(0f, 0f, 0f, 0f);
            check(!old.TryFindNearest(0f, 0f, 0f, 2f, 11f, out idx), "a point that has fully faded cannot be found");
            TrailPoint next;
            check(n.TryFollow(1f, 0f, 0f, 1f, 2, 0f, out next) && next.X == 3f, "following by points moves on toward the newest point");
            check(n.TryFollow(5f, 0f, 0f, 1f, 2, 0f, out next) && next.X == 5f, "at the end of the trail it returns the newest point");

            // by line: a long straight run with only its two ends recorded
            var line = new TrailPath(8, 100f, 0.5f);
            line.Record(0f, 0f, 0f, 0f);
            line.Record(4f, 0f, 0f, 1f);
            TrailHit hit;
            check(line.TryProject(2f, 1f, 0f, 3f, 1f, out hit) && Near(hit.X, 2f) && Near(hit.Distance, 1f) && Near(hit.Along, 2f),
                "the closest spot is on the line between the points, not on a point");
            check(line.TryProject(6f, 0f, 0f, 3f, 1f, out hit) && Near(hit.X, 4f) && Near(hit.Along, 4f), "past the end it stops at the newest point");
            check(!line.TryProject(2f, 5f, 0f, 3f, 1f, out hit), "out of reach of the line, nothing is smelled");
            check(line.Sniff(2f, 5f, 0f, 3f, 1f) == 0f, "so sniffing there gives 0");

            // scent strength: fresher toward the newest end, weaker away from the line
            var fade = new TrailPath(8, 20f, 0.5f);
            fade.Record(0f, 0f, 0f, 0f);
            fade.Record(4f, 0f, 0f, 10f);
            check(fade.TryProject(2f, 0f, 0f, 3f, 10f, out hit) && Near(hit.Freshness, 0.75f) && Near(hit.Strength, 0.75f), "halfway along, freshness is halfway between the ends");
            check(Near(fade.Sniff(2f, 1f, 0f, 3f, 10f), 0.5f), "one meter off the line the scent is weaker");
            check(fade.Sniff(4f, 0f, 0f, 3f, 10f) > fade.Sniff(0f, 0f, 0f, 3f, 10f), "the newer end smells stronger than the older end");

            var gone = new TrailPath(8, 10f, 0.5f);
            gone.Record(0f, 0f, 0f, 0f);
            gone.Record(4f, 0f, 0f, 1f);
            check(!gone.TryProject(2f, 0f, 0f, 3f, 20f, out hit), "a line that has fully faded cannot be smelled");

            // following the line, around a corner
            var bend = new TrailPath(8, 100f, 0.5f);
            bend.Record(0f, 0f, 0f, 0f);
            bend.Record(4f, 0f, 0f, 1f);
            bend.Record(4f, 0f, 3f, 2f);
            check(Near(bend.Length(), 7f), "the line has the length of its segments");
            bend.TryProject(1f, 0f, 0f, 1f, 2f, out hit);
            TrailPoint ahead = bend.PointAhead(hit, 5f);
            check(Near(ahead.X, 4f) && Near(ahead.Z, 2f), "five meters ahead follows the line around the corner");
            ahead = bend.PointAhead(hit, 100f);
            check(Near(ahead.X, 4f) && Near(ahead.Z, 3f), "ahead past the end stops at the newest point");
            check(Near(bend.DistanceToEnd(hit), 6f), "it knows how much line is left");

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }
    }
}
