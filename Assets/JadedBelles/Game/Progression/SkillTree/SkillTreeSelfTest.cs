using System.Text;

using Game.Core;

namespace Game.Progression
{
    /// <summary>
    /// No test framework needed: call SkillTreeSelfTest.Run() from a console app or a Unity menu item and read the report.
    /// Ends with "ALL PASSED" when everything held. (Same style as GameCore.EngineSelfTest.)
    /// </summary>
    public static class SkillTreeSelfTest
    {
        private static int _failures;
        private static StringBuilder _log;

        private static void Check(bool ok, string what)
        {
            if (!ok) _failures++;
            _log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        private static LevelSystem Levels(int level, int points)
        {
            var l = new LevelSystem();
            l.Load(level, 0, points, 0);
            return l;
        }

        public static string Run()
        {
            _failures = 0;
            _log = new StringBuilder();

            RingTest();
            AnomalyTest();
            AffinityTest();
            GateTest();
            RefundTest();
            StatsAndAbilityTest();
            SaveTest();
            PrimaryChangeTest();
            ValidateTest();

            _log.AppendLine(_failures == 0 ? "ALL PASSED" : _failures + " FAILED");
            return _log.ToString();
        }

        private static void RingTest()
        {
            Check(AuraRing.AreAdjacent(AuraBranch.Dawnbind, AuraBranch.Dawnward), "ring wraps: Dawnbind sits next to Dawnward");
            Check(!AuraRing.AreAdjacent(AuraBranch.Dawnward, AuraBranch.Dawnreach), "Dawnward and Dawnreach are not adjacent");
            Check(AuraRing.Usable(AuraBranch.Dawnreach).Count == 3, "a normal affinity gets 3 branches");
            Check(AuraRing.Usable(null).Count == 5, "the anomaly gets all 5");

            // Carter = Dawnbind, Carson = Dawnreach: their branches overlap only at Dawnforge.
            int overlap = 0; AuraBranch shared = AuraBranch.Dawnward;
            for (int i = 0; i < AuraRing.Count; i++)
            {
                var b = (AuraBranch)i;
                if (AuraRing.CanUse(AuraBranch.Dawnbind, b) && AuraRing.CanUse(AuraBranch.Dawnreach, b)) { overlap++; shared = b; }
            }
            Check(overlap == 1 && shared == AuraBranch.Dawnforge, "the twins overlap at exactly Dawnforge");
        }

        private static void AnomalyTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var state = new SkillTreeState(tree, Levels(20, 30));   // Primary null = anomaly
            bool all = true;
            for (int b = 0; b < AuraRing.Count; b++)
                all &= state.Invest(PlaceholderDawnTree.Id((AuraBranch)b, 1));
            Check(all, "the anomaly can put points into all 5 branches");
        }

        private static void AffinityTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var state = new SkillTreeState(tree, Levels(20, 30));
            state.SetPrimary(AuraBranch.Dawnreach);
            Check(state.Invest(PlaceholderDawnTree.Id(AuraBranch.Dawnshift, 1)), "Dawnreach can use adjacent Dawnshift");
            Check(state.CanInvest(PlaceholderDawnTree.Id(AuraBranch.Dawnward, 1)) == SkillBlock.BranchLocked, "Dawnreach is locked out of Dawnward");
            Check(!state.Invest(PlaceholderDawnTree.Id(AuraBranch.Dawnbind, 1)), "Invest refuses a locked branch");
        }

        private static void GateTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var lv = Levels(5, 1);
            var state = new SkillTreeState(tree, lv);
            var core = PlaceholderDawnTree.Id(AuraBranch.Dawnforge, 1);
            var surge = PlaceholderDawnTree.Id(AuraBranch.Dawnforge, 2);
            var apex = PlaceholderDawnTree.Id(AuraBranch.Dawnforge, 3);

            Check(state.CanInvest(surge) == SkillBlock.PrereqMissing, "tier 2 is closed until Core is bought");
            Check(state.Invest(core) && lv.SkillPoints == 0, "buying a rank spends a skill point from the LevelSystem");
            Check(state.CanInvest(core) == SkillBlock.NotEnoughPoints, "no points left blocks the next rank");

