using System.Linq;
using GameUnity;
using Game.Combat;
using SceneSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using J = GameModel.JourneyToTheEndModel;
using Den = GameModel.DireWolfDenModel;
using Kit = Journey3DSceneBuilder;
using Plan = CastleDungeonLayout;
using Marker = MapsUnity.BuiltInMarker;

/// <summary>
/// Tools > Journey To The End > Build Castle Dungeon
/// Rebuilds BanyorpCastle as one greybox path under a "CastleDungeon" root: hub, up the west side, across the north,
/// down the east side, back to the hub, then the portal to Banyorp. Everything else in the scene except lights is
/// switched off, not deleted. Running it again replaces the CastleDungeon root only.
/// The braziers, lava channels and cooling stones each shut a gate until solved.
/// </summary>
public static partial class ChapterSceneBuilder
{
    const string DungeonRoot = "CastleDungeon";
    static Material wallMat, floorMat;

    // [MenuItem("Tools/Journey To The End/Build Castle Dungeon")]
    static void BuildCastleDungeon()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var s = EditorSceneManager.OpenScene(ScenesDir + "BanyorpCastle.unity", OpenSceneMode.Single);
        foreach (var top in s.GetRootGameObjects())
        {
            if (top.name == DungeonRoot) Object.DestroyImmediate(top);
            else
            {
                var sun = top.GetComponent<Light>();
                if (sun == null || sun.type != LightType.Directional) top.SetActive(false);
            }
        }

        npcMat = Kit.Mat("Dad", new Color(0.30f, 0.40f, 0.70f));
        padMat = Kit.Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
        enemyMat = Kit.Mat("Enemy", new Color(0.70f, 0.30f, 0.25f));
        bossMat = Kit.Mat("Boss", new Color(0.45f, 0.15f, 0.50f));
        wallMat = Kit.Mat("CastleStone", new Color(0.25f, 0.22f, 0.21f));
        floorMat = Kit.Mat("CastleFloor", new Color(0.42f, 0.36f, 0.32f));

        var root = new GameObject(DungeonRoot).transform;
        Shell(root);

        Area(root, SceneId.BanyorpCastle, new Vector3(0f, 0f, 55f), new Vector2(120f, 140f));
        NewSpawn(root, SpawnId.Default, At(0f, -6f));
        ReachPad(root, J.Location.BanyorpCastle.Value, J.Steps.TravelToCastle, At(0f, -2f), new Vector3(8f, 0.1f, 2f));

        // 1: the hub. Its east door is the way back, shut until Penelope is down.
        Respawning(root, "ember_imp", At(-7f, 5f), 12f, EnemyTier.Normal);
        Respawning(root, "cinder_guard", At(6f, 5f), 30f, EnemyTier.Normal);
        FlagDoor(root, "Door_HubEast", At(12.5f, 0f), false, J.Flags.CastleInnerOpen.ToString());

        // 2: braziers. The gate north stays shut until all five burn.
        PuzzleRoom<BrazierPuzzle>(root, "Braziers", Plan.Grotto, "castle_braziers",
            "Five braziers. Step on a rune to strike one, and its neighbours answer. The rune behind starts over.");
        FlagDoor(root, "Door_Braziers", At(-42f, 40f), true, "castle_braziers");
        Respawning(root, "ember_imp", At(Plan.Grotto.X - 6f, Plan.Grotto.Z + 4f), 12f, EnemyTier.Normal);
        Respawning(root, "ember_imp", At(Plan.Grotto.X + 6f, Plan.Grotto.Z + 4f), 12f, EnemyTier.Normal);

        // 3: Kiln Warden. The door north opens when it dies.
        var warden = new GameObject("KilnWarden").transform;
        warden.SetParent(root, false);
        Enemy(warden, "kiln_warden", At(Plan.WestSpan.X, Plan.WestSpan.Z), 60f);
        var wardenEnemy = warden.GetComponentInChildren<EnemyController3D>();
        wardenEnemy.tier = EnemyTier.MiniBoss;
        GuardDoor(root, "Door_WestSpan", At(-37f, 64f), true, wardenEnemy);

        // 4: lava redirect. The gate east opens when lava reaches the far basin.
        PuzzleRoom<LavaPuzzle>(root, "LavaChannels", Plan.Court, "castle_lava",
            "Step on a rune to turn its channel. Lead the lava from the west wall to the red basin.");
        FlagDoor(root, "Door_Lava", At(-19f, 82f), false, "castle_lava");

        // 5: the three elites the story counts.
        var elites = new GameObject("Elites");
        for (int i = 0; i < 3; i++)
            Enemy(elites.transform, J.EnemyKeys.BanyorpElite, At(Plan.Forge.X + (i - 1) * 4f, Plan.Forge.Z + 3f), 30f);
        Gated(root, J.Steps.DefeatElites, elites, false);
        FlagDoor(root, "Door_Forge", At(37f, 72f), true, J.Flags.CastleGateOpen.ToString());

