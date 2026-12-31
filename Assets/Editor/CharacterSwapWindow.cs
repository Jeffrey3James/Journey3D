using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Journey3D > Character Swap. Lists every character the game places or references, lets you match each one to a
/// replacement prefab (Synty Sidekick), then swaps them in scenes, prefabs and assets. Commit before pressing Swap:
/// it rewrites files and cannot be undone from Unity.
/// </summary>
public sealed class CharacterSwapWindow : EditorWindow
{
    [System.Serializable]
    sealed class Match
    {
        public string oldGuid = "", mesh = "", newGuid = "";
        [System.NonSerialized] public int placed, referenced;
        [System.NonSerialized] public List<string> files = new List<string>();
        public string Path => AssetDatabase.GUIDToAssetPath(oldGuid);
        public string Label => System.IO.Path.GetFileNameWithoutExtension(Path) + (mesh.Length > 0 ? " : " + mesh : "");
        public GameObject Target
        {
            get => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(newGuid));
            set => newGuid = value == null ? "" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(value));
        }
    }

    [System.Serializable]
    sealed class Map
    {
        public string folder = "", male = "", female = "";
        public List<Match> matches = new List<Match>();
    }

    static readonly string[] PrefabRoots = { "Assets/Journey3D", "Assets/JadedBelles", "Assets/Resources", "Assets/BringTheCityAlive" };
    static string MapFile => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../CharacterSwapMap.json"));

    Map map = new Map();
    Vector2 scroll;
    bool scanned;

    [MenuItem("Tools/Journey3D/Character Swap")]
    static void Open() => GetWindow<CharacterSwapWindow>("Character Swap");

    void OnEnable()
    {
        if (File.Exists(MapFile)) map = JsonUtility.FromJson<Map>(File.ReadAllText(MapFile));
    }

    void Save() => File.WriteAllText(MapFile, JsonUtility.ToJson(map, true));

    // ------------------------------------------------------------------ window

    void OnGUI()
    {
        EditorGUILayout.HelpBox("1. Scan.  2. Give each character a replacement (leave blank to keep it).  3. Commit your work.  4. Swap.", MessageType.Info);
        if (GUILayout.Button("Scan the project")) EditorApplication.delayCall += Scan;

        EditorGUI.BeginChangeCheck();
        var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(map.folder);
        folder = (DefaultAsset)EditorGUILayout.ObjectField("Sidekick prefab folder", folder, typeof(DefaultAsset), false);
        map.folder = folder == null ? "" : AssetDatabase.GetAssetPath(folder);
        map.male = Field("Default male", map.male);
        map.female = Field("Default female", map.female);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Auto match by name")) AutoMatch();
            if (GUILayout.Button("Fill blanks with defaults")) FillDefaults();
        }

        var modelPath = SelectedModel();
        using (new EditorGUI.DisabledScope(modelPath == null))
            if (GUILayout.Button(modelPath == null ? "Make Humanoid (select a Sidekick FBX in the Project window)" : "Make Humanoid: " + System.IO.Path.GetFileName(modelPath)))
                EditorApplication.delayCall += () => MakeHumanoid(modelPath);

        using (var view = new EditorGUILayout.ScrollViewScope(scroll))
        {
            scroll = view.scrollPosition;
            foreach (var m in map.matches)
            {
                if (scanned && m.placed + m.referenced == 0) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(new GUIContent(m.Label, string.Join("\n", m.files)), EditorStyles.label, GUILayout.MinWidth(230)))
                        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(m.Path));
                    GUILayout.Label(scanned ? $"{m.placed} placed, {m.referenced} refs" : "", GUILayout.Width(110));
                    m.Target = (GameObject)EditorGUILayout.ObjectField(m.Target, typeof(GameObject), false, GUILayout.MinWidth(180));
                }
                var problem = Problem(m.Target);
                if (problem != null) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            }
        }
        if (EditorGUI.EndChangeCheck()) Save();

        var ready = map.matches.Count(m => m.Target != null && Problem(m.Target) == null && m.placed + m.referenced > 0);
        using (new EditorGUI.DisabledScope(!scanned || ready == 0 || EditorApplication.isPlaying))
            if (GUILayout.Button($"Swap {ready} matched character(s)", GUILayout.Height(30)))
                EditorApplication.delayCall += Swap;
    }

    static string Field(string label, string guid)
    {
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        var now = (GameObject)EditorGUILayout.ObjectField(label, old, typeof(GameObject), false);
        return now == null ? "" : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(now));
    }

    static string Problem(GameObject target)
    {
        if (target == null) return null;
        var animator = target.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            return target.name + " has no Humanoid avatar, so your animations would not play on it. Set its model to Humanoid first.";
        return null;
    }

    static string SelectedModel()
    {
        var path = Selection.activeObject == null ? "" : AssetDatabase.GetAssetPath(Selection.activeObject);
        return AssetImporter.GetAtPath(path) is ModelImporter ? path : null;
    }

    void MakeHumanoid(string path)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.SaveAndReimport();
        Debug.Log("[Character Swap] " + path + " is now Humanoid. Check Configure Avatar on it for red bones.");
        Repaint();
    }

    // ------------------------------------------------------------------ matching

    static HashSet<string> Words(string name)
    {
        var words = name.ToLowerInvariant().Replace("peasent", "peasant").Split('_', ' ', '-', ':', '.');
        return new HashSet<string>(words.Where(w => w.Length > 2 && w != "chr" && w != "gen" && w != "polygon" && w != "sidekick" && !w.All(char.IsDigit)));
    }

    static string Sex(HashSet<string> words) =>
        words.Any(w => w.StartsWith("fem") || w == "witch") ? "f" : words.Any(w => w.StartsWith("male") || w.StartsWith("masc")) ? "m" : "";

    void AutoMatch()
    {
        if (map.folder.Length == 0) { ShowNotification(new GUIContent("Pick the Sidekick prefab folder first")); return; }
        var candidates = AssetDatabase.FindAssets("t:Prefab", new[] { map.folder })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        foreach (var m in map.matches.Where(x => x.Target == null))
        {
            var want = Words(m.mesh.Length > 0 ? m.mesh : m.Label);
            var best = candidates.Select(c => new { c, words = Words(c.name) })
                .Where(x => Sex(x.words) == "" || Sex(want) == "" || Sex(x.words) == Sex(want))
                .Select(x => new { x.c, score = x.words.Count(w => w != "male" && w != "female" && want.Contains(w)) })
                .Where(x => x.score > 0).OrderByDescending(x => x.score).FirstOrDefault();
            if (best != null) m.Target = best.c;
        }
        Save();
    }

    void FillDefaults()
    {
        foreach (var m in map.matches.Where(x => x.Target == null && (!scanned || x.placed + x.referenced > 0)))
        {
            var sex = Sex(Words(m.mesh.Length > 0 ? m.mesh : m.Label));
            var guid = sex == "f" ? map.female : sex == "m" ? map.male : "";
            if (guid.Length > 0) m.newGuid = guid;
        }
        Save();
    }

    // ------------------------------------------------------------------ finding

    static bool IsCharacter(string path) =>
        (path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase) || path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase))
        && AssetDatabase.LoadAssetAtPath<GameObject>(path) is GameObject go && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;

    // Synty rig files hold every character and switch one on, so the mesh is part of who it is.
    static string ActiveMesh(GameObject instance, string assetPath)
    {
        if (!assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)) return "";
        var on = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.enabled && r.gameObject.activeSelf).ToList();
        return on.Count == 1 ? on[0].name : "";
    }

    Match Find(string path, string mesh)
    {
        var guid = AssetDatabase.AssetPathToGUID(path);
        var m = map.matches.FirstOrDefault(x => x.oldGuid == guid && x.mesh == mesh);
        if (m == null) map.matches.Add(m = new Match { oldGuid = guid, mesh = mesh });
        return m;
    }

    bool IsReplacement(string path)
    {
        var guid = AssetDatabase.AssetPathToGUID(path);
        return (map.folder.Length > 0 && path.StartsWith(map.folder + "/")) || guid == map.male || guid == map.female || map.matches.Any(m => m.newGuid == guid);
    }

    void Scan()
    {
        foreach (var m in map.matches) { m.placed = m.referenced = 0; m.files.Clear(); }
        if (!Visit(false)) return;
        scanned = true;
        map.matches = map.matches.OrderBy(m => m.Label).ToList();
        Save();
        Repaint();
    }

    void Swap()
    {
        if (!EditorUtility.DisplayDialog("Swap characters", "This rewrites scenes, prefabs and assets. Unity cannot undo it.\n\nHave you committed your work?", "Yes, swap", "Cancel")) return;
        Visit(true);
        Scan();
    }

    // One pass over everything, either counting or swapping.
    bool Visit(bool swap)
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        var setup = EditorSceneManager.GetSceneManagerSetup();
        var files = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Concat(AssetDatabase.FindAssets("t:Prefab t:ScriptableObject", PrefabRoots))
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
        var characters = new Dictionary<string, bool>();
        bool Character(string p) => characters.TryGetValue(p, out var yes) ? yes : characters[p] = IsCharacter(p);
        try
        {
            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                if (EditorUtility.DisplayCancelableProgressBar(swap ? "Swapping" : "Scanning", file, (float)i / files.Count)) return false;
                if (IsReplacement(file) || !AssetDatabase.GetDependencies(file, true).Any(d => d != file && Character(d))) continue;

                if (file.EndsWith(".unity"))
                {
                    var scene = EditorSceneManager.OpenScene(file, OpenSceneMode.Single);
                    if (Process(scene.GetRootGameObjects().ToList(), null, file, swap, Character))
                    {
                        EditorSceneManager.MarkSceneDirty(scene);
                        EditorSceneManager.SaveScene(scene);
                    }
                }
                else if (file.EndsWith(".prefab"))
                {
                    var root = PrefabUtility.LoadPrefabContents(file);
                    try
                    {
                        if (Process(new List<GameObject> { root }, root, file, swap, Character)) PrefabUtility.SaveAsPrefabAsset(root, file);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                }
                else
                {
                    foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(file))
                        if (asset is ScriptableObject) References(asset, file, swap, Character);
                }
            }
            if (swap) AssetDatabase.SaveAssets();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        return true;
    }

    bool Process(List<GameObject> roots, GameObject prefabRoot, string file, bool swap, System.Func<string, bool> character)
    {
        bool changed = false;
        var found = new List<GameObject>();
        foreach (var t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
        {
            var go = t.gameObject;
            if (go == prefabRoot || !PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
            // Characters inside another prefab are handled when that prefab is visited.
            if (PrefabUtility.GetOutermostPrefabInstanceRoot(go) != go) continue;
            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            if (character(path) && !IsReplacement(path)) found.Add(go);
        }

        foreach (var go in found)
        {
            var path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            var m = Find(path, ActiveMesh(go, path));
            if (!swap) { m.placed++; Note(m, file); continue; }
            var target = m.Target;
            if (target == null || Problem(target) != null) continue;
            Replace(go, target, roots, file);
            changed = true;
        }

        // Fields that point straight at a character prefab (spawners, lists).
        foreach (var c in roots.Where(r => r != null).SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            if (c != null) changed |= References(c, file, swap, character);
        return changed;
    }

    static void Note(Match m, string file)
    {
        if (!m.files.Contains(file)) m.files.Add(file);
    }

    bool References(Object holder, string file, bool swap, System.Func<string, bool> character)
    {
        var data = new SerializedObject(holder);
        var p = data.GetIterator();
        bool changed = false;
        while (p.Next(p.propertyType != SerializedPropertyType.String))
        {
            if (p.propertyType != SerializedPropertyType.ObjectReference || !(p.objectReferenceValue is GameObject go)) continue;
            if (!EditorUtility.IsPersistent(go) || go.transform.parent != null) continue;
            var path = AssetDatabase.GetAssetPath(go);
            if (!character(path) || IsReplacement(path)) continue;
            var m = Find(path, "");
            if (!swap) { m.referenced++; Note(m, file); continue; }
            var target = m.Target;
            if (target == null || Problem(target) != null) continue;
            p.objectReferenceValue = target;
            changed = true;
        }
        if (!changed) return false;
        data.ApplyModifiedPropertiesWithoutUndo();
        // Alternate colour materials belong to the old texture layout.
        if (holder.GetType().Name == "CharacterCatalog") ClearOldColors(holder);
        EditorUtility.SetDirty(holder);
        return true;
    }

    void ClearOldColors(Object catalog)
    {
        var data = new SerializedObject(catalog);
        var outfits = data.FindProperty("outfits");
        for (int i = 0; i < outfits.arraySize; i++)
        {
            var outfit = outfits.GetArrayElementAtIndex(i);
            var prefab = outfit.FindPropertyRelative("prefab").objectReferenceValue;
            if (prefab != null && map.matches.Any(m => m.Target == prefab)) outfit.FindPropertyRelative("colors").ClearArray();
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ replacing one placed character

    static void Replace(GameObject old, GameObject prefab, List<GameObject> roots, string file)
    {
        var oldAnimator = old.GetComponentInChildren<Animator>(true);
        var parent = old.transform.parent;
        var neu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, old.scene);
        neu.transform.SetParent(parent, false);
        neu.transform.SetSiblingIndex(old.transform.GetSiblingIndex());
        neu.transform.localPosition = old.transform.localPosition;
        neu.transform.localRotation = old.transform.localRotation;
        neu.transform.localScale = old.transform.localScale;
        neu.name = old.name;
        neu.tag = old.tag;
        neu.SetActive(old.activeSelf);
        if (old.layer != 0)
            foreach (var t in neu.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = old.layer;

        var newAnimator = neu.GetComponentInChildren<Animator>(true);
        if (oldAnimator != null)
        {
            newAnimator.runtimeAnimatorController = oldAnimator.runtimeAnimatorController;
            newAnimator.applyRootMotion = oldAnimator.applyRootMotion;
            newAnimator.updateMode = oldAnimator.updateMode;
            newAnimator.cullingMode = oldAnimator.cullingMode;
        }

        var bones = new Dictionary<Transform, Transform> { { old.transform, neu.transform } };
        if (oldAnimator != null && oldAnimator.isHuman)
        {
            newAnimator.Rebind();
            for (var bone = HumanBodyBones.Hips; bone < HumanBodyBones.LastBone; bone++)
            {
                var from = oldAnimator.GetBoneTransform(bone);
                var to = newAnimator.GetBoneTransform(bone);
                if (from != null && to != null) bones[from] = to;
            }
        }
        var byName = new Dictionary<string, Transform>();
        foreach (var t in neu.GetComponentsInChildren<Transform>(true))
            if (!byName.ContainsKey(t.name)) byName.Add(t.name, t);

        Transform MapTransform(Transform from)
        {
            if (bones.TryGetValue(from, out var to)) return to;
            return byName.TryGetValue(from.name, out to) ? to : null;
        }
        Transform NearestTransform(Transform from)
        {
            for (; from != null && from != old.transform; from = from.parent)
            {
                var to = MapTransform(from);
                if (to != null) return to;
            }
            return neu.transform;
        }

        // Things you added under the character (weapons, hats, markers) move across first.
        foreach (var added in PrefabUtility.GetAddedGameObjects(old))
        {
            var child = added.instanceGameObject.transform;
            child.SetParent(NearestTransform(child.parent), true);
        }

        // Then the components you added to it.
        var copies = new Dictionary<Component, Component>();
        foreach (var added in PrefabUtility.GetAddedComponents(old))
        {
            var component = added.instanceComponent;
            if (component == null || component is Animator) continue;
            var host = NearestTransform(component.transform).gameObject;
            var before = new HashSet<Component>(host.GetComponents<Component>());
            ComponentUtility.CopyComponent(component);
            ComponentUtility.PasteComponentAsNew(host);
            var copy = host.GetComponents<Component>().FirstOrDefault(c => !before.Contains(c));
            if (copy != null) copies[component] = copy;
            else Debug.LogWarning($"[Character Swap] {file}: could not copy {component.GetType().Name} from {old.name}");
        }

        Object Mapped(Object value)
        {
            var component = value as Component;
            var go = component != null ? component.gameObject : value as GameObject;
            if (go == null || EditorUtility.IsPersistent(go) || !go.transform.IsChildOf(old.transform)) return value;
            if (component != null && copies.TryGetValue(component, out var copy)) return copy;
            var to = MapTransform(go.transform);
            if (to == null) return null;
            if (value is GameObject) return to.gameObject;
            if (component is Transform) return to;
            return to.GetComponent(component.GetType());
        }

        // Point everything that used the old character (cameras, timelines, weapon sockets) at the new one.
        foreach (var holder in roots.Where(r => r != null && r != old).Append(neu).SelectMany(r => r.GetComponentsInChildren<Component>(true)).Distinct().ToList())
        {
            if (holder == null || holder is Transform || holder.transform.IsChildOf(old.transform)) continue;
            var data = new SerializedObject(holder);
            var p = data.GetIterator();
            bool dirty = false;
            while (p.Next(p.propertyType != SerializedPropertyType.String))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name == "m_GameObject" || p.name == "m_Script") continue;
                var value = p.objectReferenceValue;
                if (value == null) continue;
                var mapped = Mapped(value);
                if (mapped == value) continue;
                if (mapped == null) Debug.LogWarning($"[Character Swap] {file}: {holder.name}.{p.propertyPath} pointed at '{value.name}', which the new character lacks.");
                p.objectReferenceValue = mapped;
                dirty = true;
            }
            if (dirty) data.ApplyModifiedPropertiesWithoutUndo();
        }

        int index = roots.IndexOf(old);
        if (index >= 0) roots[index] = neu;
        DestroyImmediate(old);
    }
}