            lv.Load(5, 0, 10, 0);
            Check(state.CanInvest(surge) == SkillBlock.PrereqMissing, "Core rank 1 is not enough for Surge (needs rank 2)");
            state.Invest(core);
            Check(state.RankOf(core) == 2, "Core is now rank 2");
            Check(state.CanInvest(surge) == SkillBlock.None, "and Core's 2 points meet Surge's branch-points gate, so Surge opens");
            state.Invest(surge); state.Invest(surge);
            Check(state.CanInvest(apex) == SkillBlock.LevelTooLow, "Apex needs level 10, player is level 5");
            lv.Load(10, 0, 10, 0);
            Check(state.CanInvest(apex) == SkillBlock.None, "at level 10 with Surge maxed, Apex opens");
            Check(state.Invest(apex) && state.HasAbility("ability.Dawnforge"), "Apex unlocks its ability");
        }

        private static void RefundTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var lv = Levels(20, 20);
            var state = new SkillTreeState(tree, lv);
            var core = PlaceholderDawnTree.Id(AuraBranch.Dawnward, 1);
            var surge = PlaceholderDawnTree.Id(AuraBranch.Dawnward, 2);
            state.Invest(core); state.Invest(core); state.Invest(core);
            state.Invest(surge);
            int before = lv.SkillPoints;

            Check(state.Refund(core) && state.RankOf(core) == 2, "refunding Core 3 to 2 is fine (Surge only needs 2)");
            Check(!state.CanRefund(core), "Core 2 to 1 is blocked while Surge depends on it");
            Check(state.Refund(surge) && state.Refund(core), "after Surge goes back, Core can drop again");
            Check(lv.SkillPoints > before, "refunds return points to the LevelSystem");

            state.RespecAll();
            Check(state.PointsSpent == 0 && lv.SkillPoints == 20, "RespecAll gives every point back");
        }

        private static void StatsAndAbilityTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var stats = new StatSheet();
            stats.SetBase(StatId.Attack, 10f);
            var state = new SkillTreeState(tree, Levels(20, 20), stats);
            var core = PlaceholderDawnTree.Id(AuraBranch.Dawnforge, 1);
            state.Invest(core); state.Invest(core);
            Check(System.Math.Abs(stats.GetStat(StatId.Attack) - 14f) < 0.001f, "2 ranks of +2 Attack: 10 -> 14");
            state.Refund(core);
            Check(System.Math.Abs(stats.GetStat(StatId.Attack) - 12f) < 0.001f, "refund takes the bonus back off");
            state.RespecAll();
            Check(System.Math.Abs(stats.GetStat(StatId.Attack) - 10f) < 0.001f, "respec clears all modifiers");
        }

        private static void SaveTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var a = new SkillTreeState(tree, Levels(20, 20));
            a.SetPrimary(AuraBranch.Dawnbind);
            a.Invest(PlaceholderDawnTree.Id(AuraBranch.Dawnbind, 1));
            a.Invest(PlaceholderDawnTree.Id(AuraBranch.Dawnbind, 1));
            var save = a.ToSave();

            var b = new SkillTreeState(tree, Levels(20, 18));
            int dropped = b.Load(save);
            Check(dropped == 0 && b.Primary == AuraBranch.Dawnbind && b.RankOf(PlaceholderDawnTree.Id(AuraBranch.Dawnbind, 1)) == 2 && b.PointsSpent == 2, "save round-trips affinity, ranks and points spent");

            save.Ranks.Add(new SkillRankSave { Id = "Gone.Skill", Rank = 1 });
            Check(new SkillTreeState(tree, Levels(20, 0)).Load(save) == 1, "a removed skill in an old save is skipped and counted, not a crash");

            var anomaly = new SkillTreeState(tree, Levels(1, 0));
            anomaly.Load(new SkillTreeSave());
            Check(!anomaly.Primary.HasValue, "empty primary loads as the anomaly");
        }

        private static void PrimaryChangeTest()
        {
            var tree = PlaceholderDawnTree.Build();
            var state = new SkillTreeState(tree, Levels(20, 20));
            state.Invest(PlaceholderDawnTree.Id(AuraBranch.Dawnward, 1));
            Check(!state.SetPrimary(AuraBranch.Dawnreach), "cannot switch to an affinity that cannot use branches you already bought");
            Check(state.SetPrimary(AuraBranch.Dawnbind), "can switch to one that still covers them");
            state.RespecAll();
            Check(state.SetPrimary(AuraBranch.Dawnreach), "after a respec any affinity is allowed");
        }

        private static void ValidateTest()
        {
            Check(PlaceholderDawnTree.Build().Validate().Count == 0, "the placeholder tree validates clean");

            var bad = new SkillTreeDef();
            var a = new SkillNodeDef { Id = new SkillId("a"), Branch = AuraBranch.Dawnward };
            var b = new SkillNodeDef { Id = new SkillId("b"), Branch = AuraBranch.Dawnward };
            a.Prerequisites.Add(new SkillPrereq(b.Id));
            b.Prerequisites.Add(new SkillPrereq(a.Id));
            bad.Add(a).Add(b);
            Check(bad.Validate().Count > 0, "Validate catches a prerequisite loop");

            var missing = new SkillTreeDef();
            var c = new SkillNodeDef { Id = new SkillId("c"), Branch = AuraBranch.Dawnward };
            c.Prerequisites.Add(new SkillPrereq(new SkillId("nope")));
            missing.Add(c);
            Check(missing.Validate().Count == 1, "Validate catches a prerequisite that does not exist");
        }
    }
}
