using System.Collections.Generic;
using System.Text;

namespace Game.Vfx
{
    /// <summary>
    /// No test framework needed: call VfxSelfTest.Run() (Tools > Game Engine > Run VFX self-test does) and read the report.
    /// Ends with "ALL PASSED" when everything held. Runs on plain objects, no Unity.
    /// </summary>
    public static class VfxSelfTest
    {
        sealed class FakeBackend : IVfxBackend
        {
            public readonly HashSet<int> Shown = new HashSet<int>();
            public bool Refuse;
            public bool Spawn(int instance, VfxDef def, VfxRequest r) { if (Refuse) return false; Shown.Add(instance); return true; }
            public void Move(int instance, VfxPoint p, VfxPoint d) { }
            public void Release(int instance, bool immediate) { Shown.Remove(instance); }
        }

        static int failures;
        static StringBuilder log;

        static void Check(bool ok, string what)
        {
            if (!ok) failures++;
            log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        static VfxRequest At(string id, int anchor = 0) { return new VfxRequest(id, default(VfxPoint), anchor); }

        public static string Run()
        {
            failures = 0;
            log = new StringBuilder("VFX self-test\n");

            var b = new FakeBackend();
            var v = new VfxSystem(b);
            var missing = 0;
            v.Missing += id => missing++;
            v.Register(new VfxDef("hit") { Duration = 1f, MaxLive = 2 });
            v.Register(new VfxDef("fire") { Duration = 0f, Priority = 2 });
            v.Register(new VfxDef("heal") { Duration = 1f, MinInterval = 0.5f });

            Check(v.Resolve("hit.fire.big") == v.Resolve("hit"), "a dotted id falls back to its front");
            v.Play(At("nothing")); v.Play(At("nothing"));
            Check(missing == 1 && v.LiveCount == 0, "an unknown id plays nothing and is reported once");

            var shot = v.Play(At("hit"));
            v.Tick(0.9f);
            Check(v.IsPlaying(shot), "a one-shot is alive before its time");
            v.Tick(0.2f);
            Check(!v.IsPlaying(shot) && b.Shown.Count == 0, "a one-shot is released after its time");

            var loop = v.Play(At("fire", 7));
            v.Tick(100f);
            Check(v.IsPlaying(loop), "a loop stays");
            var burst = v.Play(At("hit", 7));
            v.StopAnchor(7, true);
            Check(!v.IsPlaying(loop) && v.IsPlaying(burst), "stopping an anchor's loops leaves its one-shots");
            v.StopAll();

            var first = v.Play(At("hit"));
            v.Play(At("hit")); v.Play(At("hit"));
            Check(v.LiveCount == 2 && !v.IsPlaying(first), "over MaxLive the oldest is replaced");
            v.StopAll();

            var a = v.Play(At("heal", 1));
            Check(a.IsValid && !v.Play(At("heal", 1)).IsValid, "MinInterval blocks a repeat on one anchor");
            Check(v.Play(At("heal", 2)).IsValid, "but not on another anchor");
            v.Tick(0.6f);
            Check(v.Play(At("heal", 1)).IsValid, "and allows it once the time has passed");
            v.StopAll();

            v.Budget = 1;
            var low = v.Play(At("hit"));
            var high = v.Play(At("fire"));
            Check(!v.IsPlaying(low) && v.IsPlaying(high), "a full budget drops the lower priority");
            Check(!v.Play(At("hit")).IsValid && v.IsPlaying(high), "a lower priority cannot push out a higher one");
            v.StopAll();

            b.Refuse = true;
            Check(!v.Play(At("hit")).IsValid && v.LiveCount == 0, "nothing is tracked when the backend has no visual");

            b.Refuse = false;
            v.Budget = 64;
            v.Register(new VfxDef("bolt") { Duration = 0f });
            var bolts = new VfxBolts(v) { Speed = 10f };
            bolts.Fire("bolt.x", "hit.x", new VfxPoint(0f, 0f, 0f), new VfxPoint(5f, 0f, 0f));
            bolts.Tick(0.25f);
            Check(bolts.InFlight == 1 && v.LiveCount == 1, "a bolt is in flight before it arrives");
            bolts.Tick(0.3f);
            Check(bolts.InFlight == 0 && v.LiveCount == 1, "on arrival the bolt stops and its strike plays");
            v.StopAll();

            var origin = new VfxPoint(0f, 0f, 0f);
            var two = new List<VfxPoint> { new VfxPoint(10f, 0f, 0f), new VfxPoint(5f, 0f, 0f) };
            v.Register(new VfxDef("strike") { Duration = 1f });
            SpellShots.Launch(bolts, "ability.rapid_fire", origin, two);
            Check(bolts.InFlight == 5 && v.LiveCount == 1, "rapid fire queues five and sends one at once");
            for (int i = 0; i < 40; i++) bolts.Tick(0.05f);
            Check(bolts.InFlight == 0, "and all five arrive");
            v.StopAll();
            SpellShots.Launch(bolts, "ability.piercing_bolt", origin, two);
            Check(v.LiveCount == 1, "a piercing shot shows one bolt for two targets");
            bolts.Tick(0.6f);
            Check(bolts.InFlight == 1, "and strikes the nearer one first");
            bolts.Tick(0.6f);
            v.StopAll();
            SpellShots.Launch(bolts, "ability.bounce_shot", origin, two);
            Check(v.LiveCount == 1, "a bounce leaves for the second target only after the first");
            for (int i = 0; i < 40; i++) bolts.Tick(0.05f);
            Check(bolts.InFlight == 0, "and finishes");
            v.StopAll();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }
    }
}
