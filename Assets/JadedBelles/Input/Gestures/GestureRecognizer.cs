using System;
using System.Collections.Generic;

namespace Gestures
{
    public readonly struct GPoint
    {
        public readonly float X, Y;
        public GPoint(float x, float y) { X = x; Y = y; }
    }

    public readonly struct GestureResult<T>
    {
        public readonly bool Matched;
        public readonly string Name;
        public readonly T Payload;
        public readonly float Score; // 0..1, higher = closer to the template

        public GestureResult(bool matched, string name, T payload, float score)
        { Matched = matched; Name = name; Payload = payload; Score = score; }
    }

    /// <summary>
    /// Generic single-stroke recognizer (based on the $1 unistroke idea).
    /// T is whatever you want a drawn pattern to trigger: an AbilityData, an ID, a delegate...
    /// Direction and orientation matter on purpose: an up-stroke is not a right-stroke.
    /// </summary>
    public class GestureRecognizer<T>
    {
        const int N = 64;
        const float HalfDiagonal = 0.70710678f;

        class Template { public string Name; public GPoint[] Points; public T Payload; public bool AllowReverse; }

        readonly List<Template> templates = new List<Template>();

        public float MinScore = 0.80f;  // below this, the stroke counts as "no match"
        public float MinSize = 40f;     // ignore strokes smaller than this (taps, jitter), in input units

        public bool Register(string name, IList<GPoint> points, T payload, bool allowReverse = false)
        {
            var p = Prepare(points);
            if (p == null) return false;
            Remove(name);
            templates.Add(new Template { Name = name, Points = p, Payload = payload, AllowReverse = allowReverse });
            return true;
        }

        public bool Remove(string name) => templates.RemoveAll(t => t.Name == name) > 0;
        public void Clear() => templates.Clear();

        public GestureResult<T> Recognize(IList<GPoint> raw)
        {
            var c = Prepare(raw, MinSize);
            if (c == null) return default;

            Template best = null;
            float bestDist = float.MaxValue;
            foreach (var t in templates)
            {
                float d = Distance(c, t.Points, false);
                if (t.AllowReverse) d = Math.Min(d, Distance(c, t.Points, true));
                if (d < bestDist) { bestDist = d; best = t; }
            }
            if (best == null) return default;

            float score = Math.Max(0f, 1f - bestDist / HalfDiagonal);
            return score >= MinScore
                ? new GestureResult<T>(true, best.Name, best.Payload, score)
                : new GestureResult<T>(false, best.Name, default, score);
        }

        /// <summary>Resample to N points, center on origin, scale uniformly. Returns null if unusable.</summary>
        public static GPoint[] Prepare(IList<GPoint> raw, float minSize = 1e-3f)
        {
            if (raw == null || raw.Count < 2 || PathLength(raw) < 1e-3f) return null;

            var pts = Resample(raw, N);
            float cx = 0, cy = 0;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts)
            {
                cx += p.X; cy += p.Y;
                minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
                minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
            }
            cx /= N; cy /= N;

            float size = Math.Max(maxX - minX, maxY - minY);
            if (size < minSize || size < 1e-3f) return null;

            for (int i = 0; i < N; i++)
                pts[i] = new GPoint((pts[i].X - cx) / size, (pts[i].Y - cy) / size);
            return pts;
        }

        static float Distance(GPoint[] a, GPoint[] b, bool reverse)
        {
            float sum = 0;
            for (int i = 0; i < N; i++)
            {
                var q = b[reverse ? N - 1 - i : i];
                float dx = a[i].X - q.X, dy = a[i].Y - q.Y;
                sum += (float)Math.Sqrt(dx * dx + dy * dy);
            }
            return sum / N;
        }

        static float PathLength(IList<GPoint> p)
        {
            float d = 0;
            for (int i = 1; i < p.Count; i++) d += Dist(p[i - 1], p[i]);
            return d;
        }

        static float Dist(GPoint a, GPoint b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        static GPoint[] Resample(IList<GPoint> input, int n)
        {
            float interval = PathLength(input) / (n - 1), acc = 0;
            var src = new List<GPoint>(input);
            var res = new List<GPoint> { src[0] };

            for (int i = 1; i < src.Count; i++)
            {
                float d = Dist(src[i - 1], src[i]);
                if (d > 0 && acc + d >= interval)
                {
                    float t = (interval - acc) / d;
                    var q = new GPoint(src[i - 1].X + t * (src[i].X - src[i - 1].X),
                                       src[i - 1].Y + t * (src[i].Y - src[i - 1].Y));
                    res.Add(q);
                    src.Insert(i, q);
                    acc = 0;
                }
                else acc += d;
            }
            while (res.Count < n) res.Add(src[src.Count - 1]);
            if (res.Count > n) res.RemoveRange(n, res.Count - n);
            return res.ToArray();
        }
    }
}
