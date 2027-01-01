using Cutscenes.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cutscenes.EditorTools
{
    /// <summary>
    /// Moves the cutscene dialogue from uGUI to UI Toolkit in the open scene(s): adds a ToolkitCutsceneView next to each
    /// CutsceneBootstrapper, gives it the project's PanelSettings, points the bootstrapper at it and switches the old uGUI layer off.
    /// Safe to run twice. Undo works.
    /// </summary>
    public static class CutsceneToolkitSwitch
    {
        // [MenuItem("Tools/Journey3D/Cutscenes/Use UI Toolkit Cutscene View (Open Scenes)")]
        public static void Switch()
        {
            var panelSettings = FindPanelSettings();
            if (panelSettings == null)
                Debug.LogWarning("No UIDocument with Panel Settings was found in the open scenes. Assign Panel Settings on the new ToolkitCutsceneView by hand.");

            int count = 0;
            foreach (var bootstrapper in Object.FindObjectsByType<CutsceneBootstrapper>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var toolkit = bootstrapper.GetComponent<ToolkitCutsceneView>();
                if (toolkit == null) toolkit = Undo.AddComponent<ToolkitCutsceneView>(bootstrapper.gameObject);
                if (panelSettings != null && toolkit.PanelSettings == null)
                {
                    Undo.RecordObject(toolkit, "Cutscene panel settings");
                    toolkit.PanelSettings = panelSettings;
                    EditorUtility.SetDirty(toolkit);
                }

                var so = new SerializedObject(bootstrapper);
                var toolkitProp = so.FindProperty("toolkitView");
                if (toolkitProp != null) toolkitProp.objectReferenceValue = toolkit;

                // The old uGUI layer: switch its root off so only one cutscene UI exists.
                var viewProp = so.FindProperty("view");
                if (viewProp != null && viewProp.objectReferenceValue != null)
                {
                    var viewSo = new SerializedObject(viewProp.objectReferenceValue);
                    var rootProp = viewSo.FindProperty("root");
                    var oldRoot = rootProp != null ? rootProp.objectReferenceValue as GameObject : null;
                    if (oldRoot != null)
                    {
                        Undo.RecordObject(oldRoot, "Disable uGUI cutscene layer");
                        oldRoot.SetActive(false);
                    }
                }

                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(bootstrapper.gameObject.scene);
                count++;
            }
            Debug.Log("Cutscene UI: switched " + count + " bootstrapper(s) to UI Toolkit.");
        }

        static PanelSettings FindPanelSettings()
        {
            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (doc.panelSettings != null) return doc.panelSettings;
            return null;
        }
    }
}
