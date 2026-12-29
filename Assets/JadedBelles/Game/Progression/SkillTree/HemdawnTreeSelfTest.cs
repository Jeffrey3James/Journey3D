using System.Collections.Generic;
using System.Text;

namespace Game.Progression
{
    /// <summary>Checks the Hemdawn importer and its tier gates. Ends with "ALL PASSED". Uses a hand-built copy of the data's shape.</summary>
    public static class HemdawnTreeSelfTest
    {
        private static int _failures;
        private static StringBuilder _log;

        private static void Check(bool ok, string what)
        {
            if (!ok) _failures++;
            _log.AppendLine((ok ? "  ok   " : "  FAIL ") + what);
        }

        public static string NodeId(AuraBranch b, int index)
        {
            return b.ToString().ToLowerInvariant() + "_" + index.ToString("00");
        }

        /// <summary>The same shape as hemdawn_skill_tree.json: 5 branches, 50 nodes each, node 50 the pinnacle.</summary>
        public static HemdawnTreeData SyntheticData()
        {
            var data = new HemdawnTreeData();
            for (int b = 0; b < AuraRing.Count; b++)
            {
                var branch = (AuraBranch)b;
                var bd = new HemdawnBranchData { branch = branch.ToString(), pinnacle = "Pinnacle " + branch };
                for (int i = 1; i <= 50; i++)
                    bd.nodes.Add(new HemdawnNodeData
                    {
                        id = NodeId(branch, i), index = i, tier = (i - 1) / 10 + 1,
                        name = branch + " " + i, effect = "does something",
                        type = i == 50 ? "Pinnacle" : (i % 2 == 0 ? "Active" : "Buff")
                    });
                data.branches.Add(bd);
            }
            return data;
        }

        private static SkillTreeState State(SkillTreeDef tree, int points)
        {
            var lv = new LevelSystem(); lv.Load(50, 0, points, 0);
            return new SkillTreeState(tree, lv);   // no primary: the anomaly, all branches open
        }

        private static bool Buy(SkillTreeState s, AuraBranch b, int from, int to)
        {
            bool all = true;
            for (int i = from; i <= to; i++) all &= s.Invest(new SkillId(NodeId(b, i)));
            return all;
        }

        private static SkillId Id(AuraBranch b, int i) { return new SkillId(NodeId(b, i)); }

        public static string Run()
        {
            _failures = 0;
            _log = new StringBuilder();

            ImportTest();
            GateTest();
            PinnacleTest();
            RefundTest();
            BadDataTest();
            ComingSoonTest();

            _log.AppendLine(_failures == 0 ? "ALL PASSED" : _failures + " FAILED");
            return _log.ToString();
        }

        private static void ComingSoonTest()
        {
            var tree = HemdawnTreeImporter.Import(SyntheticData()).Tree;
            var d = AuraBranch.Dawnbind;
            var actives = new HashSet<string>();
            for (int i = 2; i <= 10; i += 2) actives.Add(NodeId(d, i));   // 5 of tier I, leaving 5 to buy
            Check(ComingSoonLock.Apply(tree, actives) == 5, "unbuilt actives are locked");

            var s = State(tree, 50);
            Check(s.CanInvest(Id(d, 2)) == SkillBlock.ComingSoon, "a locked node can't be bought");
            for (int i = 1; i <= 9; i += 2) s.Invest(Id(d, i));
            Check(s.CanInvest(Id(d, 11)) == SkillBlock.None, "the gate drops to what is left, so tier II still opens");
        }

        private static void ImportTest()
        {
            var links = new Dictionary<string, string> { { "dawnbind_50", "ability.x" } };
            var r = HemdawnTreeImporter.Import(SyntheticData(), links);
            Check(r.Ok, "synthetic data imports" + (r.Ok ? "" : ": " + r.Errors[0]));
            if (!r.Ok) return;
            Check(r.Tree.Nodes.Count == 250, "250 nodes");
            for (int b = 0; b < AuraRing.Count; b++)
                Check(r.Tree.InBranch((AuraBranch)b).Count == 50, "50 nodes in " + (AuraBranch)b);
            Check(r.Tree.Get(Id(AuraBranch.Dawnbind, 50)).AbilityId == "ability.x" && r.AbilitiesLinked == 1, "an ability link lands on its node");
            Check(r.Tree.Get(Id(AuraBranch.Dawnbind, 1)).GateRanks == 0, "tier I nodes have no gate");
            Check(r.Tree.Get(Id(AuraBranch.Dawnbind, 11)).GateRanks == 6, "tier II nodes need 6 from tier I");
            Check(r.Tree.Get(Id(AuraBranch.Dawnbind, 50)).GateRanks == 8, "the pinnacle needs 8 from tier V");
            Check(r.ActivesWithoutAbility > 0 && r.Notes.Count == 1, "unlinked actives are reported, not hidden");
        }

