using System.IO;
using GameUnity;
using JadedBelles.AI;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using J = GameModel.JourneyToTheEndModel;
using S = GameModel.SkojoldborgModel;
using Quest = GameModel.QuestId;
using Kit = Journey3DSceneBuilder;

/// <summary>
/// Tools > Journey To The End > Chapters
/// Build: makes a greybox zone scene for a chapter in Assets/Scenes/Chapters and registers it with Bootstrap's scene loader.
/// Play: opens Bootstrap, presses Play and travels to that zone. Engine, player, camera and UI all come from Bootstrap.
/// Stations run north from the spawn point in story order. Grey pads stand in for places, puzzles and minigames.
/// </summary>
public static partial class ChapterSceneBuilder
{
    const string Dir = "Assets/Scenes/Chapters";
    const string Bootstrap = "Assets/Scenes/Bootstrap.unity";
    const string Menu = "Tools/Journey To The End/Chapters/";

    static float z;                      // where the next station goes
    static Material npcMat, padMat, enemyMat, bossMat;

    // ------------------------------------------------------------------ chapters

    // [MenuItem(Menu + "Build Chapter 2")]
    static void Chapter2()
    {
        if (!Begin(SceneId.Chapter2, J.Steps.Chapter2, 110f)) return;

        Pad(J.Steps.TravelToCapital, "Reach", J.Location.BanditPass.Value);
        // bandit_ambush starts itself. In real play SceneTransitionOnCutscene starts simone_wake; here the step does.
        Gate(J.Steps.SimoneWake, null, false, J.CutsceneIds.SimoneWake);

        // Sparring twins: their own key, so beating one can't count, and they leave after the scripted loss.
        var spar = Gate(J.Steps.SparLoss, Group("SparTwins"), true);
        Enemy(spar, "spar_twin", new Vector3(-2f, 0f, z), 500f);
        Enemy(spar, "spar_twin", new Vector3(2f, 0f, z), 500f);
        new GameObject("ScriptedLoss").AddComponent<ScriptedLoss>();
        z += 8f;

        Orb(J.Who.OrbDawnward.Value, J.Steps.OrbDawnward, -8f);
        Orb(J.Who.OrbDawnshift.Value, J.Steps.OrbDawnshift, -4f);
        Orb(J.Who.OrbDawnreach.Value, J.Steps.OrbDawnreach, 0f);
        Orb(J.Who.OrbDawnforge.Value, J.Steps.OrbDawnforge, 4f);
        Orb(J.Who.OrbDawnbind.Value, J.Steps.OrbDawnbind, 8f);
        z += 8f;

        Enemy(Gate(J.Steps.BeatCarter, Group("Carter")), J.EnemyKeys.Carter, new Vector3(-3f, 0f, z), 60f);
        Enemy(Gate(J.Steps.BeatCarson, Group("Carson")), J.EnemyKeys.Carson, new Vector3(3f, 0f, z), 60f);
        z += 10f;

        Npc(J.Who.Simone.Value, "Simone", "simone_1", J.Steps.TalkSimoneHideout, 0f);
        End();
    }

    // [MenuItem(Menu + "Build Chapter 3")]
    static void Chapter3()
    {
        if (!Begin(SceneId.Chapter3, J.Steps.Chapter3, 80f)) return;

        Pad(J.Steps.TravelToCastle, "Reach", J.Location.BanyorpCastle.Value);
        Fight(J.Steps.DefeatElites, J.EnemyKeys.BanyorpElite, 3, 30f);
        Pad(J.Steps.ReachChapel, "Reach", J.Location.PenelopeChapel.Value);
        Fight(J.Steps.DefeatPenelope, J.EnemyKeys.Penelope, 1, 90f);
        Pad(J.Steps.ReachThrone, "Reach", J.Location.BanyorpThrone.Value);
        Fight(J.Steps.DefeatBanyorp, J.EnemyKeys.Banyorp, 1, 150f);
        // The choice is the banyorp_aftermath conversation, which interrupts by itself.
        End();
    }

