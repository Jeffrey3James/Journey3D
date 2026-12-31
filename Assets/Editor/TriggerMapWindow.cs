using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GameModel;
using GameUnity;
using Journey3D.Towns;
using Quests;
using SceneSystem.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey3D > Trigger Map. Lists every trigger and interactable, draws them in the Scene view, and lets you
/// select, move and snap them. "Save layout" records where they are so it can be applied again after a builder menu
/// recreates them.
/// </summary>
public sealed class TriggerMapWindow : EditorWindow
{
    [System.Flags]
    enum Kind
    {
        Interactable = 1,
        Cutscene = 2,
        SceneSwitch = 4,
        Quest = 8,
        CheckpointPortalGate = 16,
        SpawnPoint = 32,
        CityChatter = 64,
        OtherCollider = 128
    }

    static readonly Kind[] Kinds = (Kind[])System.Enum.GetValues(typeof(Kind));

    sealed class Entry
    {
        public Component component;     // null when the scene it lives in is not open
        public string globalId, scenePath, name, type, ident, detail, key;
        public Kind kind;
        public readonly List<string> problems = new List<string>();
    }

    [System.Serializable] sealed class Pose { public string key, scene; public Vector3 position; public Quaternion rotation; public List<Vector3> extras = new List<Vector3>(); }
    [System.Serializable] sealed class Layout { public List<Pose> poses = new List<Pose>(); }

    static string LayoutFile => Path.GetFullPath(Path.Combine(Application.dataPath, "../TriggerLayout.json"));

    readonly List<Entry> entries = new List<Entry>();
    // "Talk|abraham" or a quest step id -> the cutscenes that start once it is done.
    readonly Dictionary<string, HashSet<string>> leadsTo = new Dictionary<string, HashSet<string>>();
    readonly Dictionary<string, HashSet<string>> cutsceneAfter = new Dictionary<string, HashSet<string>>();

    Kind shown = Kind.Interactable | Kind.Cutscene | Kind.SceneSwitch | Kind.Quest | Kind.CheckpointPortalGate;
    string search = "";
    bool problemsOnly, labels = true, scannedAll, showUnplaced;
    Vector2 scroll;

