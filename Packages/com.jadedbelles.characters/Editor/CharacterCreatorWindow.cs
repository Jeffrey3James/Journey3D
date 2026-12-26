using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace JadedBelles.Characters.EditorTools
{
    /// <summary>JadedBelles > Character Creator. Pick a body and parts, watch the preview, save a prefab.</summary>
    public sealed class CharacterCreatorWindow : EditorWindow
    {
        [SerializeField] CharacterRecipe recipe = new CharacterRecipe();
        [SerializeField] RuntimeAnimatorController animator;
        [SerializeField] string folder = "Assets/JadedBelles/Characters";

        readonly List<string> bodies = new List<string>();   // ids are asset GUIDs
        readonly Dictionary<PartSlot, List<string>> parts = new Dictionary<PartSlot, List<string>>();
        readonly List<string> materials = new List<string>();
        GameObject preview;
        Material previewTint;
        Vector2 scroll;

        [MenuItem("JadedBelles/Character Creator")]
        static void Open() { GetWindow<CharacterCreatorWindow>("Character Creator"); }

        void OnEnable() { Scan(); Rebuild(); }
        void OnDisable() { ClearPreview(); }

        void Scan()
        {
            bodies.Clear(); parts.Clear(); materials.Clear();
            foreach (PartSlot slot in Enum.GetValues(typeof(PartSlot))) parts[slot] = new List<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                if (file.Contains("_Chr_Attach_") || file.Contains("_Wep_"))
                    parts[CharacterRules.SlotFor(file)].Add(guid);
                else if (file.Contains("_Chr_"))
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) bodies.Add(guid);
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
                if (AssetDatabase.GUIDToAssetPath(guid).Contains("Polygon")) materials.Add(guid);
            if (string.IsNullOrEmpty(recipe.bodyId) && bodies.Count > 0) recipe.bodyId = bodies[0];
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();

            recipe.name = EditorGUILayout.DelayedTextField("Name", recipe.name);
            recipe.bodyId = Pick("Body", recipe.bodyId, bodies, false);
            recipe.materialId = Pick("Color scheme", recipe.materialId, materials, true);
            var tint = EditorGUILayout.ColorField("Tint (whole body)", new Color(recipe.tintR, recipe.tintG, recipe.tintB));
            recipe.tintR = tint.r; recipe.tintG = tint.g; recipe.tintB = tint.b;
            recipe.height = EditorGUILayout.Slider("Height", recipe.height, 0.7f, 1.4f);
            recipe.width = EditorGUILayout.Slider("Build", recipe.width, 0.7f, 1.4f);
            recipe.headSize = EditorGUILayout.Slider("Head size", recipe.headSize, 0.7f, 1.5f);

            GUILayout.Space(8);
            foreach (var pair in parts)
            {
                if (pair.Value.Count == 0) continue;
                var choice = recipe.Part(pair.Key);
                choice.partId = Pick(ObjectNames.NicifyVariableName(pair.Key.ToString()), choice.partId, pair.Value, true);
                if (string.IsNullOrEmpty(choice.partId)) continue;
                EditorGUI.indentLevel++;
                var move = EditorGUILayout.Vector3Field("Offset", new Vector3(choice.x, choice.y, choice.z));
                var turn = EditorGUILayout.Vector3Field("Rotation", new Vector3(choice.pitch, choice.yaw, choice.roll));
                choice.x = move.x; choice.y = move.y; choice.z = move.z;
                choice.pitch = turn.x; choice.yaw = turn.y; choice.roll = turn.z;
                choice.size = EditorGUILayout.Slider("Size", choice.size, 0.5f, 2f);
                EditorGUI.indentLevel--;
            }

            GUILayout.Space(8);
            animator = (RuntimeAnimatorController)EditorGUILayout.ObjectField("Animator", animator, typeof(RuntimeAnimatorController), false);
            folder = EditorGUILayout.TextField("Save to", folder);
            if (EditorGUI.EndChangeCheck()) Rebuild();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Randomize"))
            {
                CharacterRules.Randomize(recipe, bodies, parts, new System.Random());
                Rebuild();
            }
            if (GUILayout.Button("Load selected prefab")) LoadSelected();
            if (GUILayout.Button("Rescan art")) { Scan(); Rebuild(); }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("Save as Prefab", GUILayout.Height(32))) Save();
            EditorGUILayout.EndScrollView();
        }

        static string Pick(string label, string current, List<string> ids, bool allowNone)
        {
            var values = new List<string>(ids);
            if (allowNone) values.Insert(0, "");
            var names = values.Select(id => id == "" ? "None" : Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            int index = EditorGUILayout.Popup(label, Mathf.Max(0, values.IndexOf(current)), names);
            return values.Count > 0 ? values[index] : "";
        }

        static T Load<T>(string guid) where T : UnityEngine.Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }

        GameObject Build()
        {
            var built = CharacterBuilder.Build(recipe, Load<GameObject>, Load<Material>);
            if (built == null) return null;
            var a = built.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                if (a == null) a = built.transform.GetChild(0).gameObject.AddComponent<Animator>();
                a.runtimeAnimatorController = animator;
            }
            return built;
        }

        static void ApplyTint(GameObject character, Material tinted)
        {
            foreach (var r in character.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = tinted;
        }

        Material Tinted(GameObject character)
        {
            var body = character.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!recipe.Tinted || body == null || body.sharedMaterial == null) return null;
            var copy = new Material(body.sharedMaterial);
            var color = new Color(recipe.tintR, recipe.tintG, recipe.tintB);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", color);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", color);
            return copy;
        }

        void Rebuild()
        {
            ClearPreview();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            preview = Build();
            if (preview == null) return;
            previewTint = Tinted(preview);
            if (previewTint != null) ApplyTint(preview, previewTint);
            foreach (var t in preview.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            Selection.activeGameObject = preview;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }

        void ClearPreview()
        {
            if (preview != null) DestroyImmediate(preview);
            if (previewTint != null) DestroyImmediate(previewTint);
        }

        void LoadSelected()
        {
            var go = Selection.activeGameObject;
            var identity = go != null ? go.GetComponent<CharacterIdentity>() : null;
            if (identity == null) { ShowNotification(new GUIContent("Select a saved character prefab first")); return; }
            recipe = JsonUtility.FromJson<CharacterRecipe>(JsonUtility.ToJson(identity.recipe));
            var a = go.GetComponentInChildren<Animator>();
            animator = a != null ? a.runtimeAnimatorController : null;
            Rebuild();
        }

        void Save()
        {
            string file = string.Join("_", recipe.name.Split(Path.GetInvalidFileNameChars())).Trim();
            if (file == "" || !folder.StartsWith("Assets")) { ShowNotification(new GUIContent("Need a name and a folder under Assets")); return; }
            string path = folder.TrimEnd('/') + "/" + file + ".prefab";
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Character Creator", "Replace " + path + "?", "Replace", "Cancel")) return;

            var built = Build();
            if (built == null) { ShowNotification(new GUIContent("Pick a body first")); return; }
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var tinted = Tinted(built);
            if (tinted != null)
            {
                string matPath = folder.TrimEnd('/') + "/" + file + "_Tint.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (existing == null) AssetDatabase.CreateAsset(tinted, matPath);
                else { EditorUtility.CopySerialized(tinted, existing); DestroyImmediate(tinted); tinted = existing; }
                ApplyTint(built, tinted);
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(built, path);
            DestroyImmediate(built);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(saved);
            ShowNotification(new GUIContent(saved != null ? "Saved " + file : "Save failed, see Console"));
        }
    }
}
