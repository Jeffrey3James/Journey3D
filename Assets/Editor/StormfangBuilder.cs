using System.Collections.Generic;
using System.Linq;
using GameModel;
using GameUnity;
using JadedBelles.AI;
using MapsUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using S = GameModel.SkojoldborgModel;

/// <summary>
/// Tools > Journey3D > Build Stormfang
/// Fills the south-east of OpenWorld: the walled city of Stormfang with the places the raid needs, the Ironroth outpost,
/// wolf dens A-01, A-03 and A-04, forest and the southern mountains. Positions come from GameModel.WorldSites.
/// Safe to run again: it replaces the "Stormfang" object it made last time, and touches nothing else.
/// </summary>
public static class StormfangBuilder
{
    const string ScenePath = "Assets/Scenes/OpenWorld.unity";
    const string RootName = "Stormfang";
    const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/";
    const string Trees = "Assets/Synty/PolygonPrototype/Prefabs/Generic/";
    const string Wolf = "Assets/Journey3D/Prefabs/DireWolf.prefab";
    const float CityHalf = 30f, RoadClear = 6f;

    static Vector3 centre;
    static Vector2 size;
    static readonly List<Vector3[]> roads = new List<Vector3[]>();
    static readonly HashSet<string> missing = new HashSet<string>();
    static Material stone, wood, roof, straw, iron, glow;

    // [MenuItem("Tools/Journey3D/Build Stormfang")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // Roads and the city / den triggers first, if this scene does not have them yet.
        if (GameObject.Find("WorldSites") == null) { WorldRoadsBuilder.Build(); scene = EditorSceneManager.GetActiveScene(); }

        var area = Object.FindFirstObjectByType<MapAreaAuthoring>();
        if (area == null) { Debug.LogError("Build Stormfang: OpenWorld has no MapAreaAuthoring."); return; }
        var so = new SerializedObject(area);
        size = so.FindProperty("size").vector2Value;
        var offset = so.FindProperty("centreOffset").vector2Value;
        centre = area.transform.position + new Vector3(offset.x, 0f, offset.y);

        roads.Clear();
        missing.Clear();
        foreach (var line in WorldSites.Roads)
            roads.Add(Enumerable.Range(0, line.Length / 2).Select(i => World(line[i * 2], line[i * 2 + 1])).ToArray());

        stone = Journey3DSceneBuilder.Mat("SF_Stone", new Color(0.42f, 0.43f, 0.45f));
        wood = Journey3DSceneBuilder.Mat("SF_Wood", new Color(0.38f, 0.26f, 0.16f));
        roof = Journey3DSceneBuilder.Mat("SF_Roof", new Color(0.24f, 0.12f, 0.10f));
        straw = Journey3DSceneBuilder.Mat("SF_Straw", new Color(0.74f, 0.62f, 0.30f));
        iron = Journey3DSceneBuilder.Mat("SF_Iron", new Color(0.22f, 0.23f, 0.26f));
        glow = Journey3DSceneBuilder.Mat("SF_Marker", new Color(1f, 0.55f, 0.1f));

        var old = GameObject.Find(RootName);
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject(RootName).transform;