    [MenuItem("Tools/Journey3D/Trigger Map")]
    static void Open() => GetWindow<TriggerMapWindow>("Trigger Map");

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.hierarchyChanged += OnHierarchyChanged;
        ReadQuests();
        ScanOpen();
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorApplication.hierarchyChanged -= OnHierarchyChanged;
    }

    void OnSceneOpened(Scene scene, OpenSceneMode mode) { if (!scannedAll) ScanOpen(); Repaint(); }
    void OnHierarchyChanged() { if (!scannedAll) ScanOpen(); Repaint(); }
    void OnSelectionChange() => Repaint();

    // ------------------------------------------------------------------ which quest step starts which cutscene

    void ReadQuests()
    {
        leadsTo.Clear();
        cutsceneAfter.Clear();
        foreach (var type in typeof(Q).Assembly.GetTypes())
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            if (method.ReturnType != typeof(QuestNodeDef) || method.GetParameters().Length != 0 || method.ContainsGenericParameters) continue;
            try { Walk((QuestNodeDef)method.Invoke(null, null), new List<QuestNodeDef>()); }
            catch (System.Exception e) { Debug.LogWarning($"[Trigger Map] Could not read {type.Name}.{method.Name}: {e.Message}"); }
        }
    }

    void Walk(QuestNodeDef node, List<QuestNodeDef> before)
    {
        if (node == null) return;
        if (node.IsLeaf)
        {
            if (node.Condition == null || node.Condition.Type != ConditionTypes.Cutscene) return;
            foreach (var b in before)
            {
                if (b.Condition == null) continue;
                Add(leadsTo, b.Condition.Type + "|" + b.Condition.Key, node.Condition.Key);
                Add(leadsTo, b.Id, node.Condition.Key);
                Add(cutsceneAfter, node.Condition.Key, $"{b.Title} ({b.Condition.Type} {b.Condition.Key})");
            }
            return;
        }
        var previous = before;
        foreach (var child in node.Children)
        {
            Walk(child, node.Ordering == Ordering.Sequential ? previous : before);
            previous = Ends(child);
        }
    }

    // The steps whose completion finishes this node.
    static List<QuestNodeDef> Ends(QuestNodeDef node)
    {
        if (node.IsLeaf) return new List<QuestNodeDef> { node };
        if (node.Ordering == Ordering.Sequential) return Ends(node.Children[node.Children.Count - 1]);
        return node.Children.SelectMany(Ends).ToList();
    }

    static void Add(Dictionary<string, HashSet<string>> map, string key, string value)
    {
        if (!map.TryGetValue(key, out var set)) map[key] = set = new HashSet<string>();
        set.Add(value);
    }

    // ------------------------------------------------------------------ scanning

    void ScanOpen()
    {
        scannedAll = false;
        entries.Clear();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded) Scan(scene, entries);
        }
        FindDuplicateIds();
    }

    void ScanAll()
    {
        if (EditorApplication.isPlaying) return;
        scannedAll = true;          // set first, so opening scenes below does not trigger a rescan
        entries.Clear();
        var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        try
        {
            for (int i = 0; i < paths.Count; i++)
            {
                EditorUtility.DisplayProgressBar("Trigger Map", paths[i], (float)i / paths.Count);
                var scene = SceneManager.GetSceneByPath(paths[i]);
                bool wasOpen = scene.isLoaded;
                if (!wasOpen) scene = EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Additive);
                Scan(scene, entries);
                if (wasOpen) continue;
                foreach (var e in entries.Where(x => x.scenePath == scene.path)) e.component = null;
                EditorSceneManager.CloseScene(scene, true);
            }
        }
        finally { EditorUtility.ClearProgressBar(); }
        FindDuplicateIds();
    }

    void Scan(Scene scene, List<Entry> into)
    {
        var found = new List<Entry>();
        var seen = new Dictionary<string, int>();
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;        // missing script
                var e = Describe(c);
                if (e == null) continue;
                e.component = c;
                e.scenePath = scene.path;
                e.name = c.name;
                e.type = c.GetType().Name;
                e.globalId = GlobalObjectId.GetGlobalObjectIdSlow(c).ToString();
                var key = $"{scene.path}|{e.type}|{e.ident}|{HierarchyPath(c.transform)}";
                seen.TryGetValue(key, out int n);
                seen[key] = n + 1;
                e.key = key + "|" + n;
                found.Add(e);
            }
        }

        // An arrival point inside a scene switch bounces the player straight back out.
        Physics.SyncTransforms();
        var exits = found.Select(e => e.component).OfType<SceneTransitionTrigger>().Select(t => t.GetComponent<Collider>()).Where(c => c != null).ToList();
        foreach (var e in found)
            if (e.component is SpawnPoint spawn && exits.Any(c => c.enabled && c.bounds.Contains(spawn.transform.position)))
                e.problems.Add("sits inside a scene switch trigger");

        into.AddRange(found);
    }

    Entry Describe(Component c)
    {
        var e = new Entry { ident = "" };
        switch (c)
        {
            case InteractableAuthoring a:
                e.kind = c is CityTalkAuthoring ? Kind.CityChatter : Kind.Interactable;
                e.ident = a.id;
                e.detail = $"id {a.id}, \"{a.prompt}\", range {a.range}";
                if (string.IsNullOrEmpty(a.id)) e.problems.Add("no id");
                if (a is TalkAuthoring talk)
                {
                    if (!string.IsNullOrEmpty(talk.cutsceneId)) Cutscene(e, "plays " + talk.cutsceneId + " when used");
                    Lead(e, ConditionTypes.Talk + "|" + a.id);
                }
                if (a is CutsceneAuthoring cut) Cutscene(e, "plays " + cut.cutsceneId + " when used");
                if (a is PickAuthoring pick) Lead(e, ConditionTypes.Collect + "|" + pick.itemId);
                return e;

            case SceneTransitionTrigger t:
                var data = new SerializedObject(t);
                var mode = data.FindProperty("kind");
                e.kind = Kind.SceneSwitch;
                e.ident = t.Target.ToString();
                e.detail = $"{mode.enumNames[mode.enumValueIndex]} to {t.Target}";
                NeedsTrigger(e, c);
                return e;

            case QuestEventEmitter q:
                e.kind = Kind.Quest;
                e.ident = q.eventType + " " + q.eventKey;
                e.detail = e.ident + (q.emitOnTrigger ? "" : " (fired by an event, position does not matter)");
                if (q.emitOnTrigger) NeedsTrigger(e, c);
                Lead(e, q.eventType + "|" + q.eventKey);
                return e;

            case StepPad pad:
                e.kind = Kind.Quest;
                e.ident = pad.stepId;
                e.detail = $"step {pad.stepId}, radius {pad.radius}";
                Lead(e, pad.stepId);
                Lead(e, pad.eventType + "|" + pad.eventKey);
                return e;

            case HoldZone zone:
                e.kind = Kind.Quest;
                e.ident = zone.stepId;
                e.detail = $"hold step {zone.stepId}, radius {zone.radius}";
                Lead(e, zone.stepId);
                return e;

            case ActivateWhileStep gate:
                e.kind = Kind.Quest;
                e.ident = gate.stepId;
                e.detail = $"on while step {gate.stepId}; starts by quest step, not by position";
                if (!string.IsNullOrEmpty(gate.playCutscene)) Cutscene(e, "plays " + gate.playCutscene);
                return e;

            case Checkpoint cp:
                e.kind = Kind.CheckpointPortalGate;
                e.detail = $"checkpoint, radius {cp.radius}";
                return e;

            case CastlePortal portal:
                e.kind = Kind.CheckpointPortalGate;
                e.ident = portal.flag;
                e.detail = "portal, opens on flag " + portal.flag;
                if (portal.target == null) e.problems.Add("no target");
                return e;

            case TownGate town:
                e.kind = Kind.CheckpointPortalGate;
                e.ident = town.gateId;
                e.detail = $"town gate {town.gateId} ({town.kind})";
                NeedsTrigger(e, c);
                return e;

            case SpawnPoint spawn:
                e.kind = Kind.SpawnPoint;
                e.ident = spawn.id.ToString();
                e.detail = "arrival point " + spawn.id;
                return e;

            case Collider col when col.isTrigger && !HasKnownTrigger(col.gameObject):
                e.kind = Kind.OtherCollider;
                e.detail = col.GetType().Name + " trigger";
                return e;
        }
        return null;
    }

    static bool HasKnownTrigger(GameObject go) =>
        go.GetComponent<SceneTransitionTrigger>() || go.GetComponent<QuestEventEmitter>() || go.GetComponent<TownGate>() || go.GetComponent<InteractableAuthoring>();

    static void Cutscene(Entry e, string what)
    {
        e.kind |= Kind.Cutscene;
        e.detail += "; " + what;
    }

    void Lead(Entry e, string key)
    {
        if (!leadsTo.TryGetValue(key, out var ids)) return;
        var text = "leads into cutscene " + string.Join(", ", ids);
        if (!e.detail.Contains(text)) Cutscene(e, text);
    }

    static void NeedsTrigger(Entry e, Component c)
    {
        var col = c.GetComponent<Collider>();
        var col2D = c.GetComponent<Collider2D>();
        if (!(col && col.isTrigger) && !(col2D && col2D.isTrigger)) e.problems.Add("no trigger collider, so it never fires");
    }

    void FindDuplicateIds()
    {
        var doubled = entries.Where(e => (e.kind & (Kind.Interactable | Kind.CityChatter)) != 0 && !string.IsNullOrEmpty(e.ident))
            .GroupBy(e => e.ident).Where(g => g.Count() > 1);
        foreach (var group in doubled)
            foreach (var e in group)
                e.problems.Add($"id used {group.Count()} times");
    }

    static string HierarchyPath(Transform t) => t.parent == null ? t.name : HierarchyPath(t.parent) + "/" + t.name;

    // ------------------------------------------------------------------ window

    bool Visible(Entry e)
    {
        if ((e.kind & shown) == 0) return false;
        if (problemsOnly && e.problems.Count == 0) return false;
        if (search.Length == 0) return true;
        return $"{e.name} {e.type} {e.detail} {e.scenePath}".IndexOf(search, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            if (GUILayout.Button("Open scenes", EditorStyles.toolbarButton)) ScanOpen();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
                if (GUILayout.Button("All build scenes", EditorStyles.toolbarButton)) ScanAll();
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Save layout", EditorStyles.toolbarButton)) SaveLayout();
                if (GUILayout.Button("Apply layout", EditorStyles.toolbarButton)) ApplyLayout();
            }
        }

        if (EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("You are in Play mode. Anything you move now is lost when you stop.", MessageType.Warning);

        using (new EditorGUILayout.HorizontalScope())
        {
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (i == 4) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); }
                var kind = Kinds[i];
                var old = GUI.color;
                GUI.color = ColorOf(kind);
                bool on = GUILayout.Toggle((shown & kind) != 0, $"{ObjectNames.NicifyVariableName(kind.ToString())} ({entries.Count(e => (e.kind & kind) != 0)})", EditorStyles.miniButton);
                GUI.color = old;
                shown = on ? shown | kind : shown & ~kind;
            }
        }

        search = EditorGUILayout.TextField("Search", search);
        using (new EditorGUILayout.HorizontalScope())
        {
            problemsOnly = EditorGUILayout.ToggleLeft("Problems only", problemsOnly, GUILayout.Width(120));
            labels = EditorGUILayout.ToggleLeft("Labels in Scene view", labels, GUILayout.Width(160));
        }

        using (var view = new EditorGUILayout.ScrollViewScope(scroll))
        {
            scroll = view.scrollPosition;
            string scene = null;
            foreach (var e in entries.Where(Visible))
            {
                if (scene != e.scenePath)
                {
                    scene = e.scenePath;
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField(Path.GetFileNameWithoutExtension(scene), EditorStyles.boldLabel);
                }
                Row(e);
            }
            Unplaced();
        }
        SceneView.RepaintAll();
    }

    void Row(Entry e)
    {
        bool selected = e.component != null && Selection.activeGameObject == e.component.gameObject;
        using (new EditorGUILayout.VerticalScope(selected ? "SelectionRect" : EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var old = GUI.color;
                GUI.color = ColorOf(e.kind);
                GUILayout.Label("●", GUILayout.Width(14));
                GUI.color = old;
                GUILayout.Label($"{e.name}  [{e.type}]", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                // Delayed: Go can rescan, which must not happen while the list is being drawn.
                if (GUILayout.Button("Go", GUILayout.Width(36))) EditorApplication.delayCall += () => Go(e);
                using (new EditorGUI.DisabledScope(e.component == null || EditorApplication.isPlaying))
                {
                    if (GUILayout.Button(new GUIContent("Bring here", "Move it to the middle of the Scene view"), GUILayout.Width(78))) BringHere(e);
                    if (GUILayout.Button(new GUIContent("Ground", "Drop it onto the floor below"), GUILayout.Width(58))) Ground(e);
                }
            }
            GUILayout.Label(e.detail, EditorStyles.wordWrappedMiniLabel);
            if (e.problems.Count > 0) EditorGUILayout.HelpBox(string.Join("; ", e.problems), MessageType.Warning);
        }
    }

    void Unplaced()
    {
        var placed = string.Join("\n", entries.Select(e => e.detail));
        var missing = cutsceneAfter.Where(p => !placed.Contains(p.Key)).OrderBy(p => p.Key).ToList();
        if (missing.Count == 0) return;
        EditorGUILayout.Space();
        showUnplaced = EditorGUILayout.Foldout(showUnplaced, $"Quest cutscenes with no object found here ({missing.Count})", true);
        if (!showUnplaced) return;
        foreach (var pair in missing)
            GUILayout.Label($"{pair.Key}: starts after {string.Join(", ", pair.Value)}", EditorStyles.wordWrappedMiniLabel);
    }

    void Go(Entry e)
    {
        if (e.component == null)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var id = e.globalId;
            EditorSceneManager.OpenScene(e.scenePath, OpenSceneMode.Single);
            ScanOpen();
            e = entries.FirstOrDefault(x => x.globalId == id);
            if (e == null) return;
        }
        Selection.activeGameObject = e.component.gameObject;
        EditorGUIUtility.PingObject(e.component.gameObject);
        var view = SceneView.lastActiveSceneView;
        if (view != null) view.Frame(new Bounds(e.component.transform.position, Vector3.one * 12f), false);
    }

    void BringHere(Entry e)
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null) return;
        Move(e.component.transform, view.pivot);
        Ground(e);
    }

    void Ground(Entry e)
    {
        var t = e.component.transform;
        Physics.SyncTransforms();
        var from = t.position + Vector3.up * 2f;
        var hits = Physics.RaycastAll(from, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => !h.transform.IsChildOf(t)).OrderBy(h => h.distance).ToList();
        if (hits.Count == 0)        // buried under the floor: look from high above instead
            hits = Physics.RaycastAll(t.position + Vector3.up * 500f, Vector3.down, 1000f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => !h.transform.IsChildOf(t)).OrderBy(h => h.distance).ToList();
        if (hits.Count == 0) { ShowNotification(new GUIContent("No floor found there")); return; }
        Move(t, hits[0].point);
    }

    static void Move(Transform t, Vector3 to)
    {
        Undo.RecordObject(t, "Move trigger");
        t.position = to;
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        EditorSceneManager.MarkSceneDirty(t.gameObject.scene);
    }

    // ------------------------------------------------------------------ scene view

    static Color ColorOf(Kind k)
    {
        if ((k & Kind.Cutscene) != 0) return new Color(1f, 0.35f, 0.9f);
        if ((k & Kind.SceneSwitch) != 0) return new Color(1f, 0.55f, 0.1f);
        if ((k & Kind.Quest) != 0) return new Color(0.35f, 0.75f, 1f);
        if ((k & Kind.Interactable) != 0) return Color.yellow;
        if ((k & Kind.CheckpointPortalGate) != 0) return Color.green;
        if ((k & Kind.SpawnPoint) != 0) return Color.cyan;
        return Color.gray;
    }

    // The second point some of these own: where you arrive, respawn or get sent.
    static IEnumerable<Transform> Extras(Component c)
    {
        Transform t = c is TownGate g ? g.arrivalPoint : c is Checkpoint p ? p.respawnAt : c is CastlePortal portal ? portal.target : null;
        if (t != null) yield return t;
    }

    void OnSceneGUI(SceneView view)
    {
        foreach (var e in entries)
        {
            if (e.component == null || !Visible(e)) continue;
            var at = e.component.transform.position;
            bool selected = Selection.activeGameObject == e.component.gameObject;
            Handles.color = e.problems.Count > 0 ? Color.red : ColorOf(e.kind);
            float size = HandleUtility.GetHandleSize(at) * 0.12f;

            // Click a dot to select it, then drag it with the normal Move tool (W).
            if (!selected && Handles.Button(at, Quaternion.identity, size, size * 1.5f, Handles.SphereHandleCap))
            {
                Selection.activeGameObject = e.component.gameObject;
                Repaint();
            }
            Handles.DrawWireDisc(at, Vector3.up, selected ? size * 3f : size * 1.8f);
            if (labels) Handles.Label(at + Vector3.up * size * 3f, selected ? $"{e.name}\n{e.detail}" : e.name);

            if (!selected) continue;
            foreach (var extra in Extras(e.component))
            {
                Handles.DrawDottedLine(at, extra.position, 4f);
                Handles.Label(extra.position, extra.name);
                EditorGUI.BeginChangeCheck();
                var moved = Handles.PositionHandle(extra.position, Quaternion.identity);
                if (EditorGUI.EndChangeCheck() && !EditorApplication.isPlaying) Move(extra, moved);
            }
        }
    }

    // ------------------------------------------------------------------ keeping your placements

    static Layout LoadLayout() =>
        File.Exists(LayoutFile) ? JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutFile)) : new Layout();

    void SaveLayout()
    {
        ScanOpen();
        var layout = LoadLayout();
        var scenes = new HashSet<string>(entries.Select(e => e.scenePath));
        if (!EditorUtility.DisplayDialog("Save layout", $"Record where everything is now in {scenes.Count} open scene(s)? This replaces what was saved for them.", "Save", "Cancel")) return;
        layout.poses.RemoveAll(p => scenes.Contains(p.scene));
        foreach (var e in entries)
        {
            var t = e.component.transform;
            layout.poses.Add(new Pose { key = e.key, scene = e.scenePath, position = t.position, rotation = t.rotation, extras = Extras(e.component).Select(x => x.position).ToList() });
        }
        File.WriteAllText(LayoutFile, JsonUtility.ToJson(layout, true));
        ShowNotification(new GUIContent($"Saved {entries.Count} positions"));
    }

    void ApplyLayout()
    {
        ScanOpen();
        var layout = LoadLayout();
        var saved = new Dictionary<string, Pose>();
        foreach (var p in layout.poses) saved[p.key] = p;

        int moved = 0, matched = 0;
        foreach (var e in entries)
        {
            if (!saved.TryGetValue(e.key, out var pose)) continue;
            matched++;
            var t = e.component.transform;
            bool changed = false;
            if ((t.position - pose.position).sqrMagnitude > 0.0001f || Quaternion.Angle(t.rotation, pose.rotation) > 0.1f)
            {
                Move(t, pose.position);
                t.rotation = pose.rotation;
                changed = true;
            }
            var extras = Extras(e.component).ToList();
            for (int i = 0; i < extras.Count && i < pose.extras.Count; i++)
                if ((extras[i].position - pose.extras[i]).sqrMagnitude > 0.0001f) { Move(extras[i], pose.extras[i]); changed = true; }
            if (changed) moved++;
        }

        var scenes = new HashSet<string>(entries.Select(e => e.scenePath));
        int lost = layout.poses.Count(p => scenes.Contains(p.scene)) - matched;
        EditorUtility.DisplayDialog("Apply layout", $"Moved {moved}. {lost} saved entries no longer match anything. Save the scene to keep the result.", "OK");
    }
}
