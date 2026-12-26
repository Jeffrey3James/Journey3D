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
        // One per den, A-01 to A-24.
        DenA01 = 11, DenA02 = 12, DenA03 = 13, DenA04 = 14, DenA05 = 15, DenA06 = 16,
        DenA07 = 17, DenA08 = 18, DenA09 = 19, DenA10 = 20, DenA11 = 21, DenA12 = 22,
        DenA13 = 23, DenA14 = 24, DenA15 = 25, DenA16 = 26, DenA17 = 27, DenA18 = 28,
        DenA19 = 29, DenA20 = 30, DenA21 = 31, DenA22 = 32, DenA23 = 33, DenA24 = 34,
        MainMenu = 35,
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
        // One per den, A-01 to A-24.
        FromDenA01 = 13, FromDenA02 = 14, FromDenA03 = 15, FromDenA04 = 16, FromDenA05 = 17, FromDenA06 = 18,
        FromDenA07 = 19, FromDenA08 = 20, FromDenA09 = 21, FromDenA10 = 22, FromDenA11 = 23, FromDenA12 = 24,
        FromDenA13 = 25, FromDenA14 = 26, FromDenA15 = 27, FromDenA16 = 28, FromDenA17 = 29, FromDenA18 = 30,
        FromDenA19 = 31, FromDenA20 = 32, FromDenA21 = 33, FromDenA22 = 34, FromDenA23 = 35, FromDenA24 = 36,
    }
}