    // [MenuItem(Menu + "Build Regain Skojoldborg Reach")]
    static void RegainReach()
    {
        // Starts at the library: the opening (home, Jedburg, the camp) is played in the open world.
        if (!Begin(SceneId.RegainSkojoldborgReach, S.Steps.LibraryPuzzles, 180f)) return;

        // 1.1 The library: three puzzles for the key, walked past patrols.
        Check(4f, 0f);
        Wall(-12f, 30f, 0.6f, 44f);
        Wall(12f, 30f, 0.6f, 44f);
        Wall(-7f, 19f, 10f, 0.6f);      // either side of the stacks door
        Wall(7f, 19f, 10f, 0.6f);
        Wall(-8.4f, 29.5f, 7.2f, 5.8f);   // either side of the rolling cases
        Wall(8.4f, 29.5f, 7.2f, 5.8f);

        var library = Group("Library");
        Puzzle(library.transform, ReachPuzzle.Books, "library", 0f, 14f);
        Puzzle(library.transform, ReachPuzzle.Stacks, "library", 0f, 27f);
        Puzzle(library.transform, ReachPuzzle.Lamps, "library", 0f, 43f);
        Gate(S.Steps.LibraryPuzzles, library);

        var patrols = Group("Patrols");
        Patrol(patrols.transform, -9f, 22f, 18f);
        Patrol(patrols.transform, 9f, 37f, -18f);
        Patrol(patrols.transform, -9f, 48f, 18f);
        Gate(S.Steps.LibraryPuzzles, patrols, true);

        // 1.2 The atrium. Its pantry (built by Mary's fight) sits just before it.
        Check(53f, 0f);
        const float atrium = 68f;
        z = atrium;
        Fight(S.Steps.ClearAtrium, S.EnemyKeys.AtriumGuard, 1, 30f);   // PLACEHOLDER count: "to decide"

        var captain = Group("Captain Thornyell");
        var thornyell = Enemy(captain.transform, S.EnemyKeys.Thornyell, new Vector3(0f, 0f, atrium + 5f), 90f);
        thornyell.gameObject.AddComponent<Retreater>().line = "Thornyell retreats: \"Mary will finish you!\"";
        Gate(S.Steps.DefeatThornyell, captain);

        z = atrium + 10f;
        Pad(new Quest("sk_gate"), "Story", "skojoldborg_gate");
        Npc(S.Who.Christian.Value, "Christian", "christian_towers", S.Steps.TalkChristianTowers, 0f);
        Check(atrium + 12f, 3f);

        // 1.3 The towers. Signal, Prison and Granary side by side (any order); Weather behind them.
        Tower(0, -13f, 92f, ReachPuzzle.Bells, ReachPuzzle.Beacon);
        Tower(1, 0f, 92f, ReachPuzzle.Levers, ReachPuzzle.Captives);
        Tower(2, 13f, 92f, ReachPuzzle.GrainLift, ReachPuzzle.Chutes);
        Tower(3, 0f, 134f, ReachPuzzle.Vanes, ReachPuzzle.FogCubes);

        // 1.4 Mary cuts the player off back in the atrium.
        var fogger = Group("Mary the Fogger");
        var mary = Enemy(fogger.transform, S.EnemyKeys.Mary, new Vector3(0f, 0f, atrium), 200f);
        mary.weaponId = Game.Combat.EnemyWeapons.TitanCleave;   // simple, big attacks
        Gate(S.Steps.DefeatMary, fogger);
        End();
    }

    static void Tower(int t, float x, float at, ReachPuzzle puzzleIn, ReachPuzzle puzzleOut)
    {
        string key = "tower_" + (t + 1);
        var first = Group(key + "_in");
        Puzzle(first.transform, puzzleIn, key + "_in", x, at);
        Gate(S.Steps.TowerPuzzleIn[t], first);

        var fight = Group(key + "_squad");
        fight.transform.position = new Vector3(x, 0f, at + 13f);
        fight.AddComponent<TowerSquadFight>().tower = t;
        Gate(S.Steps.TowerElites[t], fight);

        var last = Group(key + "_out");
        Puzzle(last.transform, puzzleOut, key + "_out", x, at + 24f);
        Gate(S.Steps.TowerPuzzleOut[t], last);
        Check(at + 29f, x);
    }

