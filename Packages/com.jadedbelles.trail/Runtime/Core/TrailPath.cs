using System;

namespace JadedBelles.Trail
{
    /// <summary>
    /// A path of points that fades. Point 0 is the oldest, Count-1 the newest (where whatever left it went last).
    /// A point is dropped when the path is full or when it outlives Lifetime. The clock is passed in, so it is deterministic and testable.
    /// Two ways to follow it: by points (TryFindNearest, TryFollow) or along the line between them (TryProject, PointAhead, Sniff),
    /// which is smoother and does not depend on Spacing.
    /// </summary>
    public sealed class TrailPath
    {
        readonly float[] xs, ys, zs, times;
        int head, count;

        public int Capacity { get; private set; }
        /// <summary>Seconds a point lasts. Its strength fades linearly from 1 to 0 over this time.</summary>
        public float Lifetime { get; private set; }
        /// <summary>Least distance between two recorded points (0 = record every time).</summary>
        public float Spacing { get; private set; }

        public int Count { get { return count; } }

        public TrailPath(int capacity = 128, float lifetime = 20f, float spacing = 0.5f)
        {
            if (capacity < 2) capacity = 2;
            Capacity = capacity;
            Lifetime = lifetime;
            Spacing = spacing;
            xs = new float[capacity]; ys = new float[capacity]; zs = new float[capacity]; times = new float[capacity];
        }

        int Slot(int i) { return (head + i) % Capacity; }

        public TrailPoint this[int i]
        {
            get
            {
                if (i < 0 || i >= count) throw new ArgumentOutOfRangeException("i");
                int s = Slot(i);
                return new TrailPoint(xs[s], ys[s], zs[s], times[s]);
            }
        }

        // ------------------------------------------------------------------ recording

        /// <summary>Leave a point here. Ignored if it is closer than Spacing to the newest point.</summary>
        public void Record(float x, float y, float z, float now)
        {
            if (count > 0 && Spacing > 0f)
            {
                int last = Slot(count - 1);
                float dx = x - xs[last], dy = y - ys[last], dz = z - zs[last];
                if (dx * dx + dy * dy + dz * dz < Spacing * Spacing) return;
            }
            if (count == Capacity) { head = (head + 1) % Capacity; count--; }     // full: the oldest goes
            int s = Slot(count);
            xs[s] = x; ys[s] = y; zs[s] = z; times[s] = now;
            count++;
        }

        /// <summary>Drop points that have outlived Lifetime.</summary>
        public void Prune(float now)
        {
            if (Lifetime <= 0f) return;
            while (count > 0 && now - times[head] > Lifetime) { head = (head + 1) % Capacity; count--; }
        }

        public void Clear() { head = 0; count = 0; }

        // ------------------------------------------------------------------ strength

        float FreshnessAt(float time, float now)
        {
            if (Lifetime <= 0f) return 1f;
            float s = 1f - (now - time) / Lifetime;
            return s < 0f ? 0f : (s > 1f ? 1f : s);
        }

        /// <summary>1 for a fresh point, fading to 0 as it reaches Lifetime.</summary>
        public float Strength(int i, float now) { return FreshnessAt(this[i].Time, now); }

        // ------------------------------------------------------------------ following by points

        /// <summary>The closest point that is still alive and within radius.</summary>
        public bool TryFindNearest(float x, float y, float z, float radius, float now, out int index)
        {
            index = -1;
            float best = radius * radius;
            for (int i = 0; i < count; i++)
            {
                if (Strength(i, now) <= 0f) continue;
                int s = Slot(i);
                float dx = x - xs[s], dy = y - ys[s], dz = z - zs[s];
                float d = dx * dx + dy * dy + dz * dz;
                if (d <= best) { best = d; index = i; }
            }
            return index >= 0;
        }

        /// <summary>
        /// The nearest live point within radius, and the point lookahead steps further along toward the newest.
        /// At the end of the trail that is the newest point itself. False when there is no live point in reach.
        /// </summary>
        public bool TryFollow(float x, float y, float z, float radius, int lookahead, float now, out TrailPoint next)
        {
            next = default(TrailPoint);
            int i;
            if (!TryFindNearest(x, y, z, radius, now, out i)) return false;
            int target = i + (lookahead < 1 ? 1 : lookahead);
            if (target > count - 1) target = count - 1;
            next = this[target];
            return true;
        }

