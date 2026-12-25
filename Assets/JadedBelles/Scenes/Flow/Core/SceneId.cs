namespace SceneSystem
{
    /// <summary>
    /// One entry per loadable area (overworld zone, dungeon, interior).
    /// Rename/extend to match your world. Never reorder after saves exist:
    /// values are serialized as ints, so only append new entries at the end.
    /// </summary>
    public enum SceneId
    {
        None = 0,
        Home = 1,
        OpenWorld = 2,
        DireWolfCave = 3,
        SimoneProperty = 4,
        BanyorpCastle = 5,
        Crypt_1 = 6,
        Chapter2 = 7,
        Chapter3 = 8,
        RegainSkojoldborgReach = 9,
        ReignOfGlory = 10,
    }

    /// <summary>
    /// A named arrival point inside a scene (matches a SpawnPoint marker in Unity).
    /// Each scene only needs to define the ones it uses.
    /// </summary>
    public enum SpawnId
    {
        None = 0,
        Default = 1,
        FromWest = 2,
        FromEast = 3,
        FromNorth = 4,
        FromSouth = 5,
        CavernEntrance = 6,
        CavernExit = 7,
        RavnholmCastle = 8,
        Wolfmoor = 9,
        Ironfjord = 10,
        Fjordgate = 11,
        WestGate = 12,
    }
}
