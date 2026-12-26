using System.Collections.Generic;
using Game.Vfx;
using GameUnity;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Tools > Game Engine: the VFX self-test, and a starter library filled with the Synty effects already in the project.</summary>
    public static class VfxMenu
    {
        const string LibraryPath = "Assets/Resources/VfxLibrary.asset";
        const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/FX/";

        [MenuItem("Tools/Game Engine/Run VFX self-test")]
        static void Run()
        {
            string report = VfxSelfTest.Run();
            if (report.Contains("FAIL")) Debug.LogError(report);
            else Debug.Log(report);
        }

        [MenuItem("Tools/Game Engine/Create VFX library")]
        public static void CreateLibrary()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VfxLibrary>(LibraryPath);
            if (existing != null)
            {
                Selection.activeObject = existing;
                Debug.Log("[VFX] " + LibraryPath + " already exists and was left as it is.");
                return;
            }

            var library = ScriptableObject.CreateInstance<VfxLibrary>();
            var entries = new List<VfxLibrary.Entry>();
            Add(entries, VfxIds.Fire, Generic + "FX_Fire_01.prefab", 0f);
            Add(entries, VfxIds.Smoke, Generic + "FX_Smoke_01.prefab", 0f);

            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            library.entries = entries.ToArray();
            AssetDatabase.CreateAsset(library, LibraryPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = library;
            Debug.Log("[VFX] Created " + LibraryPath + " with " + entries.Count + " effects. Drag your own prefabs in to replace the built-in looks.");
        }

        static void Add(List<VfxLibrary.Entry> list, string id, string path, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("[VFX] Not found, skipped: " + path); return; }
            list.Add(new VfxLibrary.Entry { id = id, prefab = prefab, offset = new Vector3(0f, height, 0f), scale = 1f });
        }
    }
}
