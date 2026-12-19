using Game.Core;

namespace Game.Progression
{
    /// <summary>
    /// PLACEHOLDER content so the skill tree has something to run on. The structure is real (3 tiers per branch,
    /// each gated by the one before and by points in the branch); every name, number and stat is a stand-in.
    /// Replace with the real tree (code or ScriptableObjects feeding SkillTreeDef), then delete this file.
    /// </summary>
    public static class PlaceholderDawnTree
    {
        public static SkillId Id(AuraBranch branch, int tier)
        {
            string[] tierNames = { "Core", "Surge", "Apex" };
            return new SkillId(branch + "." + tierNames[tier - 1]);
        }

        private static StatId StatFor(AuraBranch branch)
        {
            switch (branch)
            {
                case AuraBranch.Dawnward: return StatId.Defense;
                case AuraBranch.Dawnshift: return StatId.Speed;
                case AuraBranch.Dawnreach: return StatId.CritChance;
                case AuraBranch.Dawnforge: return StatId.Attack;
                default: return StatId.Mana;
            }
        }

        public static SkillTreeDef Build()
        {
            var tree = new SkillTreeDef();
            for (int b = 0; b < AuraRing.Count; b++)
            {
                var branch = (AuraBranch)b;
                var stat = StatFor(branch);

                var core = new SkillNodeDef { Id = Id(branch, 1), Branch = branch, Name = branch + " Core", MaxRank = 3, CostPerRank = 1, UiTier = 1, UiSlot = 0 };
                core.Effects.Add(new SkillStatEffect(stat, 2f));
                tree.Add(core);

                var surge = new SkillNodeDef { Id = Id(branch, 2), Branch = branch, Name = branch + " Surge", MaxRank = 2, CostPerRank = 1, RequiredBranchPoints = 2, UiTier = 2, UiSlot = 0 };
                surge.Prerequisites.Add(new SkillPrereq(core.Id, 2));
                surge.Effects.Add(new SkillStatEffect(stat, 0f, 5f));
                tree.Add(surge);

                var apex = new SkillNodeDef { Id = Id(branch, 3), Branch = branch, Name = branch + " Apex", MaxRank = 1, CostPerRank = 2, RequiredLevel = 10, RequiredBranchPoints = 4, AbilityId = "ability." + branch, UiTier = 3, UiSlot = 0 };
                apex.Prerequisites.Add(new SkillPrereq(surge.Id, 2));
                tree.Add(apex);
            }
            return tree;
        }
    }
}
