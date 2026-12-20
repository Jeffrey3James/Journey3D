using System;
using UnityEngine;

namespace Journey3D.Towns.EditorTools
{
    /// <summary>
    /// The twelve town layouts. Each one is a plain function over a TownKit, so you can read, tweak or copy it.
    /// Coordinates are metres, town centre at (0,0). +Z is "north".
    /// </summary>
    public static class TownLayouts
    {
        public sealed class Def
        {
            public string file, name, description;
            public Vector2 size;
            public int seed;
            public Action<TownKit> build;
        }

        static Vector3 V(float x, float z) { return new Vector3(x, 0f, z); }

        static readonly string[] Trees = { "Tree_01", "Tree_02", "Tree_03", "Bush_01", "Flowers_01" };
        static readonly string[] Pines = { "Tree_Pine_01", "Tree_Pine_02", "Tree_Pine_03" };
        static readonly string[] Dead = { "Tree_Dead_01", "Tree_Dead_02", "Tree_Dead_03" };

        public static readonly Def[] All =
        {
            new Def { file = "Town_01_Hollowmere", name = "Hollowmere", seed = 101, size = new Vector2(76, 76), build = Hollowmere,
                description = "Crossroads hamlet. Two roads cross at a monument; four open gates (N/S/E/W); inn, smithy and mayor's house near the crossing; no wall." },
            new Def { file = "Town_02_Ironhold", name = "Ironhold", seed = 202, size = new Vector2(70, 80), build = Ironhold,
                description = "Walled fort town. Curtain wall with four corner towers, a main gate (S) and a postern (N); keep, barracks and armoury inside." },
            new Def { file = "Town_03_Willowford", name = "Willowford", seed = 303, size = new Vector2(90, 80), build = Willowford,
                description = "Linear main-street town. One long east-west street of shops with a mill barn and an inn; gates W/E plus a footpath exit S." },
            new Def { file = "Town_04_Ringmoor", name = "Ringmoor", seed = 404, size = new Vector2(80, 80), build = Ringmoor,
                description = "Circular town. Houses ring a central plaza with a monument; four radial roads and four gates." },
            new Def { file = "Town_05_SaintVael", name = "Saint Vael", seed = 505, size = new Vector2(96, 112), build = SaintVael,
                description = "Cathedral town. A great nave with twin bell towers at the head of a long avenue, rectory, pilgrim inn and graveyard; gates S/E/W." },
            new Def { file = "Town_06_Brightstall", name = "Brightstall", seed = 606, size = new Vector2(96, 96), build = Brightstall,
                description = "Market town. A ring road around a stall-filled market square, guildhall to the north, inn to the west; gates S/E/W." },
            new Def { file = "Town_07_ZigzagPass", name = "Zigzag Pass", seed = 707, size = new Vector2(112, 100), build = ZigzagPass,
                description = "Switchback town. The road snakes through five legs lined with houses; lookout tower and wayside chapel; lower gate S, upper gate N, overlook exit E." },
            new Def { file = "Town_08_Greenfurrow", name = "Greenfurrow", seed = 808, size = new Vector2(100, 96), build = Greenfurrow,
                description = "Farm village. Scattered farmsteads with barns and fenced fields off a single lane; gates N/S plus a pasture exit E." },
            new Def { file = "Town_09_Ashenmoor", name = "Ashenmoor", seed = 909, size = new Vector2(90, 90), build = Ashenmoor,
                description = "Ruined town. Broken houses, a collapsed chapel, dead trees and a crumbling wall; broken gate S, scorched path N, collapsed tunnel W." },
            new Def { file = "Town_10_Pinewatch", name = "Pinewatch", seed = 1010, size = new Vector2(70, 70), build = Pinewatch,
                description = "Forest camp. Cabins around a campfire inside a low palisade, a watchtower and dense pines; trail gate S, ridge exit N." },
            new Def { file = "Town_11_Deepdelve", name = "Deepdelve", seed = 1111, size = new Vector2(84, 90), build = Deepdelve,
                description = "Mining camp. Headframe tower, bunkhouse, office and stockpiles on bare dirt; cart road S and a mine mouth N." },
            new Def { file = "Town_12_BanyorpKeepTown", name = "Banyorp Keep Town", seed = 1212, size = new Vector2(96, 110), build = KeepTown,
                description = "Castle town. Walled outer town to the south, a second wall and gatehouse into the inner ward with the keep, chapel and barracks; postern N." },
        };

        // ---------------------------------------------------------------- helpers

        static void Outskirts(TownKit k, float half, float inner, int count)
        {
            k.Scatter(Trees, count, half, half, inner, 2.5f, 0.8f, 1.3f);
        }

        // ---------------------------------------------------------------- 01 Hollowmere

