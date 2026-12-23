using System;
using System.Collections.Generic;
using Game.Weapons;

namespace Game.Shooter
{
    /// <summary>Something a shot passed through. Target is null for walls and scenery.</summary>
    public struct TraceHit
    {
        public float Distance;          // from the segment's start
        public Vec3 Point;
        public IDamageable Target;
        public float Multiplier;        // from the hitbox: 1 body, more for a head
        public object Anchor;           // host's handle on what was hit (the collider), for sticking arrows
    }

    /// <summary>The host's raycast. Fill results with what the segment crosses, nearest first, one entry per target.</summary>
    public interface ITracer
    {
        void Trace(Vec3 from, Vec3 to, float radius, List<TraceHit> results);
    }

    public static class ShotMath
    {
        /// <summary>A random direction inside a cone around forward.</summary>
        public static Vec3 Spread(Vec3 forward, float degrees, Random rng)
        {
            var f = forward.Normalized;
            if (degrees <= 0f) return f;
            var side = Vec3.Cross(Math.Abs(f.Y) > 0.99f ? new Vec3(1f, 0f, 0f) : Vec3.Up, f).Normalized;
            var up = Vec3.Cross(f, side);
            double angle = rng.NextDouble() * Math.PI * 2.0;
            double off = Math.Tan(degrees * Math.PI / 180.0) * Math.Sqrt(rng.NextDouble());
            return (f + side * (float)(Math.Cos(angle) * off) + up * (float)(Math.Sin(angle) * off)).Normalized;
        }

        /// <summary>The level (x, z) direction of a shot, which is what knockback and on-hit effects use.</summary>
        public static Game.Core.Vec2 Flat(Vec3 v) { return new Game.Core.Vec2(v.X, v.Z).Normalized; }
    }

    /// <summary>An arrow in the air: speed and drop from the draw, checked segment by segment so it cannot tunnel.</summary>
    public sealed class ArrowFlight
    {
        public const float MaxStep = 1f / 60f;
        public const float MaxLife = 8f;

        public readonly RangedProfile Profile;
        public readonly float Charge;
        public Vec3 Position { get; private set; }
        public Vec3 Velocity { get; private set; }
        public float Travelled { get; private set; }
        public bool Alive { get; private set; }
        float life;
        readonly List<TraceHit> buffer = new List<TraceHit>();

        public ArrowFlight(RangedProfile profile, Vec3 origin, Vec3 direction, float charge)
        {
            Profile = profile;
            Charge = Math.Max(0f, Math.Min(1f, charge));
            Position = origin;
            float speed = profile.MinSpeed + (profile.MaxSpeed - profile.MinSpeed) * Power;
            Velocity = direction.Normalized * speed;
            Alive = true;
        }

        /// <summary>0 at the weakest draw that fires, 1 at full draw.</summary>
        float Power
        {
            get
            {
                float span = 1f - Profile.MinDraw;
                return span <= 0f ? 1f : Math.Max(0f, (Charge - Profile.MinDraw) / span);
            }
        }

        public float DamageScale
        {
            get { return Profile.DamageMultiplier * (Profile.MinDamageScale + (1f - Profile.MinDamageScale) * Power); }
        }

        /// <summary>Moves the arrow. Returns true (once) when it hits something; the arrow is then dead at the hit point.</summary>
        public bool Tick(float dt, ITracer tracer, out TraceHit hit)
        {
            hit = default(TraceHit);
            while (dt > 0f && Alive)
            {
                float step = Math.Min(dt, MaxStep);
                dt -= step;
                life += step;

                var v0 = Velocity;
                var v1 = v0 - Vec3.Up * (Profile.Gravity * step);
                var next = Position + (v0 + v1) * (step * 0.5f);

                buffer.Clear();
                tracer.Trace(Position, next, Profile.HitRadius, buffer);
                if (buffer.Count > 0)
                {
                    hit = buffer[0];
                    Position = hit.Point;
                    Velocity = v1;
                    Alive = false;
                    return true;
                }

                Travelled += Vec3.Distance(Position, next);
                Position = next;
                Velocity = v1;
                if (Travelled >= Profile.Range || life >= MaxLife) Alive = false;
            }
            return false;
        }
    }