        // ------------------------------------------------------------------ following the line

        /// <summary>Total length of the line, oldest point to newest.</summary>
        public float Length()
        {
            float total = 0f;
            for (int i = 0; i + 1 < count; i++) total += SegmentLength(Slot(i), Slot(i + 1));
            return total;
        }

        float SegmentLength(int a, int b)
        {
            float dx = xs[b] - xs[a], dy = ys[b] - ys[a], dz = zs[b] - zs[a];
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>
        /// The closest spot on the line (not just the closest point) that is still alive and within radius.
        /// Strength on the hit is what a nose there smells: freshness, fading to nothing at the edge of the radius.
        /// </summary>
        public bool TryProject(float x, float y, float z, float radius, float now, out TrailHit hit)
        {
            hit = default(TrailHit);
            if (count == 0 || radius <= 0f) return false;

            bool found = false;
            float bestDist = float.MaxValue, along = 0f;
            int segments = count == 1 ? 1 : count - 1;       // a single point counts as a line of no length

            for (int i = 0; i < segments; i++)
            {
                int a = Slot(i);
                int b = count == 1 ? a : Slot(i + 1);
                float abx = xs[b] - xs[a], aby = ys[b] - ys[a], abz = zs[b] - zs[a];
                float len2 = abx * abx + aby * aby + abz * abz;
                float len = (float)Math.Sqrt(len2);

                float t = 0f;
                if (len2 > 0f)
                {
                    t = ((x - xs[a]) * abx + (y - ys[a]) * aby + (z - zs[a]) * abz) / len2;
                    t = t < 0f ? 0f : (t > 1f ? 1f : t);
                }
                float cx = xs[a] + abx * t, cy = ys[a] + aby * t, cz = zs[a] + abz * t;
                float dx = x - cx, dy = y - cy, dz = z - cz;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);

                float fresh = FreshnessAt(times[a] + (times[b] - times[a]) * t, now);
                if (dist <= radius && dist < bestDist && fresh > 0f)
                {
                    bestDist = dist;
                    found = true;
                    float strength = fresh * (1f - dist / radius);
                    hit = new TrailHit(cx, cy, cz, dist, fresh, strength, along + len * t, i, t);
                }
                along += len;
            }
            return found;
        }

        /// <summary>How strong the scent is for a nose at this position. 0 when the line is out of reach.</summary>
        public float Sniff(float x, float y, float z, float radius, float now)
        {
            TrailHit hit;
            return TryProject(x, y, z, radius, now, out hit) ? hit.Strength : 0f;
        }

        /// <summary>The spot this many meters further along the line from the hit, toward the newest end. Stops at the newest point.</summary>
        public TrailPoint PointAhead(TrailHit hit, float meters)
        {
            if (count == 0) return default(TrailPoint);
            if (count == 1) return this[0];

            float remaining = meters < 0f ? 0f : meters;
            int i = hit.Segment;
            float t = hit.T;
            while (i < count - 1)
            {
                int a = Slot(i), b = Slot(i + 1);
                float len = SegmentLength(a, b);
                float left = len * (1f - t);
                if (remaining <= left)
                {
                    float nt = len > 0f ? t + remaining / len : 1f;
                    if (nt > 1f) nt = 1f;
                    return new TrailPoint(
                        xs[a] + (xs[b] - xs[a]) * nt, ys[a] + (ys[b] - ys[a]) * nt, zs[a] + (zs[b] - zs[a]) * nt,
                        times[a] + (times[b] - times[a]) * nt);
                }
                remaining -= left;
                i++;
                t = 0f;
            }
            return this[count - 1];
        }

        /// <summary>Meters of line left from the hit to the newest end. Near 0 means it has found where the trail leads.</summary>
        public float DistanceToEnd(TrailHit hit)
        {
            float left = Length() - hit.Along;
            return left < 0f ? 0f : left;
        }
    }
}
