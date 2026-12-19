using System.Collections.Generic;

namespace Game.Progression
{
    /// <summary>
    /// The five branches of the Hemdawn Aura skill tree, in ring order (the last one wraps back to the first).
    /// The order IS the adjacency rule, so do not reorder it once saves exist (saves store the name, not the number).
    /// </summary>
    public enum AuraBranch
    {
        Dawnward = 0,
        Dawnshift = 1,
        Dawnreach = 2,
        Dawnforge = 3,
        Dawnbind = 4
    }

    /// <summary>
    /// Who can use which branch.
    /// Most people: their primary branch plus the two next to it on the ring (3 of 5).
    /// The anomaly (Dawnbreak, the player): no primary, so all 5.
    /// A primary of null means "anomaly".
    /// </summary>
    public static class AuraRing
    {
        public const int Count = 5;

        public static AuraBranch Next(AuraBranch b) { return (AuraBranch)(((int)b + 1) % Count); }

        public static AuraBranch Previous(AuraBranch b) { return (AuraBranch)(((int)b + Count - 1) % Count); }

        public static bool AreAdjacent(AuraBranch a, AuraBranch b) { return Next(a) == b || Previous(a) == b; }

        public static bool CanUse(AuraBranch? primary, AuraBranch branch)
        {
            if (!primary.HasValue) return true;
            return primary.Value == branch || AreAdjacent(primary.Value, branch);
        }

        public static List<AuraBranch> Usable(AuraBranch? primary)
        {
            var list = new List<AuraBranch>();
            for (int i = 0; i < Count; i++)
                if (CanUse(primary, (AuraBranch)i)) list.Add((AuraBranch)i);
            return list;
        }
    }
}
