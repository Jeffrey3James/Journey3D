using GameUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GameEditor
{
    /// <summary>One-click setup, plus Play mode buttons to try each look without crafting it.</summary>
    [CustomEditor(typeof(ArmorVisuals))]
    public sealed class ArmorVisualsEditor : Editor
    {
        const string CatalogPath = "Assets/JadedBelles/Game/ArmorVisuals.asset";
        const string VestBody = "Assets/Synty/PolygonGeneric/Prefabs/Characters/SM_Gen_Chr_Peasent_Male_01.prefab";
        const string CapPart = "Assets/PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Hunter_Hat_Male_01.prefab";

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var visuals = (ArmorVisuals)target;
            if (!Application.isPlaying || visuals.catalog == null) return;

            GUILayout.Space(8);
            GUILayout.Label("Preview (inventory is not changed)", EditorStyles.boldLabel);
            foreach (var entry in visuals.catalog.entries)
                if (GUILayout.Button(entry.itemId)) visuals.Show(entry.itemId);
            if (GUILayout.Button("Show all")) visuals.Show(visuals.catalog.entries.ConvertAll(e => e.itemId).ToArray());
            if (GUILayout.Button("Base body")) visuals.Show();
        }

        [MenuItem("JadedBelles/Armor/Set Up Player Armor Visuals")]
        static void SetUp()
        {
            var player = FindAnyObjectByType<PlayerController3D>(FindObjectsInactive.Include);
            if (player == null)
            {
                EditorUtility.DisplayDialog("Armor", "Open a scene with the 3D player first (Bootstrap).", "OK");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ArmorVisualCatalog>(CatalogPath);
            if (catalog == null)
            {
                // Placeholder looks for the SampleArmor ids. Change them in the Inspector.
                catalog = CreateInstance<ArmorVisualCatalog>();
                catalog.entries.Add(new ArmorVisualCatalog.Entry { itemId = "pelt_vest", body = Load(VestBody) });
                var cap = new ArmorVisualCatalog.Entry { itemId = "fur_cap" };
                cap.parts.Add(new ArmorVisualCatalog.Part { prefab = Load(CapPart) });
                catalog.entries.Add(cap);
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                AssetDatabase.SaveAssets();
            }

            var visuals = player.GetComponent<ArmorVisuals>();
            if (visuals == null) visuals = Undo.AddComponent<ArmorVisuals>(player.gameObject);
            Undo.RecordObject(visuals, "Set up armor visuals");
            visuals.catalog = catalog;
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            Selection.activeGameObject = player.gameObject;
        }

        static GameObject Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) Debug.LogWarning("[Armor] Missing " + path);
            return asset;
        }
    }
}
