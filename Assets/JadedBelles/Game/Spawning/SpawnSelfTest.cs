using System;
using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.Spawning
{
    /// <summary>
    /// No test framework needed: call SpawnSelfTest.Run() (Tools > Game Engine > Run spawn self-test does) and read the report.
    /// Ends with "ALL PASSED" when everything held. Runs on plain objects, no Unity.
    /// </summary>
    public static class SpawnSelfTest
    {
        sealed class Thing
        {
            public SpawnKind Kind;
            public Vec2 Pos;
            public int Level;
            public bool Awake;
            public int Activations;
        }

        sealed class FakeHost : ISpawnHost<Thing>
        {
            public int Created, Destroyed;
            public readonly List<Vec2> SpawnPositions = new List<Vec2>();

            public Thing Create(SpawnKind kind) { Created++; return new Thing { Kind = kind }; }
            public void Activate(Thing t, SpawnRequest r)
            {
                t.Awake = true; t.Pos = r.Position; t.Level = r.Level; t.Activations++;
                SpawnPositions.Add(r.Position);
            }
            public void Deactivate(Thing t) { t.Awake = false; }
            public void Destroy(Thing t) { Destroyed++; }
            public Vec2 GetPosition(Thing t) { return t.Pos; }
        }

        const float Dt = 0.1f;
        static int failures;
        static StringBuilder log;

        static void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        public static string Run()
        {
            failures = 0;
            log = new StringBuilder();

            PoolReuseTest();
            PoolGuardsTest();
            PoolOverflowTest();
            PrewarmTest();
            RefillTest();
            TrickleTest();
            TotalLimitTest();
            ActivationRangeTest();
            DespawnRangeTest();
            MinPlayerDistanceTest();
            GlobalCapTest();
            WeightedEntriesTest();
            LevelRangeTest();
            ClearTest();
            ReentrancyTest();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        // ------------------------------------------------------------------ helpers

        static SpawnSystem<Thing> Make(out FakeHost host, int seed = 11)
        {
            host = new FakeHost();
            return new SpawnSystem<Thing>(host, new Random(seed));
        }

        static Spawner Area(SpawnKind kind, SpawnMode mode, int max)
        {
            var s = new Spawner("test") { Mode = mode, MaxAlive = max, Radius = 1f, Interval = 1f, RespawnDelay = 2f };
            s.Entries.Add(new SpawnEntry(kind));
            return s;
        }

        static void Run(SpawnSystem<Thing> sys, float seconds, Vec2 player)
        {
            int steps = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++) sys.Tick(Dt, player);
        }

        static List<Thing> Alive(SpawnSystem<Thing> sys, FakeHost host, List<Thing> all)
        {
            var r = new List<Thing>();
            foreach (var t in all) if (sys.IsAlive(t)) r.Add(t);
            return r;
        }

        // ------------------------------------------------------------------ tests

        static void PoolReuseTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var a = sys.Spawn(kind, new Vec2(1, 2), 3);
            Check(a != null && a.Awake && a.Level == 3 && a.Pos.X == 1f, "Spawn wakes an instance at the requested place and level");
            Check(sys.Despawn(a) && !a.Awake, "Despawn puts it to sleep");
            var b = sys.Spawn(kind, new Vec2(5, 5));
            Check(ReferenceEquals(a, b) && host.Created == 1, "the next spawn reuses it: one instance built in total");
            Check(b.Activations == 2, "reused instance was activated again");
        }

        static void PoolGuardsTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var a = sys.Spawn(kind, Vec2.Zero);
            Check(sys.Despawn(a), "first despawn works");
            Check(!sys.Despawn(a), "second despawn of the same instance is ignored");
            Check(!sys.Despawn(new Thing()), "despawning something we never spawned is ignored");
            Check(!sys.Despawn(null), "despawning null is ignored");
            Check(sys.GetStats(kind).Idle == 1 && sys.GetStats(kind).Active == 0, "pool is not corrupted by the bad calls");
        }

        static void PoolOverflowTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit", 0, 2);
            var list = new List<Thing>();
            for (int i = 0; i < 5; i++) list.Add(sys.Spawn(kind, Vec2.Zero));
            foreach (var t in list) sys.Despawn(t);
            Check(sys.GetStats(kind).Idle == 2 && host.Destroyed == 3, "idle pool is capped at MaxIdle; the overflow is destroyed");
            sys.TrimIdle();
            Check(sys.GetStats(kind).Idle == 0 && host.Destroyed == 5, "TrimIdle destroys the rest");
        }

        static void PrewarmTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit", 4);
            sys.Prewarm(kind);
            Check(host.Created == 4 && sys.GetStats(kind).Idle == 4, "Prewarm builds the kind's instances ahead of time");
            Check(sys.AliveCount == 0 && host.SpawnPositions.Count == 0, "prewarmed instances are asleep, not in the world");
            sys.Spawn(kind, Vec2.Zero);
            Check(host.Created == 4, "the first spawn uses a prewarmed one");
        }

        static void RefillTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = sys.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            var all = new List<Thing>();
            sys.Spawned += delegate (Thing t, SpawnRequest r) { all.Add(t); };

            sys.Tick(Dt, Vec2.Zero);
            Check(sys.AliveCount == 3, "Refill starts full on the first tick");

            sys.Despawn(all[0], DespawnReason.Died);
            Run(sys, 1.5f, Vec2.Zero);
            Check(sys.AliveCount == 2, "a lost one is not replaced before RespawnDelay");
            Run(sys, 1f, Vec2.Zero);
            Check(sys.AliveCount == 3, "it is replaced after RespawnDelay");
            Check(host.Created == 3, "the replacement is a recycled instance, nothing new was built");

            Run(sys, 20f, Vec2.Zero);
            Check(sys.AliveCount == 3, "it never overfills");

            area.MaxAlive = 5;
            Run(sys, 1f, Vec2.Zero);
            Check(sys.AliveCount == 5, "raising MaxAlive at runtime opens the new places");
        }

        static void TrickleTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            sys.AddSpawner(Area(kind, SpawnMode.Trickle, 2));

            Run(sys, 0.5f, Vec2.Zero);
            Check(sys.AliveCount == 0, "Trickle waits for the first interval");
            Run(sys, 0.6f, Vec2.Zero);
            Check(sys.AliveCount == 1, "one appears after Interval");
            Run(sys, 1f, Vec2.Zero);
            Check(sys.AliveCount == 2, "a second after another Interval");
            Run(sys, 10f, Vec2.Zero);
            Check(sys.AliveCount == 2, "stops at MaxAlive");

            var burst = Area(kind, SpawnMode.Trickle, 5); burst.InitialCount = 3;
            FakeHost h2; var sys2 = Make(out h2); sys2.AddSpawner(burst);
            sys2.Tick(Dt, Vec2.Zero);
            Check(sys2.AliveCount == 3, "InitialCount spawns a burst immediately");
        }

        static void TotalLimitTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("goblin");
            var raid = Area(kind, SpawnMode.Refill, 2); raid.TotalLimit = 5; raid.RespawnDelay = 0.5f;
            sys.AddSpawner(raid);
            var all = new List<Thing>();
            sys.Spawned += delegate (Thing t, SpawnRequest r) { all.Add(t); };

            for (int round = 0; round < 40; round++)
            {
                sys.Tick(Dt, Vec2.Zero);
                foreach (var t in Alive(sys, host, all)) sys.Despawn(t, DespawnReason.Died);
                Run(sys, 1f, Vec2.Zero);
            }
            Check(all.Count == 5, "a spawner with TotalLimit 5 spawns exactly 5 and stops (got " + all.Count + ")");
            Check(raid.Finished && sys.AliveCount == 0, "it reports Finished");
        }

        static void ActivationRangeTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = Area(kind, SpawnMode.Trickle, 3); area.ActivationRange = 10f; area.Interval = 1f;
            sys.AddSpawner(area);

            Run(sys, 30f, new Vec2(100, 0));
            Check(sys.AliveCount == 0, "nothing spawns while the player is out of ActivationRange");
            Run(sys, 0.5f, new Vec2(3, 0));
            Check(sys.AliveCount == 0, "and no backlog builds up while away: it still waits a fresh interval");
            Run(sys, 1f, new Vec2(3, 0));
            Check(sys.AliveCount == 1, "spawning resumes when the player comes close");

            FakeHost h2; var sys2 = Make(out h2);
            var a2 = Area(kind, SpawnMode.Refill, 1); a2.ActivationRange = 10f; sys2.AddSpawner(a2);
            sys2.Tick(Dt, Vec2.Zero, false);
            Check(sys2.AliveCount == 0, "with no player at all, a ranged spawner stays quiet");
        }

        static void DespawnRangeTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = Area(kind, SpawnMode.Refill, 2); area.DespawnRange = 20f; area.Radius = 0.5f;
            sys.AddSpawner(area);

            sys.Tick(Dt, Vec2.Zero);
            Check(sys.AliveCount == 2, "spawned near the player");
            Run(sys, 1f, new Vec2(500, 0));
            Check(sys.AliveCount == 0, "far from the player they go back to the pool");
            Check(area.TotalSpawned == 0, "recycling doesn't count as using them up");
            Run(sys, 1f, Vec2.Zero);
            Check(sys.AliveCount == 2, "they come back as soon as the player does, with no RespawnDelay");
            Check(host.Created == 2, "same two instances the whole time");
        }

        static void MinPlayerDistanceTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = Area(kind, SpawnMode.Refill, 30); area.Radius = 10f; area.MinPlayerDistance = 5f;
            sys.AddSpawner(area);
            sys.Tick(Dt, Vec2.Zero);
            bool allFar = true;
            foreach (var p in host.SpawnPositions) if (Vec2.Distance(p, Vec2.Zero) < 5f) allFar = false;
            Check(allFar && host.SpawnPositions.Count > 0, "nothing spawns inside MinPlayerDistance (" + host.SpawnPositions.Count + " spawned)");

            FakeHost h2; var sys2 = Make(out h2);
            var tiny = Area(kind, SpawnMode.Refill, 1); tiny.Radius = 1f; tiny.MinPlayerDistance = 50f;
            sys2.AddSpawner(tiny);
            Run(sys2, 3f, Vec2.Zero);
            Check(sys2.AliveCount == 0, "if no legal spot exists it just waits and retries");
        }

        static void GlobalCapTest()
        {
            FakeHost host; var sys = Make(out host);
            sys.GlobalMaxAlive = 4;
            var kind = new SpawnKind("rabbit");
            sys.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            sys.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            Run(sys, 5f, Vec2.Zero);
            Check(sys.AliveCount == 4, "GlobalMaxAlive caps all spawners together (" + sys.AliveCount + ")");
            Check(sys.Spawn(kind, Vec2.Zero) != null && sys.AliveCount == 5, "manual spawns (loot, projectiles) ignore the cap, so a drop is never lost");
            Run(sys, 5f, Vec2.Zero);
            Check(sys.AliveCount == 5, "and they don't use up room that spawners need");
        }

        static void WeightedEntriesTest()
        {
            FakeHost host; var sys = Make(out host, 5);
            var common = new SpawnKind("rabbit"); var rare = new SpawnKind("boar"); var never = new SpawnKind("ghost");
            var area = new Spawner { Mode = SpawnMode.Refill, MaxAlive = 1, RespawnDelay = 0f, Radius = 0f };
            area.Entries.Add(new SpawnEntry(common, 9f));
            area.Entries.Add(new SpawnEntry(rare, 1f));
            area.Entries.Add(new SpawnEntry(never, 0f));
            sys.AddSpawner(area);

            int c = 0, r = 0, n = 0;
            sys.Spawned += delegate (Thing t, SpawnRequest req)
            {
                if (req.Kind == common) c++; else if (req.Kind == rare) r++; else n++;
                sys.Despawn(t, DespawnReason.Died);
            };
            for (int i = 0; i < 600; i++) sys.Tick(Dt, Vec2.Zero);
            Check(n == 0, "weight 0 is never picked");
            Check(c > r * 4 && r > 0, "weights shape the mix (" + c + " common, " + r + " rare)");
        }

        static void LevelRangeTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = new Spawner { Mode = SpawnMode.Refill, MaxAlive = 1, RespawnDelay = 0f };
            area.Entries.Add(new SpawnEntry(kind, 1f, 3, 6));
            sys.AddSpawner(area);
            bool inRange = true; int seen = 0; var levels = new HashSet<int>();
            sys.Spawned += delegate (Thing t, SpawnRequest r)
            {
                seen++; levels.Add(r.Level);
                if (r.Level < 3 || r.Level > 6) inRange = false;
                sys.Despawn(t);
            };
            for (int i = 0; i < 300; i++) sys.Tick(Dt, Vec2.Zero);
            Check(seen > 50 && inRange && levels.Count > 1, "levels stay inside MinLevel..MaxLevel and vary");
        }

        static void ClearTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var area = sys.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            sys.Tick(Dt, Vec2.Zero);
            sys.DespawnAll();
            Run(sys, 30f, Vec2.Zero);
            Check(sys.AliveCount == 0, "DespawnAll empties the world and nothing is replaced");
            Check(!area.Enabled, "DespawnAll also switches the spawners off");
            area.Reset(); area.Enabled = true;
            Run(sys, 1f, Vec2.Zero);
            Check(sys.AliveCount == 3, "Reset + Enabled starts a spawner over");

            FakeHost h3; var sys3 = Make(out h3);
            sys3.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            var made = new List<Thing>(); sys3.Spawned += delegate (Thing t, SpawnRequest r) { made.Add(t); };
            sys3.Tick(Dt, Vec2.Zero);
            sys3.Despawn(made[0], DespawnReason.Cleared);
            Run(sys3, 20f, Vec2.Zero);
            Check(sys3.AliveCount == 2, "a single instance despawned as Cleared is not replaced");

            FakeHost h2; var sys2 = Make(out h2);
            var a2 = sys2.AddSpawner(Area(kind, SpawnMode.Refill, 3));
            sys2.Tick(Dt, Vec2.Zero);
            sys2.RemoveSpawner(a2, true);
            Run(sys2, 30f, Vec2.Zero);
            Check(sys2.AliveCount == 0 && sys2.Spawners.Count == 0, "RemoveSpawner(despawnAlive) clears its instances and stops it");
        }

        static void ReentrancyTest()
        {
            FakeHost host; var sys = Make(out host);
            var kind = new SpawnKind("rabbit");
            var extra = Area(kind, SpawnMode.Refill, 1);
            var first = Area(kind, SpawnMode.Refill, 1);
            sys.AddSpawner(first);
            bool added = false;
            sys.Spawned += delegate (Thing t, SpawnRequest r)
            {
                if (!added) { added = true; sys.AddSpawner(extra); }   // adding a spawner in the middle of Tick
            };
            sys.Tick(Dt, Vec2.Zero);
            Check(sys.Spawners.Count == 2, "a spawner added during Tick is queued, not lost");
            sys.Tick(Dt, Vec2.Zero);
            Check(sys.AliveCount == 2, "and starts working on the next tick");

            var ghost = new List<Thing>();
            sys.Despawned += delegate (Thing t, SpawnKind k, DespawnReason why) { if (ghost.Count == 0) { ghost.Add(t); sys.DespawnAll(); } };
            sys.DespawnAll();
            Check(sys.AliveCount == 0, "a Despawned handler can call back into the system safely");
        }
    }
}
