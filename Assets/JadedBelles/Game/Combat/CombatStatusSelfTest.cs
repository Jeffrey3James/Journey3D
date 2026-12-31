using System.Text;

using Game.Abilities;
using Game.Core;
using Game.Weapons;

namespace Game.Combat
{
    /// <summary>Checks that CombatantBase carries statuses correctly (time stop banks damage, death clears it). Ends with "ALL PASSED".</summary>
    public static class CombatStatusSelfTest
    {
        private sealed class Dummy : CombatantBase
        {
            public Dummy(int id, int team) : base(id, team) { }
            public override Vec2 Position { get { return Vec2.Zero; } }
            public override Vec2 Facing { get { return new Vec2(1, 0); } }
        }

        private static int _failures;
        private static StringBuilder _log;

        private static void Check(bool ok, string what)
        {
            if (!ok) _failures++;
            _log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        public static string Run()
        {
            _failures = 0;
            _log = new StringBuilder();

            var d = new Dummy(1, 1);
            float full = d.Health.Current;
            d.ApplyDamage(new DamageResult { Amount = 10f });
            Check(d.Health.Current == full - 10f, "normal damage applies at once");

            d.ApplyStatus(StatusIds.Stilled, 2f, 9);
            Check(d.IsStilled && d.MoveScale == 0f, "a combatant can be stilled");
            float before = d.Health.Current;
            d.ApplyDamage(new DamageResult { Amount = 25f });
            Check(d.Health.Current == before, "damage while stilled is banked");
            d.Tick(2.1f);
            Check(!d.IsStilled && System.Math.Abs(d.Health.Current - (before - 25f)) < 0.01f, "the bank lands when time resumes");

            var e = new Dummy(2, 1);
            e.ApplyStatus(StatusIds.Stilled, 5f, 9);
            e.ApplyDamage(new DamageResult { Amount = 5f });
            e.Health.Kill();
            Check(!e.IsStilled && e.Status.BankedDamage == 0f, "death clears the status and the bank");

            var f = new Dummy(3, 1);
            f.ApplyStatus(StatusIds.Braced, 3f, 0);
            Check(f.GetStat(StatId.Defense) >= 30f, "statuses touch the combatant's own stat sheet");
            f.Tick(3.1f);
            Check(f.GetStat(StatId.Defense) < 30f, "...and are removed again");

            var g = new Dummy(4, 1); var h = new Dummy(5, 1);
            var group = new System.Collections.Generic.List<ILinkable> { g, h };
            g.Link(group, 5f); h.Link(group, 5f);
            float hBefore = h.Health.Current;
            g.ApplyDamage(new DamageResult { Amount = 20f });
            Check(System.Math.Abs(h.Health.Current - (hBefore - 10f)) < 0.01f, "linked targets share half the damage");

            var i = new Dummy(6, 1);
            i.Stats.AddModifier("test", StatId.StillDefense, 100f, 0f);
            i.Tick(2.1f);
            float iBefore = i.Health.Current;
            i.ApplyDamage(new DamageResult { Amount = 20f });
            Check(System.Math.Abs(i.Health.Current - (iBefore - 10f)) < 0.01f, "standing still adds defense");

            var j = new Dummy(7, 1);
            j.Stats.AddModifier("test", StatId.ResBorrowedHurt, 1f, 0f);
            float jBefore = j.Health.Current;
            j.ApplyDamage(new DamageResult { Amount = 20f });
            Check(j.Health.Current == jBefore, "Borrowed Hurt delays the damage");
            j.Tick(3.1f);
            Check(System.Math.Abs(j.Health.Current - (jBefore - 15f)) < 0.5f, "...and lands it 25% lighter");

            var k = new Dummy(8, 1);
            k.Stats.AddModifier("test", StatId.LastLight, 1f, 0f);
            k.ApplyDamage(new DamageResult { Amount = 100000f });
            Check(k.IsAlive, "Last Light survives a lethal blow");
            k.ApplyDamage(new DamageResult { Amount = 100000f });
            Check(!k.IsAlive, "...but only once until it recharges");

            var m = new Dummy(9, 1);
            m.Stats.AddModifier("test", StatId.Undawning, 1f, 0f);
            m.ApplyDamage(new DamageResult { Amount = 100000f });
            Check(System.Math.Abs(m.Health.Current - m.Health.Max * 0.5f) < 1f, "UNDAWNING rises at half health");

            var guard = new ShieldGuard { RaiseDelay = 0f };
            guard.Tick(0.1f, true);
            guard.Break();
            Check(guard.Broken && !guard.TryBlock(new Vec2(0f, 0f), new Vec2(1f, 0f), new Vec2(1f, 0f), 5f), "a broken guard blocks nothing");

            var braced = new Dummy(10, 1);
            braced.ApplyStatus(StatusIds.Braced, 3f, 0);
            Check(!braced.CanBeShoved(8f), "Iron Stance holds against knockback");

            var rusty = new Dummy(11, 1);
            rusty.ApplyStatus(StatusIds.Sundered, 8f, 0);
            rusty.ApplyStatus(StatusIds.Sundered, 8f, 0);
            float wasRusty = rusty.Health.Current;
            rusty.ApplyDamage(new DamageResult { Amount = 10f, Type = DamageType.Magic });
            Check(System.Math.Abs(rusty.Health.Current - (wasRusty - 12f)) < 0.01f, "Corrosion stacks");

            var brittle = new Dummy(12, 1);
            brittle.ApplyStatus(StatusIds.Brittle, 3f, 0);
            float was = brittle.Health.Current;
            brittle.ApplyDamage(new DamageResult { Amount = 20f, Type = DamageType.Physical });
            Check(System.Math.Abs(brittle.Health.Current - (was - 25f)) < 0.01f, "Brittle takes more blunt damage");

            _log.AppendLine(_failures == 0 ? "ALL PASSED" : _failures + " FAILED");
            return _log.ToString();
        }
    }
}
