using System;
using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Weapons;

namespace Game.Shooter
{
    /// <summary>Tools > Engine > Run self-tests. Covers the trigger rules and both flight paths without a scene.</summary>
    public static class ShooterSelfTest
    {
        static StringBuilder log;
        static int failed;

        sealed class Bag : IAmmoSource
        {
            public int Rounds;
            public int Count(string id) { return Rounds; }
            public bool TryTake(string id, int n) { if (Rounds < n) return false; Rounds -= n; return true; }
        }

        sealed class Dummy : IDamageable
        {
            public Vec3 Center;
            public int EntityId { get; set; }
            public int Team { get { return 1; } }
            public Vec2 Position { get { return new Vec2(Center.X, Center.Z); } }
            public float Radius { get { return 0.5f; } }
            public bool IsAlive { get { return true; } }
            public void ApplyDamage(DamageResult r) { }
        }

        // Spheres for targets and one optional wall at z = WallZ.
        sealed class World : ITracer
        {
            public readonly List<Dummy> Targets = new List<Dummy>();
            public float WallZ = float.MaxValue;

            public void Trace(Vec3 from, Vec3 to, float radius, List<TraceHit> results)
            {
                var d = to - from;
                float len = d.Length;
                if (len <= 0f) return;
                foreach (var t in Targets)
                {
                    float k = Math.Max(0f, Math.Min(1f, Vec3.Dot(t.Center - from, d) / (len * len)));
                    var p = from + d * k;
                    if (Vec3.Distance(p, t.Center) <= t.Radius + radius)
                        results.Add(new TraceHit { Distance = len * k, Point = p, Target = t, Multiplier = 1f });
                }
                if (from.Z < WallZ && to.Z >= WallZ)
                {
                    float k = (WallZ - from.Z) / d.Z;
                    results.Add(new TraceHit { Distance = len * k, Point = from + d * k, Multiplier = 1f });
                }
                results.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            }
        }

        public static string Run()
        {
            log = new StringBuilder();
            failed = 0;
            Bow();
            Gun();
            BoomerangTrigger();
            Arrows();
            BoomerangPath();
            log.AppendLine(failed == 0 ? "All shooter tests passed." : failed + " FAILED");
            return log.ToString();
        }