        private static void GateTest()
        {
            var tree = HemdawnTreeImporter.Import(SyntheticData()).Tree;
            var d = AuraBranch.Dawnbind;
            var s = State(tree, 300);

            Check(s.CanInvest(Id(d, 11)) == SkillBlock.PrereqMissing, "tier II is shut at the start");
            Buy(s, d, 1, 5);
            Check(s.CanInvest(Id(d, 11)) != SkillBlock.None, "5 of tier I is not enough");
            Buy(s, d, 6, 6);
            Check(s.CanInvest(Id(d, 11)) == SkillBlock.None, "6 of tier I opens tier II");

            // No skipping: points in tier I and II must not open tier IV without 6 of tier III.
            Buy(s, d, 7, 10); Buy(s, d, 11, 20);          // 10 + 10 bought
            Buy(s, d, 21, 24);                            // only 4 of tier III
            Check(s.CanInvest(Id(d, 31)) != SkillBlock.None, "4 of tier III does not open tier IV, however many points are in the branch");
            Buy(s, d, 25, 26);
            Check(s.CanInvest(Id(d, 31)) == SkillBlock.None, "6 of tier III opens tier IV");

            // Another branch is untouched by this one's progress.
            Check(s.CanInvest(Id(AuraBranch.Dawnward, 11)) != SkillBlock.None, "gates are per branch");
        }

        private static void PinnacleTest()
        {
            var tree = HemdawnTreeImporter.Import(SyntheticData()).Tree;
            var d = AuraBranch.Dawnbind;
            var s = State(tree, 300);
            Buy(s, d, 1, 49 - 2);   // tiers I-IV complete plus 7 of tier V's nine regular nodes... see below
            // 1..47 bought: tier V has 41..47 = 7 nodes
            Check(s.CanInvest(Id(d, 50)) != SkillBlock.None, "7 of tier V does not open the pinnacle");
            Buy(s, d, 48, 48);
            Check(s.CanInvest(Id(d, 50)) == SkillBlock.None, "8 of tier V opens the pinnacle");
            Check(s.Invest(Id(d, 50)), "the pinnacle can be bought");
            Check(!s.CanRefund(Id(d, 41)), "pinnacle bought: tier V cannot drop below 8 (the pinnacle does not count itself)");
            Buy(s, d, 49, 49);
            Check(s.CanRefund(Id(d, 41)), "...but with a 9th it can");
        }

        private static void RefundTest()
        {
            var tree = HemdawnTreeImporter.Import(SyntheticData()).Tree;
            var d = AuraBranch.Dawnreach;
            var s = State(tree, 100);
            Buy(s, d, 1, 6); s.Invest(Id(d, 11));
            Check(!s.CanRefund(Id(d, 3)), "cannot refund a tier I node while it holds a tier II node open");
            Check(s.Refund(Id(d, 11)) && s.CanRefund(Id(d, 3)), "refund the tier II node first, then tier I is free to go");
            s.RespecAll();
            Check(s.PointsSpent == 0 && s.CanInvest(Id(d, 11)) != SkillBlock.None, "respec closes the gates again");
        }

        private static void BadDataTest()
        {
            var data = SyntheticData();
            data.branches[0].nodes.RemoveAt(10);
            Check(!HemdawnTreeImporter.Import(data).Ok, "a branch with 49 nodes is rejected");

            data = SyntheticData();
            data.branches[1].nodes[3].id = data.branches[1].nodes[2].id;
            Check(!HemdawnTreeImporter.Import(data).Ok, "duplicate ids are rejected");

            data = SyntheticData();
            data.branches[2].branch = "Dawnbreak";
            Check(!HemdawnTreeImporter.Import(data).Ok, "an unknown branch name is rejected");

            data = SyntheticData();
            data.branches.RemoveAt(4);
            Check(!HemdawnTreeImporter.Import(data).Ok, "a missing branch is rejected");

            var links = new Dictionary<string, string> { { "nope_01", "ability.x" } };
            Check(!HemdawnTreeImporter.Import(SyntheticData(), links).Ok, "a link to a node that does not exist is rejected");
            Check(!HemdawnTreeImporter.Import(null).Ok, "no data is rejected");
        }
    }
}