        var city = Site(S.Location.StormfangCity.Value);
        BuildCity(Group("City", root), city);
        BuildIronroth(Group("Ironroth", root), Site("ironroth"));
        foreach (var den in new[] { "den_a01", "den_a03", "den_a04" }) BuildDen(Group(den, root), Site(den));
        BuildWilds(Group("Wilds", root), city);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeTransform = root;
        Debug.Log("Built Stormfang, Ironroth and three dens in OpenWorld." +
                  (missing.Count > 0 ? " Missing prefabs: " + string.Join(", ", missing) : ""), root);
    }

    // ------------------------------------------------------------------ the city

    static void BuildCity(Transform root, Vector3 c)
    {
        // Perimeter wall. Wherever a road crosses it, the piece is left out, which makes the gates.
        for (float t = -CityHalf + 2f; t < CityHalf; t += 4f)
        {
            Wall(root, c + new Vector3(t, 0f, CityHalf), false);
            Wall(root, c + new Vector3(t, 0f, -CityHalf), false);
            Wall(root, c + new Vector3(CityHalf, 0f, t), true);
            Wall(root, c + new Vector3(-CityHalf, 0f, t), true);
        }
        foreach (var x in new[] { -CityHalf, CityHalf })
            foreach (var z in new[] { -CityHalf, CityHalf })
                if (!NearRoad(c + new Vector3(x, 0f, z), RoadClear))
                    Box("Tower", root, c + new Vector3(x, 4f, z), new Vector3(5f, 8f, 5f), stone);

        Vector3 At(float x, float z) => c + new Vector3(x, 0f, z);

        var foodBank = At(14f, 18f);
        House(root, "FoodBank", foodBank, new Vector2(9f, 8f), Vector3.back);
        Prop(root, "Props/SM_Gen_Prop_Sack_Stack_01", foodBank + new Vector3(-2f, 0f, 2f), 1.4f);
        Prop(root, "Props/SM_Gen_Prop_Sack_Stack_02", foodBank + new Vector3(2f, 0f, 2f), 1.4f);
        Pad(root, "BurnFoodBank", foodBank, S.Steps.BurnFoodBank.Value, S.StoryEvents.Sabotage, "food_bank", 2.5f, 3f,
            "Setting the food bank alight...");

        var stable = At(-17f, -17f);
        House(root, "Stable", stable, new Vector2(10f, 8f), Vector3.forward);
        for (int i = -1; i <= 1; i++) Box("Hay", root, stable + new Vector3(i * 3f, 0.5f, -2.5f), new Vector3(1.6f, 1f, 1f), straw);
        Pad(root, "TaintFeed", stable, S.Steps.FeedHorses.Value, S.StoryEvents.Sabotage, "stable", 2.5f, 3f, "Tainting the feed...");

        var armory = At(19f, 7f);
        House(root, "Armory", armory, new Vector2(9f, 8f), Vector3.left);
        for (int i = -1; i <= 1; i++) Box("Rack", root, armory + new Vector3(3.2f, 1f, i * 2f), new Vector3(0.4f, 2f, 1.4f), iron);
        Pad(root, "ReachArmory", armory, S.Steps.ReachArmory.Value, "Reach", S.Location.Armory.Value, 3.5f, 0f, null);
        Pad(root, "HoldArmory", armory, S.Steps.CaptureArmory.Value, S.StoryEvents.Survive, "armory", 3.5f, 30f,
            "Hold the armory for 30 seconds!");
        Pad(root, "Manifest", armory + new Vector3(1.5f, 0f, -2f), S.Steps.LockpickManifest.Value, S.StoryEvents.Puzzle,
            "lockpick_manifest", 1.8f, 4f, "Picking the lock on the manifest...");

        var mechanism = At(2f, -23f);
        House(root, "MechanismRoom", mechanism, new Vector2(8f, 8f), Vector3.forward);
        Box("Gears", root, mechanism + new Vector3(0f, 1f, -2.8f), new Vector3(3f, 2f, 1f), iron);
        Pad(root, "FindMechanism", mechanism, S.Steps.LocateMechanism.Value, "Reach", S.Location.GateMechanismRoom.Value, 3f, 0f, null);
        var pickup = Box("GateMechanism", root, mechanism + new Vector3(0f, 0.5f, -1f), new Vector3(0.8f, 0.8f, 0.8f), glow);
        var pick = pickup.AddComponent<PickAuthoring>();
        pick.id = "stormfang_gate_mechanism";
        pick.itemId = S.Items.gateMechanism.Id;
        pick.kind = InteractableKind.ItemInteractable;
        pick.displayName = "Gate Mechanism";
        pick.prompt = "Take";
        pick.range = 2f;
        pick.once = true;
        pick.requiresActive = S.Steps.StealMechanism.Value;
        pick.autoBrain = false;
        pickup.AddComponent<HideWhenUsed>();

        Pad(root, "EnterStormfang", c, S.Steps.EnterStormfang.Value, "Reach", S.Location.StormfangCity.Value, 24f, 0f, null);

        // The eight munitions caches.
        var caches = new[] { At(-23, -2), At(-10, -10), At(-23, -26), At(14, -24), At(25, -6), At(25, 24), At(-8, 25), At(-24, -11) };
        for (int i = 0; i < caches.Length; i++)
        {
            var cache = Group("Cache_" + (i + 1), root);
            cache.position = caches[i];
            Prop(cache, "Props/SM_Gen_Prop_Crate_01", caches[i], 1f);
            Prop(cache, "Props/SM_Gen_Prop_Barrel_Wood_01", caches[i] + new Vector3(1f, 0f, 0.3f), 1.1f);
            var pad = Pad(root, "DestroyCache_" + (i + 1), caches[i], S.Steps.DestroyMunitions.Value,
                S.StoryEvents.Munitions, S.StoryEvents.CacheDestroyed, 2f, 2f, "Destroying the cache...");
            pad.hideWhenDone = cache.gameObject;
        }

        // Guards are only about while the raid is on.
        var guards = Gate(root, "Guards", S.Steps.Stormfang.Value, true);
        foreach (var spot in new[] { At(-20, 22), At(8, 9), At(20, -4), At(-8, -20), At(22, 16), At(-24, 14) })
            Enemy(guards, "stormfang_guard", "SM_Gen_Chr_Peasent_Male_01", spot, 30f, 10);

        var boss = Gate(root, "AnslyGate", S.Steps.DefeatAnsly.Value, false);
        Enemy(boss, S.EnemyKeys.AntzyAnsly, "SM_Gen_Chr_Peasent_Female_01", At(3f, 17f), 160f, 150);
    }

    static void Wall(Transform root, Vector3 at, bool alongZ)
    {
        if (NearRoad(at, RoadClear)) return;
        Box("Wall", root, at + Vector3.up * 2.5f, alongZ ? new Vector3(1.2f, 5f, 4f) : new Vector3(4f, 5f, 1.2f), stone);
    }

    // Three walls and a roof; the side named by "open" is left open so you can walk in.
    static void House(Transform parent, string name, Vector3 at, Vector2 footprint, Vector3 open)
    {
        var house = Group(name, parent);
        float w = footprint.x, d = footprint.y;
        foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            if (side == open) continue;
            bool alongX = side.z != 0f;
            Box("Wall", house, at + new Vector3(side.x * w * 0.5f, 1.7f, side.z * d * 0.5f),
                alongX ? new Vector3(w, 3.4f, 0.4f) : new Vector3(0.4f, 3.4f, d), wood);
        }
        // Posts on the open side. The roof has no collider, so it never traps the camera.
        foreach (var s in new[] { -1f, 1f })
        {
            var across = new Vector3(open.z, 0f, -open.x);
            var post = at + new Vector3(open.x * w * 0.5f, 1.7f, open.z * d * 0.5f)
                          + new Vector3(across.x * (w * 0.5f - 0.3f), 0f, across.z * (d * 0.5f - 0.3f)) * s;
            Box("Post", house, post, new Vector3(0.4f, 3.4f, 0.4f), wood);
        }
        Journey3DSceneBuilder.Prim(PrimitiveType.Cube, "Roof", house, at + Vector3.up * 3.6f, new Vector3(w + 1f, 0.3f, d + 1f), roof, false);
    }

    // ------------------------------------------------------------------ Ironroth, dens, wilds

    static void BuildIronroth(Transform root, Vector3 c)
    {
        House(root, "Longhouse", c + new Vector3(-9f, 0f, 3f), new Vector2(8f, 10f), Vector3.right);
        House(root, "Forge", c + new Vector3(9f, 0f, 5f), new Vector2(7f, 6f), Vector3.left);
        House(root, "Store", c + new Vector3(8f, 0f, -8f), new Vector2(6f, 6f), Vector3.left);
        Box("Anvil", root, c + new Vector3(9f, 0.5f, 5f), new Vector3(1.2f, 1f, 0.6f), iron);
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 18f;
            if (!NearRoad(at, 4f)) Box("Stake", root, at + Vector3.up * 1.3f, new Vector3(0.6f, 2.6f, 0.6f), wood);
        }
        Prop(root, "Props/SM_Gen_Prop_Barrel_Wood_02", c + new Vector3(-4f, 0f, -5f), 1.1f);
        Prop(root, "Props/SM_Gen_Prop_Crate_02", c + new Vector3(-5.2f, 0f, -5.4f), 1f);
    }

    static void BuildDen(Transform root, Vector3 c)
    {
        var random = new System.Random(Mathf.RoundToInt(c.x * 7f + c.z));
        for (int i = 0; i < 9; i++)
        {
            // A horseshoe of rocks, open to the north.
            float a = Mathf.Lerp(130f, 410f, i / 8f) * Mathf.Deg2Rad;
            var at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 7f;
            var rock = Prop(root, "Environment/SM_Gen_Env_Rock_0" + (1 + random.Next(6)), at, 1.8f + (float)random.NextDouble() * 1.4f);
            Block(rock, 1.3f);
        }
        Prop(root, "Props/SM_Gen_Prop_Skull_01", c + new Vector3(1f, 0f, -2f), 0.3f);

        var wolf = AssetDatabase.LoadAssetAtPath<GameObject>(Wolf);
        if (wolf == null) { missing.Add(Wolf); return; }
        var spawner = Group("Wolves", root).gameObject;
        spawner.transform.position = c;
        var s = spawner.AddComponent<SpawnerAuthoring>();
        s.entries = new[] { new SpawnerEntryData { prefab = wolf, weight = 1f, minLevel = 1, maxLevel = 3 } };
        s.maxAlive = 3;
        s.respawnDelay = 90f;
        s.radius = 4f;
        s.activationRange = 40f;
        s.despawnRange = 65f;
        s.minPlayerDistance = 10f;
    }

    static void BuildWilds(Transform root, Vector3 city)
    {
        var random = new System.Random(789);
        var keep = new[] { "den_a01", "den_a03", "den_a04" }.Select(Site).ToArray();
        var ironroth = Site("ironroth");
        int placed = 0;
        for (int tries = 0; tries < 2000 && placed < 220; tries++)
        {
            var at = World(Mathf.Lerp(640f, 920f, (float)random.NextDouble()), Mathf.Lerp(715f, 955f, (float)random.NextDouble()));
            var fromCity = at - city;
            if (Mathf.Max(Mathf.Abs(fromCity.x), Mathf.Abs(fromCity.z)) < CityHalf + 8f) continue;
            if (Vector3.Distance(at, ironroth) < 23f || keep.Any(d => Vector3.Distance(at, d) < 12f)) continue;
            if (NearRoad(at, 7f)) continue;
            var tree = Prop(root, Trees + (random.Next(5) == 0 ? "SM_Generic_TreeDead_01" : random.Next(2) == 0 ? "SM_Generic_Tree_01" : "SM_Generic_Tree_03"),
                at, 4f + (float)random.NextDouble() * 4f);
            Block(tree, 0.45f);
            placed++;
        }

        // The mountains along the southern edge of the map.
        for (int i = 0; i < 7; i++)
        {
            var at = World(600f + i * 40f, 990f + (i % 2) * 8f);
            var mountain = Prop(root, "Environment/SM_Gen_Env_Mountain_0" + (1 + i % 3), at, 42f, true);
            Block(mountain, 14f);
        }
    }

    // ------------------------------------------------------------------ helpers

    static Vector3 World(float px, float py) => centre + new Vector3(
        (px / WorldSites.MapPixels - 0.5f) * size.x, 0f, (0.5f - py / WorldSites.MapPixels) * size.y);

    static Vector3 Site(string id)
    {
        var site = WorldSites.All.First(s => s.Id == id);
        return World(site.X, site.Y);
    }

    static bool NearRoad(Vector3 p, float distance)
    {
        foreach (var road in roads)
            for (int i = 0; i + 1 < road.Length; i++)
            {
                var ab = road[i + 1] - road[i];
                float t = Mathf.Clamp01(Vector3.Dot(p - road[i], ab) / ab.sqrMagnitude);
                var d = p - (road[i] + ab * t);
                if (d.x * d.x + d.z * d.z < distance * distance) return true;
            }
        return false;
    }

    static Transform Group(string name, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    static GameObject Box(string name, Transform parent, Vector3 at, Vector3 scale, Material material)
        => Journey3DSceneBuilder.Prim(PrimitiveType.Cube, name, parent, at, scale, material, true);

    // A prefab stood on the ground at "at", scaled to the given height (or width).
    static GameObject Prop(Transform parent, string path, Vector3 at, float target, bool byWidth = false)
    {
        var full = (path.StartsWith("Assets/") ? path : Generic + path) + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(full);
        if (prefab == null) { missing.Add(full); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = at;
        var bounds = SizeOf(go);
        float have = byWidth ? Mathf.Max(bounds.size.x, bounds.size.z) : bounds.size.y;
        if (have > 0.01f) go.transform.localScale *= target / have;
        go.transform.position += Vector3.up * (at.y - SizeOf(go).min.y);
        return go;
    }

    static Bounds SizeOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    // Something solid to walk into, for props that come without a collider.
    static void Block(GameObject prop, float radius)
    {
        if (prop == null || prop.GetComponentInChildren<Collider>() != null) return;
        var solid = new GameObject("Block").AddComponent<CapsuleCollider>();
        solid.transform.position = new Vector3(prop.transform.position.x, 2f, prop.transform.position.z);
        solid.radius = radius;
        solid.height = Mathf.Max(4f, radius * 2f);
        solid.transform.SetParent(prop.transform, true);
    }

    static StepPad Pad(Transform parent, string name, Vector3 at, string stepId, string type, string key, float radius, float hold, string hint)
    {
        var go = Group("Pad_" + name, parent).gameObject;
        go.transform.position = at;
        var pad = go.AddComponent<StepPad>();
        pad.stepId = stepId;
        pad.eventType = type;
        pad.eventKey = key;
        pad.radius = radius;
        pad.holdSeconds = hold;
        pad.hint = hint;
        // A thin glowing post above the spot.
        pad.marker = Journey3DSceneBuilder.Prim(PrimitiveType.Cylinder, "Marker", go.transform, new Vector3(0f, 4.5f, 0f),
            new Vector3(0.25f, 0.8f, 0.25f), glow, false);
        pad.marker.SetActive(false);
        return pad;
    }

    // An inactive child that ActivateWhileStep switches on while the step runs.
    static Transform Gate(Transform parent, string name, string stepId, bool hideAfter)
    {
        var holder = Group(name, parent);
        var content = Group("Content", holder);
        var gate = holder.gameObject.AddComponent<ActivateWhileStep>();
        gate.stepId = stepId;
        gate.target = content.gameObject;
        gate.hideAfter = hideAfter;
        content.gameObject.SetActive(false);
        return content;
    }

    static void Enemy(Transform parent, string key, string model, Vector3 at, float health, int xp)
    {
        var go = new GameObject(key);
        go.transform.SetParent(parent, false);
        go.transform.position = at + Vector3.up * 0.05f;
        var cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0f, 0.9f, 0f);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Generic + "Characters/" + model + ".prefab");
        if (prefab != null)
        {
            var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.transform);
            body.transform.localPosition = Vector3.zero;
        }
        else
        {
            missing.Add(model);
            Journey3DSceneBuilder.Prim(PrimitiveType.Capsule, "Body", go.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.8f), iron, false);
        }

        var brain = go.AddComponent<BrainHost>();
        brain.type = BrainType.Enemy;
        var enemy = go.AddComponent<EnemyController3D>();
        enemy.key = key;
        enemy.maxHealth = health;
        enemy.xp = xp;
        enemy.lootItemId = "";
        enemy.brain = brain;
    }
}
