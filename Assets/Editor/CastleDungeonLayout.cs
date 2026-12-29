using System.Collections.Generic;

/// <summary>
/// The plan of Banyorp's castle: eight halls on one path. Plain numbers in metres (x east, z north), no Unity types,
/// so it can be checked outside the editor. CastleDungeonBuilder turns it into floors and walls.
/// </summary>
public static class CastleDungeonLayout
{
    public struct Rect
    {
        public readonly string Name;
        public readonly int X0, Z0, X1, Z1;
        public Rect(string name, int x0, int z0, int x1, int z1) { Name = name; X0 = x0; Z0 = z0; X1 = x1; Z1 = z1; }
        public float X { get { return (X0 + X1) * 0.5f; } }
        public float Z { get { return (Z0 + Z1) * 0.5f; } }
        public bool Holds(int x, int z) { return x >= X0 && x < X1 && z >= Z0 && z < Z1; }
    }

    public static readonly Rect Hub = new Rect("EmberHub", -12, -9, 12, 9);
    public static readonly Rect Grotto = new Rect("WestGrotto", -53, 17, -31, 35);
    public static readonly Rect WestSpan = new Rect("WestSpan", -53, 45, -31, 63);
    public static readonly Rect Court = new Rect("NorthCourt", -42, 73, -20, 91);
    public static readonly Rect Forge = new Rect("NorthForge", 20, 73, 42, 91);
    public static readonly Rect EastSpan = new Rect("EastSpan", 31, 45, 53, 63);
    public static readonly Rect Chamber = new Rect("EastChamber", 31, 17, 53, 35);
    // The boss room is only reached by the portal. Its porch is "outside the room", where the pantry stands.
    public static readonly Rect Porch = new Rect("BossPorch", -4, 86, 4, 96);
    public static readonly Rect BossRoom = new Rect("BossRoom", -12, 96, 12, 120);

    public static readonly Rect[] Floors =
    {
        Hub, Grotto, WestSpan, Court, Forge, EastSpan, Chamber, Porch, BossRoom,
        new Rect("Hall_HubWest", -45, -3, -12, 3), new Rect("Hall_WestUp", -45, -3, -39, 17),
        new Rect("Hall_GrottoSpan", -45, 35, -39, 45),
        new Rect("Hall_SpanCourt", -40, 63, -34, 73),
        new Rect("Hall_North", -20, 79, 20, 85),
        new Rect("Hall_ForgeSpan", 34, 63, 40, 73),
        new Rect("Hall_SpanChamber", 39, 35, 45, 45),
        new Rect("Hall_EastDown", 39, -3, 45, 17), new Rect("Hall_HubEast", 12, -3, 45, 3)
    };

    public static bool IsFloor(int x, int z)
    {
        foreach (var r in Floors) if (r.Holds(x, z)) return true;
        return false;
    }

    /// <summary>A one metre thick wall around every floor edge, in straight runs.</summary>
    public static List<Rect> Walls()
    {
        var cells = new HashSet<(int, int)>();
        for (int x = -60; x <= 60; x++)
            for (int z = -15; z <= 125; z++)
                if (!IsFloor(x, z) && (IsFloor(x - 1, z) || IsFloor(x + 1, z) || IsFloor(x, z - 1) || IsFloor(x, z + 1) ||
                    IsFloor(x - 1, z - 1) || IsFloor(x + 1, z + 1) || IsFloor(x - 1, z + 1) || IsFloor(x + 1, z - 1)))
                    cells.Add((x, z));

        var walls = new List<Rect>();
        for (int z = -15; z <= 125; z++)          // runs east-west
            for (int x = -60; x <= 60; x++)
            {
                if (!cells.Contains((x, z)) || cells.Contains((x - 1, z))) continue;
                int end = x;
                while (cells.Contains((end, z))) end++;
                if (end - x > 1) walls.Add(new Rect("Wall", x, z, end, z + 1));
            }
        for (int x = -60; x <= 60; x++)           // then north-south, including single cells
            for (int z = -15; z <= 125; z++)
            {
                if (!Upright(cells, x, z) || Upright(cells, x, z - 1)) continue;
                int end = z;
                while (Upright(cells, x, end)) end++;
                walls.Add(new Rect("Wall", x, z, x + 1, end));
            }
        return walls;
    }

    // A wall cell no east-west run covers.
    static bool Upright(HashSet<(int, int)> cells, int x, int z)
    {
        return cells.Contains((x, z)) && !cells.Contains((x - 1, z)) && !cells.Contains((x + 1, z));
    }
}