        static void Hollowmere(TownKit k)
        {
            k.Ground("Grass", 44, 44);
            k.Road(V(-36, 0), V(36, 0));
            k.Road(V(0, -36), V(0, 36));
            k.Monument(0, 0, 1.3f);

            var inn = k.Bld("Inn", TownBuildingKind.Inn, 14, -10, 4, 3, TownKit.Face(14, -10, 0, -10), new BOpt { stories = 2, large = true });
            var mayor = k.Bld("MayorHouse", TownBuildingKind.House, -14, 11, 3, 3, TownKit.Face(-14, 11, 0, 11), new BOpt { stories = 2 });
            var smith = k.Bld("Smithy", TownBuildingKind.Smithy, 14, 11, 3, 2, TownKit.Face(14, 11, 0, 11), new BOpt { windows = 0.1f });

            k.Row("HouseEW_N", V(-34, 0), V(34, 0), 3.5f, -1, 2, 4, 2, 3, 1.5f, 0.25f);
            k.Row("HouseEW_S", V(-34, 0), V(34, 0), 3.5f, 1, 2, 4, 2, 3, 1.5f, 0.25f);
            k.Row("HouseNS_E", V(0, -34), V(0, 34), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.25f);
            k.Row("HouseNS_W", V(0, -34), V(0, 34), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0.25f);

            k.Gate("North", TownGateKind.Both, V(0, 35), V(0, 1), 5f, false);
            k.Gate("South", TownGateKind.Both, V(0, -35), V(0, -1), 5f, false);
            k.Gate("East", TownGateKind.Both, V(35, 0), V(1, 0), 5f, false);
            k.Gate("West", TownGateKind.Both, V(-35, 0), V(-1, 0), 5f, false);

            k.Anchor("Plaza", TownAnchorRole.Plaza, V(3, 3), "Crossroads next to the monument");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "The inn's front door");
            k.AnchorAtDoor("Mayor", TownAnchorRole.Mayor, mayor, "Mayor's door");
            k.AnchorAtDoor("Smith", TownAnchorRole.Smith, smith, "Smithy door");
            Outskirts(k, 44, 24, 60);
        }

        // ---------------------------------------------------------------- 02 Ironhold