    /// <summary>
    /// A boomerang's loop. It bulges to one side going out, reaches the aimed point at the far end, and comes back on the
    /// other side to wherever the thrower is now. Each target can be hit once going out and once coming back.
    /// Clipping a wall sends it straight home.
    /// </summary>
    public sealed class BoomerangFlight
    {
        public const float MaxStep = 1f / 60f;

        public readonly RangedProfile Profile;
        public Vec3 Position { get; private set; }
        public bool Returning { get; private set; }
        public bool Caught { get; private set; }

        readonly Vec3 origin, forward, side;
        readonly float range, duration;
        float time, straightTime;
        bool straight;                      // flying directly home after a wall
        readonly HashSet<int> hitIds = new HashSet<int>();
        readonly List<TraceHit> buffer = new List<TraceHit>();

        public BoomerangFlight(RangedProfile profile, Vec3 origin, Vec3 direction, float range)
        {
            Profile = profile;
            this.origin = origin;
            forward = direction.Normalized;
            side = Vec3.Cross(Vec3.Up, forward).Normalized;
            if (side.Length < 0.5f) side = new Vec3(1f, 0f, 0f);
            this.range = Math.Max(1f, range);
            duration = Math.Max(0.3f, 2.3f * this.range / Math.Max(1f, profile.ThrowSpeed));
            Position = origin;
        }

        /// <summary>The longest throw this wind-up allows.</summary>
        public static float RangeFor(RangedProfile p, float charge)
        {
            float t = Math.Max(0f, Math.Min(1f, charge));
            return p.MinThrowRange + (p.Range - p.MinThrowRange) * t;
        }

        public Vec3 PathPoint(float s, Vec3 catcher)
        {
            float outward = (float)Math.Sin(Math.PI * s);
            float loop = (float)Math.Sin(Math.PI * 2.0 * s);
            return Vec3.Lerp(origin, catcher, s) + forward * (range * outward) + side * (range * Profile.CurveWidth * loop);
        }

        /// <summary>Moves it toward the catcher. hits receives the targets struck during this call.</summary>
        public void Tick(float dt, Vec3 catcher, ITracer tracer, List<TraceHit> hits)
        {
            while (dt > 0f && !Caught)
            {
                float step = Math.Min(dt, MaxStep);
                dt -= step;

                Vec3 next;
                if (straight)
                {
                    straightTime += step;
                    var to = catcher - Position;
                    float travel = Profile.ReturnSpeed * step;
                    next = to.Length <= travel ? catcher : Position + to.Normalized * travel;
                }
                else
                {
                    time += step;
                    float s = Math.Min(1f, time / duration);
                    if (s >= 0.5f) StartReturn();
                    next = PathPoint(s, catcher);
                }

                buffer.Clear();
                tracer.Trace(Position, next, Profile.HitRadius, buffer);
                bool wall = false;
                for (int i = 0; i < buffer.Count; i++)
                {
                    var h = buffer[i];
                    if (h.Target == null)
                    {
                        if (straight) continue;     // already heading home: pass through so it can never get stuck
                        wall = true;
                        next = h.Point;
                        break;
                    }
                    if (hitIds.Add(h.Target.EntityId)) hits.Add(h);
                }

                Position = next;
                if (wall) { straight = true; StartReturn(); continue; }

                if (straight)
                {
                    if (Vec3.Distance(Position, catcher) <= Profile.CatchRadius || straightTime > 6f) Caught = true;
                }
                else if (time >= duration || (time > duration * 0.75f && Vec3.Distance(Position, catcher) <= Profile.CatchRadius))
                    Caught = true;
            }
        }

        void StartReturn()
        {
            if (Returning) return;
            Returning = true;
            hitIds.Clear();
        }
    }
}