    static void Puzzle(Transform parent, ReachPuzzle kind, string key, float x, float at)
    {
        var go = new GameObject(kind.ToString());
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, 0f, at);
        var puzzle = go.AddComponent<SkojoldborgPuzzle>();
        puzzle.kind = kind;
        puzzle.eventKey = key;
    }

    static void Patrol(Transform parent, float x, float at, float walk)
    {
        var go = new GameObject("LibraryGuard");
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, 1f, at);
        Kit.Prim(PrimitiveType.Capsule, "Body", go.transform, Vector3.zero, new Vector3(0.8f, 1f, 0.8f), npcMat, false);
        go.AddComponent<SightPatrol>().travel = new Vector3(walk, 0f, 0f);
    }

    static void Check(float at, float x)
    {
        new GameObject("Checkpoint").AddComponent<Checkpoint>().transform.position = new Vector3(x, 0.05f, at);
    }

    static void Wall(float x, float at, float width, float depth)
    {
        Kit.Prim(PrimitiveType.Cube, "Wall", null, new Vector3(x, 1.5f, at), new Vector3(width, 3f, depth), padMat, true);
    }

    // [MenuItem(Menu + "Build Reign of Glory")]
    static void ReignOfGlory()
    {
        if (!Begin(SceneId.ReignOfGlory, S.Steps.ReignOfGlory, 140f)) return;

        Npc(S.Who.Jedburg.Value, "Jedburg", "jedburg_feast_walk", S.Steps.FeastWalk, 0f);
        z += 8f;
        // The letter interrupts by itself.
        Pad(S.Steps.EnterStormfang, "Reach", S.Location.StormfangCity.Value);
        Pad(S.Steps.BurnFoodBank, S.StoryEvents.Sabotage, "food_bank", -5f, false);
        Pad(S.Steps.FeedHorses, S.StoryEvents.Sabotage, "stable", 5f, false);
        z += 8f;
        Pad(S.Steps.ReachArmory, "Reach", S.Location.Armory.Value);
        Pad(S.Steps.CaptureArmory, S.StoryEvents.Survive, "armory");
        Pad(S.Steps.LockpickManifest, S.StoryEvents.Puzzle, "lockpick_manifest");

        for (int i = 0; i < S.MunitionsCacheCount; i++)
            Pad(S.Steps.DestroyMunitions, S.StoryEvents.Munitions, S.StoryEvents.CacheDestroyed, (i % 4 - 1.5f) * 4f, false, i / 4 * 4f);
        z += 12f;

        Pad(S.Steps.LocateMechanism, "Reach", S.Location.GateMechanismRoom.Value);
        Pickup(S.Items.gateMechanism.Id, S.Steps.StealMechanism);
        Fight(S.Steps.DefeatAnsly, S.EnemyKeys.AntzyAnsly, 1, 150f);
        // The gate conversation and cutscene play by themselves.
        End();
    }

    // ------------------------------------------------------------------ play

    [MenuItem(Menu + "Play Chapter 2")] static void Play2() { Play(SceneId.Chapter2); }
    [MenuItem(Menu + "Play Chapter 3")] static void Play3() { Play(SceneId.Chapter3); }
    [MenuItem(Menu + "Play Regain Skojoldborg Reach")] static void PlayReach() { Play(SceneId.RegainSkojoldborgReach); }
    [MenuItem(Menu + "Play Reign of Glory")] static void PlayGlory() { Play(SceneId.ReignOfGlory); }

    static void Play(SceneId id)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(PathOf(id)))
        {
            EditorUtility.DisplayDialog("Not built yet", "Use the matching Build button first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Bootstrap, OpenSceneMode.Single);
        SessionState.SetInt(GameUnity.ChapterPlayRequest.Key, (int)id);
        EditorApplication.isPlaying = true;
    }

    // ------------------------------------------------------------------ scene

    static SceneId zone;
    static UnityEngine.SceneManagement.Scene scene;

    static string PathOf(SceneId id) { return Dir + "/" + id + ".unity"; }

    static bool Begin(SceneId id, Quest start, float length)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        zone = id;
        if (File.Exists(PathOf(id)) && !EditorUtility.DisplayDialog("Replace scene?",
            PathOf(id) + " already exists. Rebuild it from scratch? Edits you made in it are lost.", "Rebuild", "Cancel")) return false;

        Directory.CreateDirectory(Dir);
        Directory.CreateDirectory("Assets/Journey3D/Materials");
        AssetDatabase.Refresh();
        scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        z = 8f;

        var grass = Kit.Mat("Grass", new Color(0.36f, 0.58f, 0.30f));
        npcMat = Kit.Mat("Dad", new Color(0.30f, 0.40f, 0.70f));
        padMat = Kit.Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
        enemyMat = Kit.Mat("Enemy", new Color(0.70f, 0.30f, 0.25f));
        bossMat = Kit.Mat("Boss", new Color(0.45f, 0.15f, 0.50f));

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var centre = new Vector3(0f, 0f, length / 2f - 10f);
        Kit.Prim(PrimitiveType.Plane, "Ground", null, centre, new Vector3(4f, 1f, (length + 20f) / 10f), grass, true);

        var spawn = new GameObject("SpawnPoint").AddComponent<SpawnPoint>();   // Spawn Id Default
        spawn.transform.position = new Vector3(0f, 0.05f, 0f);

        var area = new GameObject("MapArea").AddComponent<MapsUnity.MapAreaAuthoring>();
        area.transform.position = centre;
        Kit.SetEnum(area, "scene", id);
        Kit.SetVector2(area, "size", new Vector2(40f, length + 20f));

        new GameObject("ChapterStart").AddComponent<ChapterStart>().startAtStep = start.Value;
        return true;
    }

    static void End()
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, PathOf(zone));
        Kit.AddToBuildSettings(PathOf(zone));
        if (Register(zone)) Debug.Log("Built " + PathOf(zone) + " and added it to Bootstrap. Now use the matching Play button.");
    }

    // One row in Bootstrap's UnitySceneLoader, so the game's scene flow can load the zone.
    static bool Register(SceneId id)
    {
        var bootstrap = EditorSceneManager.OpenScene(Bootstrap, OpenSceneMode.Single);
        var loader = Object.FindFirstObjectByType<UnitySceneLoader>();
        if (loader == null) { Debug.LogError("No UnitySceneLoader in " + Bootstrap + ". Add " + id + " to it by hand."); return false; }

        var so = new SerializedObject(loader);
        var rows = so.FindProperty("scenes");
        SerializedProperty row = null;
        for (int i = 0; i < rows.arraySize; i++)
            if (rows.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == (int)id) row = rows.GetArrayElementAtIndex(i);
        if (row == null)
        {
            rows.arraySize++;
            row = rows.GetArrayElementAtIndex(rows.arraySize - 1);
        }
        row.FindPropertyRelative("id").intValue = (int)id;
        row.FindPropertyRelative("sceneName").stringValue = id.ToString();
        row.FindPropertyRelative("kind").intValue = 0;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(bootstrap);
        return EditorSceneManager.SaveScene(bootstrap);
    }

    // ------------------------------------------------------------------ stations

    static GameObject Group(string name) { return new GameObject(name); }

    // The gate object stays active; its content sleeps until the step is Active.
    static Transform Gate(Quest step, GameObject content, bool hideAfter = false, string cutscene = null)
    {
        var gate = new GameObject("While_" + step.Value).AddComponent<ActivateWhileStep>();
        gate.stepId = step.Value;
        gate.hideAfter = hideAfter;
        gate.playCutscene = cutscene;
        if (content == null) return null;
        content.transform.SetParent(gate.transform, true);
        content.SetActive(false);
        gate.target = content;
        return content.transform;
    }

    static void Pad(Quest step, string eventType, string key, float x = 0f, bool advance = true, float dz = 0f)
    {
        var go = Kit.Prim(PrimitiveType.Cube, key, null, new Vector3(x, 0.05f, z + dz), new Vector3(3f, 0.1f, 3f), padMat, true);
        var trigger = go.GetComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1f, 30f, 1f);
        var emit = go.AddComponent<QuestEventEmitter>();
        emit.eventType = eventType;
        emit.eventKey = key;
        emit.emitOnTrigger = true;
        emit.onlyForTag = "Player";
        Gate(step, go, true);
        if (advance) z += 8f;
    }

    static void Fight(Quest step, string key, int count, float health)
    {
        var content = Gate(step, Group(key));
        for (int i = 0; i < count; i++)
            Enemy(content, key, new Vector3((i - (count - 1) / 2f) * 3f, 0f, z), health);
        z += 10f;
    }

    static EnemyController3D Enemy(Transform parent, string key, Vector3 pos, float health)
    {
        var go = new GameObject(key);
        go.transform.SetParent(parent, true);
        go.transform.position = pos + new Vector3(0f, 0.05f, 0f);
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);
        Kit.Prim(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.8f),
            health >= 90f ? bossMat : enemyMat, false);
        var brain = go.AddComponent<BrainHost>();
        brain.type = BrainType.Enemy;
        var enemy = go.AddComponent<EnemyController3D>();
        enemy.key = key;
        if (key == "spar_twin" || key == GameModel.JourneyToTheEndModel.EnemyKeys.Carter || key == GameModel.JourneyToTheEndModel.EnemyKeys.Carson)
            enemy.damageMultiplier = 3f;   // Simone's kids hit hard
        enemy.maxHealth = health;
        enemy.lootItemId = "";
        enemy.brain = brain;
        return enemy;
    }

    static void Npc(string id, string name, string conversation, Quest step, float x)
    {
        var go = Kit.Prim(PrimitiveType.Capsule, name, null, new Vector3(x, 1f, z), new Vector3(0.8f, 1f, 0.8f), npcMat, true);
        var talk = go.AddComponent<TalkAuthoring>();
        talk.id = id;
        talk.displayName = name;
        talk.kind = InteractableKind.Npc;
        talk.prompt = "Talk";
        talk.range = 2.5f;
        talk.conversation = conversation;
        talk.requiresActive = step.Value;
        talk.autoBrain = true;
    }

    static void Orb(string id, Quest step, float x)
    {
        Npc(id, id, id + "_1", step, x);
    }

    static void Pickup(string itemId, Quest step)
    {
        var go = Kit.Prim(PrimitiveType.Cube, itemId, null, new Vector3(0f, 0.4f, z), new Vector3(0.6f, 0.6f, 0.6f), padMat, false);
        var p = go.AddComponent<PickAuthoring>();
        p.id = "pickup_" + itemId;
        p.itemId = itemId;
        p.kind = InteractableKind.ItemInteractable;
        p.prompt = "Pick up";
        p.range = 2f;
        p.once = true;
        p.requiresActive = step.Value;
        go.AddComponent<HideWhenUsed>();
        z += 8f;
    }
}