        static void Check(bool ok, string what)
        {
            if (!ok) failed++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        static void Hold(RangedCore c, float seconds) { for (float t = 0f; t < seconds; t += 0.05f) c.Update(0.05f, true); }

        static void Bow()
        {
            var bag = new Bag { Rounds = 2 };
            var core = new RangedCore(bag);
            var shots = new List<ShotRequest>();
            int dry = 0;
            core.Fired += shots.Add;
            core.DryFired += () => dry++;
            core.Equip(RangedProfile.Bow());

            core.Update(0.05f, true);
            Check(core.State == RangedState.Ready, "a button held while equipping does not start a draw");
            core.Update(0.05f, false);

            Hold(core, 0.06f);
            core.Update(0.05f, false);
            Check(shots.Count == 0 && bag.Rounds == 2, "a tap below the minimum draw fires nothing and keeps the arrow");

            Hold(core, 1.2f);
            Check(core.State == RangedState.Drawing && core.Charge >= 1f, "holding reaches full draw without firing");
            core.Update(0.05f, false);
            Check(shots.Count == 1 && shots[0].Charge >= 1f && bag.Rounds == 1, "release fires at full draw and spends one arrow");

            for (int i = 0; i < 10; i++) core.Update(0.05f, false);
            Hold(core, 0.5f);
            core.Cancel();
            core.Update(0.05f, false);
            Check(shots.Count == 1 && bag.Rounds == 1, "a cancelled draw does not fire");

            Hold(core, 1f);
            core.Update(0.05f, false);
            for (int i = 0; i < 10; i++) core.Update(0.05f, false);
            core.Update(0.05f, true);
            Check(shots.Count == 2 && dry == 1 && core.State == RangedState.Ready, "with no arrows the bow will not draw");
        }

        static void Gun()
        {
            var bag = new Bag { Rounds = 10 };
            var core = new RangedCore(bag);
            int shots = 0;
            core.Fired += s => shots++;
            var gun = RangedProfile.Pistol();
            gun.MagazineSize = 3;
            core.Equip(gun);
            Check(core.Loaded == 3 && bag.Rounds == 10, "loading a magazine takes nothing from the bag yet");

            core.Update(0.05f, false);
            Hold(core, 0.6f);
            Check(shots == 1, "a semi-automatic fires once per press");

            for (int i = 0; i < 2; i++) { for (int j = 0; j < 6; j++) core.Update(0.05f, false); core.Update(0.05f, true); }
            Check(shots == 3 && core.Loaded == 0 && bag.Rounds == 7, "each shot spends one round");

            for (int j = 0; j < 6; j++) core.Update(0.05f, false);
            core.Update(0.05f, true);
            Check(core.State == RangedState.Reloading, "pulling on an empty magazine reloads");
            for (int j = 0; j < 30; j++) core.Update(0.05f, false);
            Check(core.State == RangedState.Ready && core.Loaded == 3, "reload fills the magazine");

            gun.Automatic = true;
            Hold(core, 1f);
            Check(shots == 6, "an automatic keeps firing while held, up to the magazine");

            bag.Rounds = 2;
            core.Equip(gun);
            Check(core.Loaded == 2, "a magazine never holds more than the bag does");
        }

        static void BoomerangTrigger()
        {
            var core = new RangedCore(new Bag());
            int throws = 0;
            core.Fired += s => throws++;
            core.Equip(RangedProfile.Boomerang());
            core.Update(0.05f, false);
            core.Update(0.05f, true);
            core.Update(0.05f, false);
            Check(throws == 1 && core.State == RangedState.Thrown, "a tap throws");
            core.Update(0.5f, false);
            core.Update(0.05f, true);
            core.Update(0.05f, false);
            Check(throws == 1, "no second throw while it is in the air");

            core.Update(0.05f, true);
            core.Caught();
            core.Update(0.5f, true);
            Check(core.State == RangedState.Ready && throws == 1, "a button still held when it is caught does not rethrow");
        }

        static void Arrows()
        {
            var world = new World();
            var bow = RangedProfile.Bow();
            var origin = new Vec3(0f, 1.5f, 0f);
            var fwd = new Vec3(0f, 0f, 1f);
            TraceHit hit;

            var full = new ArrowFlight(bow, origin, fwd, 1f);
            var weak = new ArrowFlight(bow, origin, fwd, bow.MinDraw);
            full.Tick(0.3f, world, out hit);
            weak.Tick(0.3f, world, out hit);
            Check(full.Position.Z > weak.Position.Z && full.Position.Y < origin.Y, "a full draw flies further and arrows drop");
            Check(full.DamageScale > weak.DamageScale, "a full draw hits harder");

            var thin = new Dummy { EntityId = 1, Center = new Vec3(0f, 1.2f, 12f) };
            world.Targets.Add(thin);
            var a = new ArrowFlight(bow, origin, fwd, 1f);
            Check(a.Tick(1f, world, out hit) && hit.Target == thin && !a.Alive, "a long frame cannot tunnel through a target");

            world.WallZ = 6f;
            a = new ArrowFlight(bow, origin, fwd, 1f);
            Check(a.Tick(1f, world, out hit) && hit.Target == null && Math.Abs(a.Position.Z - 6f) < 0.01f, "a wall stops the arrow");
        }

        static void BoomerangPath()
        {
            var world = new World();
            var p = RangedProfile.Boomerang();
            var start = new Vec3(0f, 1.3f, 0f);
            var aim = new Vec3(0f, 6f, 8f);
            var target = new Dummy { EntityId = 7, Center = start + aim };
            world.Targets.Add(target);

            var b = new BoomerangFlight(p, start, aim, aim.Length);
            var hits = new List<TraceHit>();
            for (int i = 0; i < 300 && !b.Caught; i++) b.Tick(0.02f, start, world, hits);
            Check(hits.Count >= 1 && hits.Count <= 2, "it reaches a raised target and hits it at most once each way");
            Check(b.Caught && Vec3.Distance(b.Position, start) <= p.CatchRadius + 0.01f, "it comes back to the thrower");

            var moved = new Vec3(4f, 1.3f, -2f);
            b = new BoomerangFlight(p, start, new Vec3(0f, 0f, 1f), 12f);
            for (int i = 0; i < 300 && !b.Caught; i++) b.Tick(0.02f, moved, world, hits);
            Check(b.Caught && Vec3.Distance(b.Position, moved) <= p.CatchRadius + 0.01f, "it finds a thrower who moved");

            world.Targets.Clear();
            world.WallZ = 4f;
            b = new BoomerangFlight(p, start, new Vec3(0f, 0f, 1f), 12f);
            float furthest = 0f;
            for (int i = 0; i < 300 && !b.Caught; i++) { b.Tick(0.02f, start, world, hits); furthest = Math.Max(furthest, b.Position.Z); }
            Check(b.Caught && furthest <= 4.01f, "a wall turns it back and it still comes home");
        }
    }
}
