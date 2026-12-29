using System;
using System.Collections.Generic;

namespace Game.Vfx
{
    /// <summary>
    /// Effects that fly from one point to another. It is only the look: the spell has already done its damage.
    /// On arrival the bolt stops and the effect named by arrivalId plays there.
    /// </summary>
    public sealed class VfxBolts
    {
        struct Bolt { public VfxHandle Handle; public VfxPoint From, To; public float Age, Time, Delay, Arc, Scale; public string Id, ArrivalId; public bool Launched; }

        readonly VfxSystem vfx;
        readonly List<Bolt> bolts = new List<Bolt>();

        /// <summary>Units per second.</summary>
        public float Speed = 30f;

        public VfxBolts(VfxSystem vfx) { this.vfx = vfx; }

        public int InFlight { get { return bolts.Count; } }

        /// <summary>
        /// delay: seconds before it leaves. arc: how high it lobs. An empty id flies unseen, so only the arrival shows.
        /// </summary>
        public void Fire(string id, string arrivalId, VfxPoint from, VfxPoint to, float delay = 0f, float arc = 0f, float scale = 1f)
        {
            float dx = to.X - from.X, dy = to.Y - from.Y, dz = to.Z - from.Z;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            var b = new Bolt { Id = id, ArrivalId = arrivalId, From = from, To = to, Delay = delay, Arc = arc, Scale = scale,
                               Time = distance / Math.Max(1f, Speed) };
            if (delay <= 0f) Launch(ref b);
            bolts.Add(b);
        }

        void Launch(ref Bolt b)
        {
            b.Launched = true;
            b.Handle = vfx.Play(new VfxRequest { Id = b.Id, Position = b.From, Scale = b.Scale,
                                                 Direction = new VfxPoint(b.To.X - b.From.X, b.To.Y - b.From.Y, b.To.Z - b.From.Z) });
        }

        public void Tick(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                if (!b.Launched)
                {
                    b.Delay -= dt;
                    if (b.Delay <= 0f) Launch(ref b);
                    bolts[i] = b;
                    continue;
                }
                b.Age += dt;
                float t = b.Time > 0f ? Math.Min(1f, b.Age / b.Time) : 1f;
                var at = new VfxPoint(b.From.X + (b.To.X - b.From.X) * t,
                                      b.From.Y + (b.To.Y - b.From.Y) * t + b.Arc * 4f * t * (1f - t),
                                      b.From.Z + (b.To.Z - b.From.Z) * t);
                vfx.Move(b.Handle, at, new VfxPoint(b.To.X - b.From.X, b.To.Y - b.From.Y + b.Arc * 4f * (1f - 2f * t), b.To.Z - b.From.Z));
                if (t < 1f) { bolts[i] = b; continue; }
                bolts.RemoveAt(i);
                vfx.Stop(b.Handle);
                vfx.Play(new VfxRequest(b.ArrivalId, b.To));
            }
        }
    }
}