        static void Ironhold(TownKit k)
        {
            k.Ground("Grass", 40, 44);
            k.DirtPatch(0, 0, 40, 40);
            k.Road(V(0, -40), V(0, 3));

            var to = new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, windows = 0.25f };
            k.Bld("TowerSW", TownBuildingKind.Tower, -22, -22, 2, 2, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, door = 2, windows = 0.25f });
            k.Bld("TowerSE", TownBuildingKind.Tower, 22, -22, 2, 2, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, door = 2, windows = 0.25f });
            k.Bld("TowerNW", TownBuildingKind.Tower, -22, 22, 2, 2, 0, to);
            k.Bld("TowerNE", TownBuildingKind.Tower, 22, 22, 2, 2, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, windows = 0.25f });

            k.WallRun(V(-22, -22), V(22, -22), "Wall_01", new[] { 22f }, 2.5f, false, true);
            k.WallRun(V(-22, 22), V(22, 22), "Wall_01", new[] { 22f }, 2.0f, false, true);
            k.WallRun(V(-22, -22), V(-22, 22), "Wall_01", null, 0f, false, false);
            k.WallRun(V(22, -22), V(22, 22), "Wall_01", null, 0f, false, false);

            var keep = k.Bld("Keep", TownBuildingKind.Keep, 0, 12, 6, 4, 0, new BOpt { stories = 2, roof = RoofKind.Flat, parapet = true, large = true, dbl = true, windows = 0.3f });
            var barW = k.Bld("BarracksW", TownBuildingKind.Barracks, -13, -8, 6, 2, TownKit.Face(-13, -8, 0, -8), new BOpt { door = 0 });
            var barE = k.Bld("BarracksE", TownBuildingKind.Barracks, 13, -8, 6, 2, TownKit.Face(13, -8, 0, -8), new BOpt { door = 0 });
            var arm = k.Bld("Armoury", TownBuildingKind.Smithy, -13, 6, 3, 2, TownKit.Face(-13, 6, 0, 6), new BOpt { windows = 0.1f });
            k.Bld("Stable", TownBuildingKind.Barn, 13, 3, 3, 3, TownKit.Face(13, 3, 0, 3), new BOpt { windows = 0.1f, large = true });

            k.Prop("Crate_01", -9, -2, 20, 1f); k.Prop("Barrel_Wood_01", -8, -3.5f, 0, 1f); k.Prop("Crate_01", 9, -3, 80, 1f);
            k.Prop("Sack_Stack_01", 8.5f, -1.5f, 0, 1f); k.Prop("Barrel_Wood_01", 10.5f, -3.4f, 0, 1f);

            k.Gate("MainGate", TownGateKind.Both, V(0, -22), V(0, -1), 5f, true);
            k.Gate("Postern", TownGateKind.ExitOnly, V(0, 22), V(0, 1), 4f, true);

            k.Anchor("GateGuard", TownAnchorRole.Guard, V(0, -17), "Guard post just inside the main gate");
            k.AnchorAtDoor("Keep", TownAnchorRole.Keep, keep, "Commander's door");
            k.AnchorAtDoor("BarracksW", TownAnchorRole.Barracks, barW, "West barracks");
            k.AnchorAtDoor("BarracksE", TownAnchorRole.Barracks, barE, "East barracks");
            k.AnchorAtDoor("Armoury", TownAnchorRole.Smith, arm, "Armoury");
            k.Anchor("Courtyard", TownAnchorRole.Plaza, V(0, 0), "Parade ground");
            k.Scatter(Trees, 40, 40, 44, 0f, 2.5f, 0.9f, 1.3f);
        }

        // ---------------------------------------------------------------- 03 Willowford

        static void Willowford(TownKit k)
        {
            k.Ground("Grass", 48, 42);
            k.Road(V(-42, 0), V(42, 0));
            k.Road(V(0, -36), V(0, -3));

            var inn = k.Bld("WillowInn", TownBuildingKind.Inn, 15, 9, 5, 3, TownKit.Face(15, 9, 15, 0), new BOpt { stories = 2, large = true });
            var mill = k.Bld("MillBarn", TownBuildingKind.Barn, -20, -10, 5, 4, TownKit.Face(-20, -10, -20, 0), new BOpt { large = true, dbl = true, windows = 0.1f });
            var elder = k.Bld("ElderHouse", TownBuildingKind.House, -12, 9, 3, 3, TownKit.Face(-12, 9, -12, 0), new BOpt { stories = 2 });

            k.Row("ShopN", V(-40, 0), V(40, 0), 3.5f, -1, 2, 5, 2, 4, 1.2f, 0.3f);
            k.Row("ShopS", V(-40, 0), V(40, 0), 3.5f, 1, 2, 5, 2, 4, 1.2f, 0.3f);
            k.Row("LaneE", V(0, -34), V(0, -3), 3.5f, 1, 2, 3, 2, 3, 1.2f, 0.1f);
            k.Row("LaneW", V(0, -34), V(0, -3), 3.5f, -1, 2, 3, 2, 3, 1.2f, 0.1f);

            k.Gate("Bridge", TownGateKind.Both, V(-41, 0), V(-1, 0), 5f, true);
            k.Gate("Highroad", TownGateKind.Both, V(41, 0), V(1, 0), 5f, true);
            k.Gate("Footpath", TownGateKind.ExitOnly, V(0, -36), V(0, -1), 4f, false);

            k.Anchor("Square", TownAnchorRole.Plaza, V(0, 3), "Where the footpath meets the main street");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "Inn door");
            k.AnchorAtDoor("Mill", TownAnchorRole.Storage, mill, "Mill barn door");
            k.AnchorAtDoor("Elder", TownAnchorRole.Elder, elder, "Elder's door");
            k.Scatter(Trees, 70, 48, 42, 0f, 2.5f, 0.9f, 1.4f);
        }

        // ---------------------------------------------------------------- 04 Ringmoor

        static void Ringmoor(TownKit k)
        {
            k.Ground("Grass", 44, 44);
            k.DirtPatch(0, 0, 14, 14);
            k.Road(V(8, 0), V(38, 0)); k.Road(V(-8, 0), V(-38, 0));
            k.Road(V(0, 8), V(0, 38)); k.Road(V(0, -8), V(0, -38));
            k.Monument(0, 0, 2f);
            k.Prop("Barrel_Wood_01", 5, 5, 0, 1f); k.Prop("Barrel_Wood_01", -5, -5, 0, 1f);
            k.Prop("Chair_01", 5, -5, 40, 1f); k.Prop("Chair_01", -5, 5, 220, 1f);

            Transform first = null, last = null;
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + 45f * i) * Mathf.Deg2Rad;
                float x = 18f * Mathf.Cos(a), z = 18f * Mathf.Sin(a);
                int cx = 3 + (i % 2), cz = 3;
                float yaw = TownKit.Face(x, z, 0, 0);
                if (!k.FreeFootprint(x, z, cx, cz, yaw, 0.2f)) continue;
                var b = k.Bld("RingHouse" + i, i == 5 ? TownBuildingKind.Inn : TownBuildingKind.House, x, z, cx, cz, yaw, new BOpt { stories = (i % 3 == 0) ? 2 : 1, large = i == 5 });
                if (first == null) first = b;
                if (i == 5) last = b;
            }
            for (int i = 0; i < 16; i++)
            {
                float a = (11.25f + 22.5f * i) * Mathf.Deg2Rad;
                float x = 29f * Mathf.Cos(a), z = 29f * Mathf.Sin(a);
                float yaw = TownKit.Face(x, z, 0, 0);
                if (!k.FreeFootprint(x, z, 2, 2, yaw, 0.5f)) continue;
                k.Bld("OuterHouse" + i, TownBuildingKind.House, x, z, 2, 2, yaw, new BOpt());
            }

            k.Gate("North", TownGateKind.Both, V(0, 38), V(0, 1), 5f, true);
            k.Gate("South", TownGateKind.Both, V(0, -38), V(0, -1), 5f, true);
            k.Gate("East", TownGateKind.Both, V(38, 0), V(1, 0), 5f, true);
            k.Gate("West", TownGateKind.Both, V(-38, 0), V(-1, 0), 5f, true);

            k.Anchor("Plaza", TownAnchorRole.Plaza, V(3, -3), "Beside the central monument");
            if (first != null) k.AnchorAtDoor("Mayor", TownAnchorRole.Mayor, first, "First ring house");
            if (last != null) k.AnchorAtDoor("Inn", TownAnchorRole.Inn, last, "The ring inn");
            Outskirts(k, 44, 34, 60);
        }

        // ---------------------------------------------------------------- 05 Saint Vael (cathedral)

        static void SaintVael(TownKit k)
        {
            k.Ground("Grass", 50, 58);
            k.Road(V(0, -48), V(0, 9));
            k.Road(V(-46, 8), V(46, 8));

            var nave = k.Bld("Cathedral", TownBuildingKind.Cathedral, 0, 26, 6, 10, 0, new BOpt { stories = 2, large = true, dbl = true, windows = 0.7f });
            k.Bld("BellTowerW", TownBuildingKind.Tower, -10, 16, 2, 2, 0, new BOpt { stories = 4, roof = RoofKind.Flat, parapet = true, windows = 0.5f });
            k.Bld("BellTowerE", TownBuildingKind.Tower, 10, 16, 2, 2, 0, new BOpt { stories = 4, roof = RoofKind.Flat, parapet = true, windows = 0.5f });
            k.Bld("Apse", TownBuildingKind.Cathedral, 0, 41.5f, 3, 2, 0, new BOpt { stories = 2, windows = 0.7f, door = 0 });

            var rect = k.Bld("Rectory", TownBuildingKind.House, 12, -4, 4, 3, TownKit.Face(12, -4, 0, -4), new BOpt { stories = 2 });
            var inn = k.Bld("PilgrimInn", TownBuildingKind.Inn, -13, -14, 4, 3, TownKit.Face(-13, -14, 0, -14), new BOpt { stories = 2, large = true });

            // graveyard east of the nave
            k.Reserve(new Rect(14, 18, 24, 22));
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    k.Monument(17 + i * 5f, 21 + j * 5f, 0.7f);

            k.Row("AvenueE", V(0, -46), V(0, 5), 3.5f, 1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("AvenueW", V(0, -46), V(0, 5), 3.5f, -1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("ForecourtS", V(-44, 8), V(-9, 8), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.2f);

            k.Gate("SouthGate", TownGateKind.Both, V(0, -47), V(0, -1), 6f, true);
            k.Gate("PilgrimGate", TownGateKind.Both, V(45, 8), V(1, 0), 5f, true);
            k.Gate("WestGate", TownGateKind.Both, V(-45, 8), V(-1, 0), 5f, true);

            k.AnchorAtDoor("Cathedral", TownAnchorRole.Church, nave, "Cathedral west door (main entrance)");
            k.AnchorAtDoor("Rectory", TownAnchorRole.Elder, rect, "Priest's house");
            k.AnchorAtDoor("PilgrimInn", TownAnchorRole.Inn, inn, "Pilgrim inn");
            k.Anchor("Forecourt", TownAnchorRole.Plaza, V(0, 6), "Square in front of the cathedral");
            k.Anchor("Graveyard", TownAnchorRole.Shrine, V(26, 30), "Middle of the graveyard");
            Outskirts(k, 50, 30, 70);
        }

        // ---------------------------------------------------------------- 06 Brightstall (market)

        static void Brightstall(TownKit k)
        {
            k.Ground("Grass", 50, 50);
            k.DirtPatch(0, 0, 28, 28);
            k.Road(V(-18, -18), V(18, -18)); k.Road(V(-18, 18), V(18, 18));
            k.Road(V(-18, -18), V(-18, 18)); k.Road(V(18, -18), V(18, 18));
            k.Road(V(0, -18), V(0, -44));
            k.Road(V(18, 0), V(44, 0)); k.Road(V(-18, 0), V(-44, 0));
            k.Monument(0, 0, 1.4f);

            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    if (i == 0 && j == 0) continue;
                    float sx = i * 8f, sz = j * 8f;
                    k.Stall("Stall_" + (i + 1) + "_" + (j + 1), sx, sz, TownKit.Face(sx, sz, 0, 0));
                }
            k.Prop("Crate_01", -11, 11, 15, 1f); k.Prop("Sack_Stack_01", 11, -11, 0, 1f); k.Prop("Barrel_Wood_01", 11, 11, 0, 1f); k.Prop("Barrel_Wood_01", -11, -11, 0, 1f);

            var guild = k.Bld("Guildhall", TownBuildingKind.House, 0, 28, 6, 4, 0f, new BOpt { stories = 2, large = true, dbl = true, door = 0 });
            var inn = k.Bld("MarketInn", TownBuildingKind.Inn, -32, 8, 4, 4, TownKit.Face(-32, 8, -18, 8), new BOpt { stories = 2, door = 0, large = true });

            k.Row("SouthRow", V(-18, -18), V(18, -18), 3.5f, 1, 2, 4, 2, 3, 1.3f, 0.3f);
            k.Row("EastRow", V(18, -18), V(18, 18), 3.5f, 1, 2, 3, 2, 3, 1.3f, 0.3f);
            k.Row("WestRow", V(-18, -18), V(-18, 18), 3.5f, -1, 2, 3, 2, 3, 1.3f, 0.3f);
            k.Row("NorthRow", V(-18, 18), V(18, 18), 3.5f, -1, 2, 3, 2, 3, 1.3f, 0.2f);
            k.Row("SouthRoad", V(0, -18), V(0, -42), 3.5f, 1, 2, 3, 2, 3, 1.3f, 0.2f);
            k.Row("SouthRoadW", V(0, -18), V(0, -42), 3.5f, -1, 2, 3, 2, 3, 1.3f, 0.2f);

            k.Gate("South", TownGateKind.Both, V(0, -44), V(0, -1), 5f, true);
            k.Gate("East", TownGateKind.Both, V(44, 0), V(1, 0), 5f, true);
            k.Gate("West", TownGateKind.Both, V(-44, 0), V(-1, 0), 5f, true);

            k.Anchor("MarketSquare", TownAnchorRole.Market, V(4, 4), "Centre of the market");
            k.AnchorAtDoor("Guildhall", TownAnchorRole.Mayor, guild, "Guildhall door");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "Market inn");
            k.Anchor("StallKeeper", TownAnchorRole.Market, V(-8, -4), "Spot behind the west stall");
            Outskirts(k, 50, 34, 60);
        }

        // ---------------------------------------------------------------- 07 Zigzag Pass

        static void ZigzagPass(TownKit k)
        {
            k.Ground("Grass", 56, 52);
            var chapel = k.Bld("WayChapel", TownBuildingKind.House, 0, 0, 4, 3, 0, new BOpt { stories = 2, large = true });
            k.Bld("Lookout", TownBuildingKind.Tower, 38, -22, 2, 2, 0, new BOpt { stories = 4, roof = RoofKind.Flat, parapet = true, door = 3, windows = 0.4f });

            k.Road(V(-30, -42), V(-30, -14));
            k.Road(V(-30, -14), V(30, -14));
            k.Road(V(30, -14), V(30, 14));
            k.Road(V(30, 14), V(-30, 14));
            k.Road(V(-30, 14), V(-30, 42));
            k.Road(V(30, -14), V(46, -14));

            k.Row("LegB_S", V(-28, -14), V(28, -14), 3.5f, 1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("LegB_N", V(-28, -14), V(28, -14), 3.5f, -1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("LegD_S", V(-28, 14), V(28, 14), 3.5f, 1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("LegD_N", V(-28, 14), V(28, 14), 3.5f, -1, 2, 4, 2, 3, 1.5f, 0.3f);
            k.Row("LegA_E", V(-30, -42), V(-30, -14), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.1f);
            k.Row("LegA_W", V(-30, -42), V(-30, -14), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0.1f);
            k.Row("LegC_E", V(30, -14), V(30, 14), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.1f);
            k.Row("LegE_E", V(-30, 14), V(-30, 42), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0.1f);
            k.Row("LegE_W", V(-30, 14), V(-30, 42), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0.1f);

            k.Gate("LowerGate", TownGateKind.Both, V(-30, -43), V(0, -1), 5f, true);
            k.Gate("UpperGate", TownGateKind.Both, V(-30, 43), V(0, 1), 5f, true);
            k.Gate("Overlook", TownGateKind.ExitOnly, V(47, -14), V(1, 0), 4f, false);

            k.AnchorAtDoor("WayChapel", TownAnchorRole.Church, chapel, "Wayside chapel in the middle of the switchbacks");
            k.Anchor("LowerBend", TownAnchorRole.Plaza, V(-26, -10), "First corner of the climb");
            k.Anchor("UpperBend", TownAnchorRole.Plaza, V(26, 10), "Third corner of the climb");
            k.Anchor("LookoutBase", TownAnchorRole.Guard, V(38, -17), "Foot of the lookout tower");
            Outskirts(k, 56, 8, 90);
        }

        // ---------------------------------------------------------------- 08 Greenfurrow (farms)

        static void Farm(TownKit k, string id, float fx, float fz, int side, bool first)
        {
            k.Road(V(0, fz), V(fx - side * 5f, fz));
            var house = k.Bld(id + "House", TownBuildingKind.House, fx, fz, 3, 3, TownKit.Face(fx, fz, 0, fz), new BOpt { stories = (fz > 0) ? 2 : 1 });
            k.Bld(id + "Barn", TownBuildingKind.Barn, fx + side * 10f, fz - 9f, 4, 6, TownKit.Face(fx + side * 10f, fz - 9f, fx + side * 10f, fz), new BOpt { large = true, dbl = true, windows = 0.05f });
            float cx = fx + side * 10f, cz = fz + 12f;
            k.DirtPatch(cx, cz, 14, 10);
            k.WallRun(V(cx - 7, cz - 5), V(cx + 7, cz - 5), "Wall_Half_01", null, 0f, false, false);
            k.WallRun(V(cx - 7, cz + 5), V(cx + 7, cz + 5), "Wall_Half_01", null, 0f, false, false);
            k.WallRun(V(cx - 7, cz - 5), V(cx - 7, cz + 5), "Wall_Half_01", side < 0 ? new[] { 5f } : null, 2f, false, false);
            k.WallRun(V(cx + 7, cz - 5), V(cx + 7, cz + 5), "Wall_Half_01", side > 0 ? new[] { 5f } : null, 2f, false, false);
            k.Prop("Sack_Stack_01", fx + side * 4.5f, fz - 3f, 0, 1f);
            k.Prop("Barrel_Wood_01", fx + side * 5.5f, fz - 3.3f, 0, 1f);
            k.AnchorAtDoor(id, first ? TownAnchorRole.Elder : TownAnchorRole.Farm, house, id + " farmhouse");
        }

        static void Greenfurrow(TownKit k)
        {
            k.Ground("Grass", 54, 52);
            k.Road(V(0, -46), V(0, 46));
            k.Road(V(0, -30), V(42, -30));

            Farm(k, "Farm1", -20, -26, -1, true);
            Farm(k, "Farm2", 20, -8, 1, false);
            Farm(k, "Farm3", -20, 8, -1, false);
            Farm(k, "Farm4", 20, 28, 1, false);
            k.Row("LaneW", V(0, 30), V(0, 44), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0f);

            k.Gate("SouthLane", TownGateKind.Both, V(0, -46), V(0, -1), 5f, false);
            k.Gate("NorthLane", TownGateKind.Both, V(0, 46), V(0, 1), 5f, false);
            k.Gate("Pasture", TownGateKind.ExitOnly, V(43, -30), V(1, 0), 4f, false);

            k.Anchor("Crossing", TownAnchorRole.Plaza, V(3, 0), "Centre of the lane");
            k.Anchor("Well", TownAnchorRole.Generic, V(4, 20), "Spot for a quest item or NPC by the lane");
            Outskirts(k, 54, 0, 100);
        }

        // ---------------------------------------------------------------- 09 Ashenmoor (ruins)

        static void Ashenmoor(TownKit k)
        {
            k.Ground("Dirt", 48, 48);
            k.Road(V(0, -40), V(0, 40));
            k.Road(V(-40, 12), V(0, 12));

            var chapel = k.Bld("ChapelRuin", TownBuildingKind.Ruin, 14, 22, 4, 6, 0, new BOpt { stories = 2, ruined = true, large = true });
            k.Monument(0, 0, 1.2f);

            k.Row("RuinE", V(0, -38), V(0, 38), 3.5f, 1, 2, 4, 2, 3, 1.5f, 0.2f, 0.75f);
            k.Row("RuinW", V(0, -38), V(0, 38), 3.5f, -1, 2, 4, 2, 3, 1.5f, 0.2f, 0.75f);
            k.Row("RuinLaneN", V(-38, 12), V(0, 12), 3.5f, -1, 2, 3, 2, 3, 1.5f, 0f, 0.8f);
            k.Row("RuinLaneS", V(-38, 12), V(0, 12), 3.5f, 1, 2, 3, 2, 3, 1.5f, 0f, 0.8f);

            k.WallRun(V(-40, -40), V(40, -40), "Wall_01", new[] { 40f }, 3f, true, true);
            k.WallRun(V(-40, 40), V(40, 40), "Wall_01", new[] { 40f }, 3f, true, true);
            k.WallRun(V(-40, -40), V(-40, 40), "Wall_01", new[] { 52f }, 3f, true, true);
            k.WallRun(V(40, -40), V(40, 40), "Wall_01", null, 0f, true, true);

            for (int i = 0; i < 14; i++)
            {
                float x = (float)(k.Rng.NextDouble() * 70 - 35), z = (float)(k.Rng.NextDouble() * 70 - 35);
                string[] p = { "Crate_01", "Barrel_Wood_01", "Sack_01", "Chest_01", "Skull_01" };
                k.Prop(p[k.Rng.Next(p.Length)], x, z, (float)k.Rng.NextDouble() * 360f, 1f);
            }

            k.Gate("BrokenGate", TownGateKind.Both, V(0, -40), V(0, -1), 6f, false);
            k.Gate("ScorchedPath", TownGateKind.Both, V(0, 40), V(0, 1), 6f, false);
            k.Gate("CollapsedTunnel", TownGateKind.ExitOnly, V(-40, 12), V(-1, 0), 5f, false);

            k.AnchorAtDoor("ChapelRuin", TownAnchorRole.Ruin, chapel, "Burnt-out chapel");
            k.Anchor("Ashes", TownAnchorRole.Plaza, V(4, 4), "Square around the cracked monument");
            k.Anchor("Survivor", TownAnchorRole.QuestGiver, V(-14, 15), "Hideout for a survivor NPC");
            k.Anchor("Hoard", TownAnchorRole.QuestTarget, V(26, -24), "Place for a hidden chest or clue");
            k.Scatter(Dead, 80, 48, 48, 6f, 2.5f, 0.8f, 1.3f);
        }

        // ---------------------------------------------------------------- 10 Pinewatch (forest camp)

        static void Pinewatch(TownKit k)
        {
            k.Ground("Grass", 36, 36);
            k.DirtPatch(0, 0, 22, 22);
            k.Road(V(0, -34), V(0, -6));

            k.Prop("Pot_01", 0, 0, 0, 1.4f);
            k.Prop("Chair_01", 2.4f, 0, 90, 1f); k.Prop("Chair_01", -2.4f, 0, 270, 1f);
            k.Prop("Chair_01", 0, 2.4f, 180, 1f); k.Prop("Chair_01", 0, -2.4f, 0, 1f);

            Transform lead = null;
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + 120f * i + 20f) * Mathf.Deg2Rad;
                float x = 9f * Mathf.Cos(a), z = 9f * Mathf.Sin(a);
                var b = k.Bld("Cabin" + (i + 1), TownBuildingKind.Hut, x, z, 3, 2, TownKit.Face(x, z, 0, 0), new BOpt { windows = 0.3f });
                if (lead == null) lead = b;
            }
            var tower = k.Bld("Watchtower", TownBuildingKind.Tower, -10, 12, 2, 2, TownKit.Face(-10, 12, 0, 0), new BOpt { stories = 4, roof = RoofKind.Flat, parapet = true, windows = 0.3f });

            k.WallRun(V(-17, -17), V(17, -17), "Wall_Half_01", new[] { 17f }, 2.5f, false, true);
            k.WallRun(V(-17, 17), V(17, 17), "Wall_Half_01", new[] { 17f }, 2.0f, false, true);
            k.WallRun(V(-17, -17), V(-17, 17), "Wall_Half_01", null, 0f, false, true);
            k.WallRun(V(17, -17), V(17, 17), "Wall_Half_01", null, 0f, false, true);

            k.Gate("Trail", TownGateKind.Both, V(0, -17), V(0, -1), 5f, false);
            k.Gate("Ridge", TownGateKind.ExitOnly, V(0, 17), V(0, 1), 4f, false);

            k.Anchor("Campfire", TownAnchorRole.Camp, V(0, 0), "Centre of the camp");
            if (lead != null) k.AnchorAtDoor("LeaderCabin", TownAnchorRole.Elder, lead, "Camp leader's cabin");
            k.AnchorAtDoor("Watchtower", TownAnchorRole.Guard, tower, "Foot of the watchtower");
            k.Scatter(Pines, 130, 36, 36, 20f, 2.2f, 0.8f, 1.3f);
        }

        // ---------------------------------------------------------------- 11 Deepdelve (mining camp)

        static void Deepdelve(TownKit k)
        {
            k.Ground("Dirt", 44, 48);
            k.Road(V(0, -44), V(0, 24));
            k.Road(V(0, 12), V(-8, 12));

            var head = k.Bld("Headframe", TownBuildingKind.Mineworks, -14, 14, 2, 2, TownKit.Face(-14, 14, -8, 12), new BOpt { stories = 5, roof = RoofKind.Flat, parapet = true, windows = 0.15f });
            var bunk = k.Bld("Bunkhouse", TownBuildingKind.Barracks, -16, -10, 7, 2, TownKit.Face(-16, -10, 0, -10), new BOpt { windows = 0.6f });
            var office = k.Bld("MineOffice", TownBuildingKind.House, 14, -6, 3, 3, TownKit.Face(14, -6, 0, -6), new BOpt { stories = 2 });
            k.Bld("AssayShed", TownBuildingKind.Hut, 14, 8, 3, 2, TownKit.Face(14, 8, 0, 8), new BOpt { windows = 0.1f });
            k.Bld("Cookhouse", TownBuildingKind.Hut, 14, -22, 3, 2, TownKit.Face(14, -22, 0, -22), new BOpt());

            // stockpile east of the road
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                {
                    string[] kinds = { "Crate_01", "Sack_Stack_01", "Barrel_Wood_01" };
                    k.Prop(kinds[(i + j) % 3], 20 + i * 2.2f, 18 + j * 2.4f, k.Rng.Next(4) * 90f, 1f);
                }

            // mine mouth: a heavy timber arch at the top of the road
            k.Gate("MineMouth", TownGateKind.Both, V(0, 30), V(0, 1), 7f, true);
            k.Gate("CartRoad", TownGateKind.Both, V(0, -44), V(0, -1), 5f, false);

            k.Anchor("Yard", TownAnchorRole.Plaza, V(4, 0), "Open ground by the road");
            k.AnchorAtDoor("Headframe", TownAnchorRole.Mine, head, "Foot of the headframe");
            k.AnchorAtDoor("Bunkhouse", TownAnchorRole.Home, bunk, "Miners' bunkhouse");
            k.AnchorAtDoor("Office", TownAnchorRole.Mayor, office, "Foreman's office");
            k.Anchor("MineEntrance", TownAnchorRole.Mine, V(0, 27), "Just outside the mine mouth gate");
            k.Anchor("Stockpile", TownAnchorRole.Storage, V(23, 20), "Crates and sacks");
            k.Scatter(Dead, 24, 44, 48, 12f, 2.5f, 0.7f, 1.1f);
        }

        // ---------------------------------------------------------------- 12 Banyorp Keep Town

        static void KeepTown(TownKit k)
        {
            k.Ground("Grass", 52, 58);
            k.Road(V(0, -52), V(0, 16));

            // inner ward (north)
            var keep = k.Bld("Keep", TownBuildingKind.Keep, 0, 28, 7, 5, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, large = true, dbl = true, windows = 0.25f });
            var chapel = k.Bld("Chapel", TownBuildingKind.House, -13, 12, 3, 4, TownKit.Face(-13, 12, 0, 12), new BOpt { stories = 2, large = true });
            var barr = k.Bld("Barracks", TownBuildingKind.Barracks, 13, 12, 4, 3, TownKit.Face(13, 12, 0, 12), new BOpt { windows = 0.5f });
            k.Bld("Armoury", TownBuildingKind.Smithy, 14, 24, 3, 3, TownKit.Face(14, 24, 0, 24), new BOpt { windows = 0.1f });
            k.Bld("Stables", TownBuildingKind.Barn, -14, 26, 4, 3, TownKit.Face(-14, 26, 0, 26), new BOpt { windows = 0.05f, large = true });

            foreach (var t in new[] { V(-22, 2), V(22, 2), V(-22, 40), V(22, 40) })
                k.Bld("InnerTower_" + t.x + "_" + t.z, TownBuildingKind.Tower, t.x, t.z, 2, 2, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, door = t.z > 20 ? 0 : 2, windows = 0.2f });
            foreach (var t in new[] { V(-30, -44), V(30, -44) })
                k.Bld("OuterTower_" + t.x, TownBuildingKind.Tower, t.x, t.z, 2, 2, 0, new BOpt { stories = 3, roof = RoofKind.Flat, parapet = true, door = 2, windows = 0.2f });

            // inner wall
            k.WallRun(V(-22, 2), V(22, 2), "Wall_01", new[] { 22f }, 3f, false, true);
            k.WallRun(V(-22, 40), V(22, 40), "Wall_01", new[] { 36f }, 1.5f, false, true);
            k.WallRun(V(-22, 2), V(-22, 40), "Wall_01", null, 0f, false, false);
            k.WallRun(V(22, 2), V(22, 40), "Wall_01", null, 0f, false, false);
            // outer wall
            k.WallRun(V(-30, -44), V(30, -44), "Wall_01", new[] { 30f }, 3.5f, false, true);
            k.WallRun(V(-30, -44), V(-30, 2), "Wall_01", null, 0f, false, false);
            k.WallRun(V(30, -44), V(30, 2), "Wall_01", null, 0f, false, false);
            k.WallRun(V(-30, 2), V(-22, 2), "Wall_01", null, 0f, false, false);
            k.WallRun(V(22, 2), V(30, 2), "Wall_01", null, 0f, false, false);

            var inn = k.Bld("KeepInn", TownBuildingKind.Inn, 14, -12, 4, 3, TownKit.Face(14, -12, 0, -12), new BOpt { stories = 2, large = true });
            k.Row("OuterE", V(0, -41), V(0, -2), 3.5f, 1, 2, 3, 2, 3, 1.4f, 0.3f);
            k.Row("OuterW", V(0, -41), V(0, -2), 3.5f, -1, 2, 3, 2, 3, 1.4f, 0.3f);

            k.Gate("OuterGate", TownGateKind.Both, V(0, -44), V(0, -1), 7f, true);
            k.Gate("InnerGate", TownGateKind.Both, V(0, 2), V(0, 1), 6f, true);
            k.Gate("Postern", TownGateKind.ExitOnly, V(14, 40), V(0, 1), 3f, true);

            k.Anchor("OuterSquare", TownAnchorRole.Plaza, V(0, -30), "Just inside the outer gate");
            k.Anchor("GateCourt", TownAnchorRole.Guard, V(0, -2), "Between the walls, below the inner gate");
            k.AnchorAtDoor("Keep", TownAnchorRole.Keep, keep, "Keep's great door");
            k.AnchorAtDoor("Chapel", TownAnchorRole.Church, chapel, "Castle chapel");
            k.AnchorAtDoor("Barracks", TownAnchorRole.Barracks, barr, "Barracks");
            k.AnchorAtDoor("Inn", TownAnchorRole.Inn, inn, "Inn in the outer town");
            k.Anchor("WardCourt", TownAnchorRole.Plaza, V(0, 12), "Courtyard in front of the keep");
            k.Scatter(Trees, 60, 52, 58, 0f, 2.5f, 0.9f, 1.3f);
        }
    }
}
