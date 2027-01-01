using System.IO;
using GameUnity;
using SceneSystem;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using J = GameModel.JourneyToTheEndModel;
using Kit = Journey3DSceneBuilder;
using Marker = MapsUnity.BuiltInMarker;

/// <summary>
/// Tools > Journey To The End > Wire Prologue
/// Puts the story objects for chapters 2 and 3 into the real game scenes, so the Prologue plays from Bootstrap.
/// Everything it adds sits under one "PrologueStory" root per scene. Running it again replaces that root only,
/// so move things by changing the numbers here, or stop running it and edit the scenes by hand.
/// </summary>
public static partial class ChapterSceneBuilder
{
    const string Root = "PrologueStory";
    const string ScenesDir = "Assets/Scenes/";

    // [MenuItem("Tools/Journey To The End/Wire Prologue")]
    static void WirePrologue()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory("Assets/Journey3D/Materials");
        AssetDatabase.Refresh();

        WireScene("Bootstrap", WireBootstrap);
        WireScene("OpenWorld", WireOpenWorld);
        WireScene("SimoneProperty", WireSimone);
        WireScene("BanyorpCastle", WireCastle);

        EditorSceneManager.OpenScene(Bootstrap, OpenSceneMode.Single);
        Debug.Log("Prologue wired. Press Play in Bootstrap.");
    }

    static void WireScene(string name, System.Action<Transform> build)
    {
        var s = EditorSceneManager.OpenScene(ScenesDir + name + ".unity", OpenSceneMode.Single);
        // The old copy may have been moved under another object (a room centre), so look at every depth,
        // or a second copy gets built beside it. The new one goes back under the same parent.
        Transform parent = null;
        foreach (var top in s.GetRootGameObjects())
            foreach (var old in top.GetComponentsInChildren<Transform>(true))
            {
                if (old == null || old.name != Root) continue;
                if (old.parent != null) parent = old.parent;
                Object.DestroyImmediate(old.gameObject);
            }

        npcMat = Kit.Mat("Dad", new Color(0.30f, 0.40f, 0.70f));
        padMat = Kit.Mat("Steel", new Color(0.72f, 0.76f, 0.82f));
        enemyMat = Kit.Mat("Enemy", new Color(0.70f, 0.30f, 0.25f));
        bossMat = Kit.Mat("Boss", new Color(0.45f, 0.15f, 0.50f));

        Physics.SyncTransforms();
        var root = new GameObject(Root).transform;
        build(root);
        if (parent != null) root.SetParent(parent, true);

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
    }

    // ------------------------------------------------------------------ scenes

    // These two have to survive scene changes, and their default values are the Chapter 2 ones.
    static void WireBootstrap(Transform root)
    {
        root.gameObject.AddComponent<SceneTransitionOnCutscene>();   // bandit_ambush -> SimoneProperty -> simone_wake
        root.gameObject.AddComponent<ScriptedLoss>();                // losing to the twins raises Spar/lost
    }

    static void WireOpenWorld(Transform root)
    {
        var spawn = Spawn(SpawnId.Default);
        var home = Find("ToHome");
        if (spawn == null || home == null) { Debug.LogError("Wire Prologue: OpenWorld needs its SpawnPoint and ToHome."); return; }

        Vector3 inland = spawn.position - home.position;
        inland.y = 0f;
        inland = inland.sqrMagnitude < 0.01f ? Vector3.forward : inland.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, inland);

        // Chapter 2: the pass. Only there while travel_to_capital is Active, so it can't be used up early.
        var pass = Ground(spawn.position + inland * 30f);
        var pad = Kit.Prim(PrimitiveType.Cube, J.Location.BanditPass.Value, root, pass + Vector3.up * 0.05f,
            new Vector3(8f, 0.1f, 4f), padMat, true);
        Emitter(pad, J.Location.BanditPass.Value);
        Marked(pad, Marker.Quest);
        Gated(root, J.Steps.TravelToCapital, pad, true);

        // Back from Simone's.
        NewSpawn(root, SpawnId.FromEast, Ground(spawn.position + inland * 55f + side * 8f));

        // Chapter 3: the way to the castle, with its map marker, once Simone has said where it is.
        var door = Door(root, "ToBanyorpCastle", Ground(spawn.position + inland * 80f), SceneId.BanyorpCastle, SpawnId.Default);
        Marked(door, Marker.Quest);
        WhenFlag(root, J.Flags.HideoutKnown.ToString(), door);
    }

    static void WireSimone(Transform root)
    {
        var floor = Find("Ground");
        Vector3 c = floor != null ? floor.position : Vector3.zero;

        Vector3 bed = c + new Vector3(-8f, 0f, 12f);
        NewSpawn(root, SpawnId.Default, bed);
        Area(root, SceneId.SimoneProperty, c, new Vector2(50f, 50f));

        var simone = Kit.Prim(PrimitiveType.Capsule, "Simone", root, bed + new Vector3(3f, 1f, -2f), new Vector3(0.8f, 1f, 0.8f), npcMat, true);
        Talk(simone, J.Who.Simone.Value, "Simone", "simone_1", J.Steps.TalkSimoneHideout.Value, 2.5f);

        // The fight he loses. Its own key, so it can't count toward beating the twins later.
        var spar = new GameObject("SparTwins");
        Enemy(spar.transform, "spar_twin", c + new Vector3(-2f, 0f, -2f), 500f);
        Enemy(spar.transform, "spar_twin", c + new Vector3(2f, 0f, -2f), 500f);
        Gated(root, J.Steps.SparLoss, spar, true);

        var carter = new GameObject("Carter");
        Enemy(carter.transform, J.EnemyKeys.Carter, c + new Vector3(-3f, 0f, -2f), 60f);
        Gated(root, J.Steps.BeatCarter, carter, false);
        var carson = new GameObject("Carson");
        Enemy(carson.transform, J.EnemyKeys.Carson, c + new Vector3(3f, 0f, -2f), 60f);
        Gated(root, J.Steps.BeatCarson, carson, false);

        // Touch points under the orbs that are already in the scene.
        var orbs = new[]
        {
            (J.Who.OrbDawnward, J.Steps.OrbDawnward, "Dawnward"), (J.Who.OrbDawnshift, J.Steps.OrbDawnshift, "Dawnshift"),
            (J.Who.OrbDawnreach, J.Steps.OrbDawnreach, "Dawnreach"), (J.Who.OrbDawnforge, J.Steps.OrbDawnforge, "Dawnforge"),
            (J.Who.OrbDawnbind, J.Steps.OrbDawnbind, "Dawnbind")
        };
        foreach (var (who, step, branch) in orbs)
        {
            var orb = Find("Orb_" + branch);
            if (orb == null) { Debug.LogError("Wire Prologue: no Orb_" + branch + " in SimoneProperty."); continue; }
            var touch = new GameObject("Touch_" + branch);
            touch.transform.SetParent(root, false);
            touch.transform.position = new Vector3(orb.position.x, c.y, orb.position.z);
            Talk(touch, who.Value, branch + " Orb", who.Value + "_1", step.Value, 2f);
        }

        // The way out, once she has put the castle on the map.
        var exit = Door(root, "ToOpenWorld", c + new Vector3(-18f, 0f, 18f), SceneId.OpenWorld, SpawnId.FromEast);
        Marked(exit, Marker.Gate);
        WhenFlag(root, J.Flags.HideoutKnown.ToString(), exit);
    }

    static void WireCastle(Transform root)
    {
        if (Find("CastleDungeon") != null) return;   // Build Castle Dungeon owns the castle's story objects now

        var square = Find("Anchor_OuterSquare");
        var court = Find("Anchor_GateCourt");
        var keep = Find("Anchor_Door_Keep");
        var gate = Find("Gate_OuterGate");
        var chapel = Find("Anchor_Chapel");
        if (square == null || court == null || keep == null || gate == null || chapel == null)
        {
            Debug.LogError("Wire Prologue: BanyorpCastle is missing the town's anchors.");
            return;
        }

        // The town sits well away from the scene's old Ground plane, so give it a floor.
        Vector3 middle = court.position;
        Kit.Prim(PrimitiveType.Plane, "CastleGround", root, middle + Vector3.down * 0.05f, new Vector3(12f, 1f, 14f),
            Kit.Mat("Grass", new Color(0.36f, 0.58f, 0.30f)), true);
        Area(root, SceneId.BanyorpCastle, middle, new Vector2(120f, 140f));

        Vector3 inward = (court.position - gate.position).normalized;
        NewSpawn(root, SpawnId.Default, gate.position + inward * 4f);

        var arrive = Kit.Prim(PrimitiveType.Cube, J.Location.BanyorpCastle.Value, root, gate.position + inward * 9f + Vector3.up * 0.05f,
            new Vector3(6f, 0.1f, 3f), padMat, true);
        Emitter(arrive, J.Location.BanyorpCastle.Value);
        Gated(root, J.Steps.TravelToCastle, arrive, true);

        var elites = new GameObject("Elites");
        for (int i = 0; i < 3; i++)
            Enemy(elites.transform, J.EnemyKeys.BanyorpElite, square.position + inward * (i * 4f - 4f), 30f);
        Gated(root, J.Steps.DefeatElites, elites, false);

        // The anchors face out of their doorways, so "back" is into the building.
        ReachPad(root, J.Location.PenelopeChapel.Value, J.Steps.ReachChapel, chapel.position - chapel.forward * 3.3f, new Vector3(1.5f, 0.1f, 3f));
        Boss(root, "Penelope", J.EnemyKeys.Penelope, J.Who.Penelope.Value, "penelope_1", J.Steps.DefeatPenelope, chapel.position - chapel.forward * 8.8f, 90f);

        ReachPad(root, J.Location.BanyorpThrone.Value, J.Steps.ReachThrone, keep.position - keep.forward * 3.6f, new Vector3(3f, 0.1f, 2f));
        Vector3 throne = keep.position - keep.forward * 10.1f;
        Boss(root, "Banyorp", J.EnemyKeys.Banyorp, J.Who.Banyorp.Value, "banyorp_1", J.Steps.DefeatBanyorp, throne, 150f);
    }

    // ------------------------------------------------------------------ pieces

    static void ReachPad(Transform root, string key, GameModel.QuestId step, Vector3 pos, Vector3 size)
    {
        var pad = Kit.Prim(PrimitiveType.Cube, key, root, pos + Vector3.up * 0.05f, size, padMat, true);
        Emitter(pad, key);
        Gated(root, step, pad, true);
    }

    static void Boss(Transform root, string name, string key, string id, string conversation, GameModel.QuestId step, Vector3 pos, float health)
    {
        var content = new GameObject(name + "Fight");
        Enemy(content.transform, key, pos, health);
        Gated(root, step, content, false);

        // Lets the forced conversation turn the player to the speaker. Always active, so it registers on scene load.
        // The tiny range and long-finished step mean the player is never offered "Talk".
        var voice = new GameObject(name + "Voice");
        voice.transform.SetParent(root, false);
        voice.transform.position = pos;
        var talk = Talk(voice, id, name, conversation, J.Steps.TalkAbraham.Value, 0.1f);
        talk.autoBrain = false;
    }

    static TalkAuthoring Talk(GameObject go, string id, string name, string conversation, string requiresActive, float range)
    {
        var talk = go.AddComponent<TalkAuthoring>();
        talk.id = id;
        talk.displayName = name;
        talk.kind = InteractableKind.Npc;
        talk.prompt = "Talk";
        talk.range = range;
        talk.conversation = conversation;
        talk.requiresActive = requiresActive;
        talk.autoBrain = true;
        return talk;
    }

    static void Gated(Transform root, GameModel.QuestId step, GameObject content, bool hideAfter)
    {
        var inside = Gate(step, content, hideAfter);
        inside.parent.SetParent(root, true);
    }

    static void WhenFlag(Transform root, string flag, GameObject target)
    {
        var holder = new GameObject("When_" + flag);
        holder.transform.SetParent(root, false);
        var when = holder.AddComponent<ActivateWhenFlag>();
        when.flag = flag;
        when.target = target;
        target.transform.SetParent(holder.transform, true);
        target.SetActive(false);
    }

    static void Emitter(GameObject pad, string key)
    {
        var box = pad.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 30f, 1f);
        var emit = pad.AddComponent<QuestEventEmitter>();
        emit.eventType = "Reach";
        emit.eventKey = key;
        emit.emitOnTrigger = true;
        emit.onlyForTag = "Player";
    }

    static GameObject Door(Transform root, string name, Vector3 pos, SceneId target, SpawnId spawn)
    {
        var go = Kit.Prim(PrimitiveType.Cube, name, root, pos + Vector3.up * 0.05f, new Vector3(3f, 0.1f, 3f), padMat, true);
        var box = go.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1f, 30f, 1f);
        var trigger = go.AddComponent<SceneTransitionTrigger>();
        Kit.SetEnum(trigger, "target", target);
        Kit.SetEnum(trigger, "targetSpawn", spawn);
        return go;
    }

    static void Marked(GameObject go, Marker kind)
    {
        Kit.SetEnum(go.AddComponent<MapsUnity.MapTracker>(), "kind", kind);
    }

    static void NewSpawn(Transform root, SpawnId id, Vector3 pos)
    {
        var spawn = new GameObject("Spawn_" + id).AddComponent<SpawnPoint>();
        spawn.id = id;
        spawn.transform.SetParent(root, false);
        spawn.transform.position = pos + Vector3.up * 0.1f;
    }

    static void Area(Transform root, SceneId id, Vector3 centre, Vector2 size)
    {
        if (Object.FindFirstObjectByType<MapsUnity.MapAreaAuthoring>() != null) return;
        var area = new GameObject("MapArea").AddComponent<MapsUnity.MapAreaAuthoring>();
        area.transform.SetParent(root, false);
        area.transform.position = centre;
        Kit.SetEnum(area, "scene", id);
        Kit.SetVector2(area, "size", size);
    }

    static Transform Spawn(SpawnId id)
    {
        foreach (var sp in Object.FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
            if (sp.id == id) return sp.transform;
        return null;
    }

    static Transform Find(string name)
    {
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == name) return t;
        return null;
    }

    // The lowest surface under a point, so things land on the floor and not on a treetop.
    static Vector3 Ground(Vector3 p)
    {
        var hits = Physics.RaycastAll(new Vector3(p.x, p.y + 200f, p.z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore);
        if (hits.Length == 0)
        {
            Debug.LogWarning("Wire Prologue: nothing to stand on at " + p + ". Check that spot in the scene.");
            return p;
        }
        float y = hits[0].point.y;
        foreach (var h in hits) y = Mathf.Min(y, h.point.y);
        return new Vector3(p.x, y, p.z);
    }
}