        // 6: heat crossing, and the story's way-through pad past its gate.
        PuzzleRoom<CoolingStonesPuzzle>(root, "CoolingStones", Plan.EastSpan, "castle_stones",
            "Cross on the grey stones. Orange ones burn, and they change in a wave.");
        FlagDoor(root, "Door_Stones", At(42f, 44f), true, "castle_stones");
        ReachPad(root, J.Location.PenelopeChapel.Value, J.Steps.ReachChapel, At(42f, 40f), new Vector3(6f, 0.1f, 2f));

        // 7: Penelope.
        Boss(root, "Penelope", J.EnemyKeys.Penelope, J.Who.Penelope.Value, "penelope_1", J.Steps.DefeatPenelope,
             At(Plan.Chamber.X, Plan.Chamber.Z - 2f), 90f);

        // The portal and 8: Banyorp. The pantry stands on the porch, outside his room.
        var arrive = new GameObject("PortalArrival").transform;
        arrive.SetParent(root, false);
        arrive.position = At(0f, 88f) + Vector3.up * 0.1f;
        var disc = Kit.Prim(PrimitiveType.Cylinder, "Portal", root, At(0f, 5f) + Vector3.up * 0.05f, new Vector3(3f, 0.05f, 3f), padMat, false);
        var portal = disc.AddComponent<CastlePortal>();
        portal.flag = J.Flags.CastleInnerOpen.ToString();
        portal.target = arrive;

        ReachPad(root, J.Location.BanyorpThrone.Value, J.Steps.ReachThrone, At(0f, 93f), new Vector3(8f, 0.1f, 2f));
        var home = At(Plan.BossRoom.X, Plan.BossRoom.Z);
        Boss(root, "Banyorp", J.EnemyKeys.Banyorp, J.Who.Banyorp.Value, "banyorp_1", J.Steps.DefeatBanyorp, home, 150f);
        var banyorp = root.GetComponentsInChildren<EnemyController3D>(true).First(e => e.key == J.EnemyKeys.Banyorp);
        banyorp.gameObject.AddComponent<BossEncounter>().pantryOffset = At(0f, 91f) - home;

        var exit = Door(root, "ToOpenWorld", At(0f, 117f), SceneId.OpenWorld, SpawnId.FromEast);
        Marked(exit, Marker.Gate);
        Gated(root, Den.Steps.AfterBanyorp, exit, false);

        Dress(root);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log("Castle dungeon built in BanyorpCastle.");
    }

    static Vector3 At(float x, float z) { return new Vector3(x, 0f, z); }

    static void Shell(Transform root)
    {
        foreach (var f in Plan.Floors)
            Kit.Prim(PrimitiveType.Cube, "Floor_" + f.Name, root, new Vector3(f.X, -0.25f, f.Z),
                     new Vector3(f.X1 - f.X0, 0.5f, f.Z1 - f.Z0), floorMat, true);
        foreach (var w in Plan.Walls())
            Kit.Prim(PrimitiveType.Cube, w.Name, root, new Vector3(w.X, 1.5f, w.Z),
                     new Vector3(w.X1 - w.X0, 3f, w.Z1 - w.Z0), wallMat, true);
    }

    static void PuzzleRoom<T>(Transform root, string name, Plan.Rect room, string flag, string hint) where T : CastlePuzzle
    {
        var puzzle = new GameObject(name).AddComponent<T>();
        puzzle.transform.SetParent(root, false);
        puzzle.transform.position = At(room.X, room.Z);
        puzzle.flag = flag;
        puzzle.hint = hint;
    }

    static CastleDoor MakeDoor(Transform root, string name, Vector3 pos, bool eastWest)
    {
        var door = new GameObject(name).AddComponent<CastleDoor>();
        door.transform.SetParent(root, false);
        door.barrier = Kit.Prim(PrimitiveType.Cube, "Bars", door.transform, pos + Vector3.up * 1.5f,
            eastWest ? new Vector3(6f, 3f, 0.5f) : new Vector3(0.5f, 3f, 6f), bossMat, true);
        return door;
    }

    static void FlagDoor(Transform root, string name, Vector3 pos, bool eastWest, string flag)
    {
        MakeDoor(root, name, pos, eastWest).flag = flag;
    }

    static void GuardDoor(Transform root, string name, Vector3 pos, bool eastWest, params EnemyController3D[] guards)
    {
        MakeDoor(root, name, pos, eastWest).guards = guards;
    }

    static void Respawning(Transform root, string key, Vector3 pos, float health, EnemyTier tier)
    {
        var spot = new GameObject("Respawn_" + key).transform;
        spot.SetParent(root, false);
        spot.position = pos + Vector3.up * 0.05f;
        Enemy(spot, key, pos, health);
        var enemy = spot.GetComponentInChildren<EnemyController3D>();
        enemy.tier = tier;
        enemy.gameObject.SetActive(false);
        spot.gameObject.AddComponent<CastleRespawn>().template = enemy;
    }
}
