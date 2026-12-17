using System;
using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace JadedBelles.AI
{
    /// <summary>
    /// No test framework needed: call BrainSelfTest.Run() (Tools > Engine > Run self-tests does) and read the report.
    /// Ends with "ALL PASSED" when everything held.
    /// </summary>
    public static class BrainSelfTest
    {
        const float Dt = 0.05f;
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

            WanderTest();
            PatrolTest();
            FollowTest();
            FleeTest();
            AttackTest();
            EnemyTest();
            PhaseTest();
            StationaryTest();
            FactoryTest();

            log.AppendLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
            return log.ToString();
        }

        static BrainContext Ctx(float x, float y)
        {
            return new BrainContext
            {
                Position = new Vec2(x, y),
                Home = new Vec2(x, y),
                Facing = new Vec2(1f, 0f),
                DeltaTime = Dt,
                Random = new Random(7)
            };
        }

        static BrainCommand Step(AIBrain b, BrainContext c)
        {
            var cmd = b.Think(c);
            c.Position = c.Position + cmd.Move * c.DeltaTime;
            c.Time += c.DeltaTime;
            if (cmd.Face.SqrLength > 0f) c.Facing = cmd.Face;
            return cmd;
        }

        static void Target(BrainContext c, float x, float y) { c.HasTarget = true; c.TargetPosition = new Vec2(x, y); }

        static void WanderTest()
        {
            log.AppendLine("wander brain");
            var c = Ctx(0f, 0f);
            var b = new WanderBrain { Radius = 3f, MoveSpeed = 2f, PauseMin = 0.2f, PauseMax = 0.4f };
            float maxDist = 0f, path = 0f;
            for (int i = 0; i < 1200; i++)
            {
                var before = c.Position;
                Step(b, c);
                path += Vec2.Distance(before, c.Position);
                maxDist = Math.Max(maxDist, c.Position.Length);
            }
            Check(path > 5f, "it actually walks around");
            Check(maxDist <= 3.3f, "it stays within its radius of home");
        }

        static void PatrolTest()
        {
            log.AppendLine("patrol brain");
            var c = Ctx(0f, 0f);
            var b = new PatrolBrain { MoveSpeed = 4f, WaitAtPoint = 0.1f };
            b.Waypoints.Add(new Vec2(5f, 0f));
            b.Waypoints.Add(new Vec2(5f, 5f));
            b.Waypoints.Add(new Vec2(0f, 5f));

            var seq = new List<int>();
            int last = -1;
            for (int i = 0; i < 1200; i++)
            {
                Step(b, c);
                for (int w = 0; w < 3; w++)
                {
                    if (Vec2.Distance(c.Position, b.Waypoints[w]) < 0.3f && last != w) { seq.Add(w); last = w; }
                }
            }
            Check(seq.Count >= 6, "it keeps walking the route");
            Check(seq.Count >= 4 && seq[0] == 0 && seq[1] == 1 && seq[2] == 2 && seq[3] == 0, "it visits the points in order and loops");

            var c2 = Ctx(0f, 0f);
            var pp = new PatrolBrain { MoveSpeed = 4f, WaitAtPoint = 0f, PingPong = true };
            pp.Waypoints.Add(new Vec2(4f, 0f));
            pp.Waypoints.Add(new Vec2(8f, 0f));
            pp.Waypoints.Add(new Vec2(12f, 0f));
            var order = new List<int>();
            last = -1;
            for (int i = 0; i < 1200; i++)
            {
                Step(pp, c2);
                for (int w = 0; w < 3; w++)
                    if (Vec2.Distance(c2.Position, pp.Waypoints[w]) < 0.3f && last != w) { order.Add(w); last = w; }
            }
            Check(order.Count >= 6 && order[0] == 0 && order[1] == 1 && order[2] == 2 && order[3] == 1 && order[4] == 0, "ping-pong walks there and back");

            var empty = new PatrolBrain();
            Check(Step(empty, Ctx(0f, 0f)).Move.SqrLength == 0f, "no waypoints = stands still");
        }

        static void FollowTest()
        {
            log.AppendLine("follow brain");
            var c = Ctx(0f, 0f);
            var b = new FollowBrain { MoveSpeed = 3f, StopDistance = 2f, ResumeDistance = 2.6f, CatchUpDistance = 6f, CatchUpMultiplier = 2f };

            Check(Step(b, c).Move.SqrLength == 0f, "no target = stands still");

            Target(c, 10f, 0f);
            var first = Step(b, c);
            Check(first.Move.Length > 5.5f, "far behind: it hurries");

            for (int i = 0; i < 400; i++) Step(b, c);
            float d = Vec2.Distance(c.Position, c.TargetPosition);
            Check(d <= 2.05f && d >= 1.8f, "it settles at its follow distance");

            Target(c, c.Position.X + 2.3f, c.Position.Y);
            Check(Step(b, c).Move.SqrLength == 0f, "inside the resume distance it does not twitch after the target");

            Target(c, c.Position.X + 3.2f, c.Position.Y);
            Check(Step(b, c).Move.X > 0f, "past the resume distance it follows again");

            var far = new FollowBrain { MaxFollowDistance = 5f };
            var cf = Ctx(0f, 0f);
            Target(cf, 20f, 0f);
            Check(Step(far, cf).Move.SqrLength == 0f, "beyond its max follow distance it gives up");
        }

        static void FleeTest()
        {
            log.AppendLine("flee brain");
            var c = Ctx(0f, 0f);
            var b = new FleeBrain { MoveSpeed = 2f, FleeRadius = 5f, SafeDistance = 8f };
            Target(c, 9f, 0f);
            Check(Step(b, c).Move.SqrLength == 0f, "a distant target does not scare it");

            Target(c, 3f, 0f);
            Check(Step(b, c).Move.X < 0f, "a close target makes it run the other way");

            for (int i = 0; i < 400; i++) Step(b, c);
            Check(Vec2.Distance(c.Position, c.TargetPosition) >= 8f && !b.IsFleeing, "it runs until it is safe, then stops");
        }

        static void AttackTest()
        {
            log.AppendLine("attack brain");
            var c = Ctx(0f, 0f);
            var b = new AttackBrain { AttackRange = 1.1f, MoveSpeed = 2f };
            Target(c, 5f, 0f);
            var first = Step(b, c);
            Check(!first.Attack && first.Move.X > 0f, "out of range: it closes in without attacking");

            bool attacked = false;
            for (int i = 0; i < 100; i++) { var cmd = Step(b, c); if (cmd.Attack) attacked = true; }
            var now = Step(b, c);
            Check(attacked && now.Attack && now.Move.SqrLength == 0f, "in range: it stands and attacks");
            Check(now.Aim.X > 0.99f, "and aims at the target");

            var d = Ctx(0f, 0f);
            var delayed = new AttackBrain { AttackRange = 1.1f, AttackDelay = 0.3f };
            Target(d, 0.5f, 0f);
            Check(!Step(delayed, d).Attack, "wind-up: the first frame in range does not swing");
            bool swung = false;
            for (int i = 0; i < 8; i++) if (Step(delayed, d).Attack) swung = true;
            Check(swung, "but it swings once the wind-up has passed");

            var r = Ctx(0f, 0f);
            var ranged = new AttackBrain { AttackRange = 8f, PreferredDistance = 5f, Tolerance = 0.5f, MoveSpeed = 2f };
            Target(r, 3f, 0f);
            var close = Step(ranged, r);
            Check(close.Move.X < 0f && close.Attack, "ranged: too close, it backs off and still shoots");
            var r2 = Ctx(0f, 0f);
            Target(r2, 9f, 0f);
            var far = Step(ranged, r2);
            Check(far.Move.X > 0f && !far.Attack, "ranged: too far, it closes in and holds fire");
        }

        static void EnemyTest()
        {
            log.AppendLine("enemy brain");
            var c = Ctx(0f, 0f);
            var e = new EnemyBrain { AggroRange = 6f, LoseAggroRange = 9f, LeashRange = 0f, ReactionTime = 0f };
            ((AttackBrain)e.Combat).MoveSpeed = 3f;
            int changes = 0;
            e.StateChanged += delegate (EnemyState a, EnemyState b) { changes++; };

            Target(c, 20f, 0f);
            Step(e, c);
            Check(e.State == EnemyState.Idle, "a far target leaves it idle");

            Target(c, 5f, 0f);
            Step(e, c);
            Check(e.State == EnemyState.Combat && changes == 1, "a target inside aggro range starts a fight");

            bool attacked = false;
            for (int i = 0; i < 100; i++) if (Step(e, c).Attack) attacked = true;
            Check(attacked, "it chases and attacks");

            Target(c, 30f, 0f);
            Step(e, c);
            Check(e.State == EnemyState.Returning, "a target that gets away makes it head home");
            for (int i = 0; i < 1000 && e.State != EnemyState.Idle; i++) Step(e, c);
            Check(e.State == EnemyState.Idle && Vec2.Distance(c.Position, c.Home) < 0.5f, "it gets home and goes back to idling");

            // leash
            var lc = Ctx(0f, 0f);
            var leashed = new EnemyBrain { AggroRange = 40f, LoseAggroRange = 60f, LeashRange = 10f, LeashCooldown = 5f };
            ((AttackBrain)leashed.Combat).MoveSpeed = 3f;
            Target(lc, 25f, 0f);
            bool sawReturn = false;
            float farthest = 0f;
            int arrived = -1;
            for (int i = 0; i < 400; i++)
            {
                Step(leashed, lc);
                farthest = Math.Max(farthest, lc.Position.X);
                if (leashed.State == EnemyState.Returning) sawReturn = true;
                if (sawReturn && leashed.State == EnemyState.Idle) { arrived = i; break; }
            }
            Check(sawReturn && farthest < 11f && arrived >= 0, "the leash stops it chasing past its limit and it walks home");
            for (int i = 0; i < 40; i++) Step(leashed, lc);
            Check(leashed.State == EnemyState.Idle, "then it ignores you for a while instead of ping-ponging at the leash edge");

            // provoke
            var pc = Ctx(0f, 0f);
            var pe = new EnemyBrain { AggroRange = 6f, LoseAggroRange = 12f, Idle = new PatrolBrain() };
            Target(pc, 8f, 0f);
            Step(pe, pc);
            Check(pe.State == EnemyState.Idle, "outside aggro range it ignores you");
            pe.Provoke();
            Step(pe, pc);
            Check(pe.State == EnemyState.Combat, "but when hurt it fights back");

            // reaction time
            var rc = Ctx(0f, 0f);
            var re = new EnemyBrain { AggroRange = 6f, ReactionTime = 0.5f, Idle = new PatrolBrain() };
            Target(rc, 5f, 0f);
            for (int i = 0; i < 4; i++) Step(re, rc);
            Check(re.State == EnemyState.Idle, "reaction time: it does not react instantly");
            for (int i = 0; i < 12; i++) Step(re, rc);
            Check(re.State == EnemyState.Combat, "reaction time: then it does");

            // flee at low health
            var fc = Ctx(0f, 0f);
            var fe = new EnemyBrain { AggroRange = 6f, FleeBelowHealth = 0.25f };
            fc.SelfHealth01 = 0.2f;
            Target(fc, 3f, 0f);
            var cmd1 = Step(fe, fc);
            Check(fe.State == EnemyState.Fleeing && cmd1.Move.X < 0f, "badly hurt: it runs away");
            float maxD = 0f;
            for (int i = 0; i < 400 && fe.State == EnemyState.Fleeing; i++)
            {
                Step(fe, fc);
                maxD = Math.Max(maxD, Vec2.Distance(fc.Position, fc.TargetPosition));
            }
            Check(maxD >= 8f && fe.State != EnemyState.Fleeing, "and keeps running until it is safe");

            // custom parts
            var pat = new PatrolBrain { MoveSpeed = 4f };
            pat.Waypoints.Add(new Vec2(5f, 0f));
            pat.Waypoints.Add(new Vec2(5f, 5f));
            var pe2 = new EnemyBrain { Idle = pat };
            var pcx = Ctx(0f, 0f);
            Step(pe2, pcx);
            Check(pcx.Position.X > 0f, "the idle brain can be swapped for a patrol");
        }

        static void PhaseTest()
        {
            log.AppendLine("enemy phases (Elite / MiniBoss / Boss)");

            // Plain fight first: melee reach 1, walks at 2. Rage (below 60%): reach 3, runs 1.5x. Last stand (below 30%): same fight, 2x.
            Func<EnemyBrain> make = () =>
            {
                var b = new EnemyBrain { AggroRange = 10f, LoseAggroRange = 12f, LeashRange = 0f, ReactionTime = 0f };
                b.Combat = new AttackBrain { AttackRange = 1f, MoveSpeed = 2f };
                b.Phases.Add(new EnemyPhase { Name = "Rage", EnterBelowHealth = 0.6f, SpeedMultiplier = 1.5f, Combat = new AttackBrain { AttackRange = 3f, MoveSpeed = 2f } });
                b.Phases.Add(new EnemyPhase { Name = "Last stand", EnterBelowHealth = 0.3f, SpeedMultiplier = 2f, Combat = null });
                return b;
            };

            var brain = make();
            var changes = new List<int>();
            brain.PhaseChanged += i => changes.Add(i);

            var c = Ctx(0f, 0f);
            Target(c, 2f, 0f);
            var first = Step(brain, c);
            Check(brain.PhaseIndex == -1 && changes.Count == 0, "full health: no phase has started");
            Check(!first.Attack && first.Move.X > 0f, "full health: reach is 1, so at distance 2 it walks closer instead of swinging");

            c.SelfHealth01 = 0.5f;
            var rage = Step(brain, c);
            Check(brain.PhaseIndex == 0 && changes.Count == 1 && changes[0] == 0, "at 50% the Rage phase starts, once");
            Check(rage.Attack, "Rage: its reach is 3, so it now swings from distance 2");

            Step(brain, c); Step(brain, c);
            Check(changes.Count == 1, "staying at 50% does not start the phase again");

            var far = Ctx(0f, 0f);
            Target(far, 8f, 0f);
            far.SelfHealth01 = 0.5f;
            var r2 = make(); Step(r2, far);   // fresh brain, dropped straight into Rage
            far.Position = new Vec2(0f, 0f);
            var run = Step(r2, far);
            Check(Math.Abs(run.Move.Length - 3f) < 0.01f, "Rage: it chases at 2 x 1.5 = 3 units per second (got " + run.Move.Length + ")");

            c.SelfHealth01 = 0.2f;
            Step(brain, c);
            Check(brain.PhaseIndex == 1 && changes.Count == 2 && changes[1] == 1, "at 20% the Last stand phase starts");
            Check(brain.Combat is AttackBrain && ((AttackBrain)brain.Combat).AttackRange == 3f, "a phase with no Combat keeps the previous phase's fight");

            c.SelfHealth01 = 1f;
            Step(brain, c);
            Check(brain.PhaseIndex == 1 && changes.Count == 2, "healing back to full does not undo a phase");

            // A fight that skips straight past a phase: health goes from full to 10% in one hit.
            var jump = make();
            var jc = Ctx(0f, 0f);
            Target(jc, 2f, 0f);
            Step(jump, jc);
            jc.SelfHealth01 = 0.1f;
            Step(jump, jc);
            Check(jump.PhaseIndex == 1, "a big hit lands it in the deepest phase it has reached");

            // Restart (what a parent brain, or a pooled respawn, does) puts everything back.
            var plainCombat = new AttackBrain();
            var reset = new EnemyBrain { Combat = plainCombat };
            reset.Phases.Add(new EnemyPhase { EnterBelowHealth = 0.5f, Combat = new AttackBrain(), SpeedMultiplier = 2f });
            var rc = Ctx(0f, 0f);
            Target(rc, 2f, 0f);
            rc.SelfHealth01 = 0.4f;
            Step(reset, rc);
            Check(reset.PhaseIndex == 0 && !ReferenceEquals(reset.Combat, plainCombat), "the phase swapped the Combat brain");
            reset.Restart();
            Check(reset.PhaseIndex == -1 && ReferenceEquals(reset.Combat, plainCombat), "Restart goes back to phase -1 and the original Combat brain");

            // Empty and null phases are harmless.
            var odd = new EnemyBrain();
            odd.Phases.Add(null);
            var oc = Ctx(0f, 0f);
            Target(oc, 2f, 0f);
            oc.SelfHealth01 = 0.1f;
            Step(odd, oc);
            Check(odd.PhaseIndex == -1, "a null phase entry is skipped");
        }

        static void StationaryTest()
        {
            log.AppendLine("stationary brain");
            var c = Ctx(3f, 4f);
            var b = new StationaryBrain();
            Check(Step(b, c).Move.SqrLength == 0f, "no target: it stays put");
            Target(c, 5f, 4f);
            var near = Step(b, c);
            Check(near.Move.SqrLength == 0f && !near.Attack && near.Face.SqrLength == 0f, "a target nearby changes nothing by default");

            var look = new StationaryBrain { FaceTarget = true, FaceRange = 4f };
            var lc = Ctx(0f, 0f);
            Target(lc, 3f, 0f);
            var seen = Step(look, lc);
            Check(seen.Face.X > 0.99f && seen.Move.SqrLength == 0f, "face-target: it turns to look but never moves");
            Target(lc, 9f, 0f);
            Check(Step(look, lc).Face.SqrLength == 0f, "face-target: out of range it ignores you");

            var heavy = Ctx(0f, 0f);
            for (int i = 0; i < 200; i++) Step(look, heavy);
            Check(heavy.Position.SqrLength == 0f, "it never drifts");
        }

        static void FactoryTest()
        {
            log.AppendLine("brain factory");
            Check(BrainFactory.Create(BrainType.Enemy) is EnemyBrain, "Enemy builds an EnemyBrain");
            Check(BrainFactory.Create(BrainType.Follow) is FollowBrain, "Follow builds a FollowBrain");
            Check(BrainFactory.Create(BrainType.Attack) is AttackBrain, "Attack builds an AttackBrain");
            Check(BrainFactory.Create(BrainType.Wander) is WanderBrain, "Wander builds a WanderBrain");
            Check(BrainFactory.Create(BrainType.Patrol) is PatrolBrain, "Patrol builds a PatrolBrain");
            Check(BrainFactory.Create(BrainType.Flee) is FleeBrain, "Flee builds a FleeBrain");
            Check(BrainFactory.Create(BrainType.Stationary) is StationaryBrain, "Stationary builds a StationaryBrain");
        }
    }
}
