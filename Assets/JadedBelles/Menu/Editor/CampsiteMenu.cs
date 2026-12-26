using GameMenus;
using UnityEditor;
using UnityEngine;

public static class CampsiteMenu
{
    [MenuItem("JadedBelles/Party/Place Campsite")]
    static void Place()
    {
        var go = new GameObject("Campsite", typeof(Campsite), typeof(Light));
        var light = go.GetComponent<Light>();
        light.color = new Color(1f, 0.55f, 0.2f);
        light.range = 6f;
        if (SceneView.lastActiveSceneView != null) go.transform.position = SceneView.lastActiveSceneView.pivot;
        Undo.RegisterCreatedObjectUndo(go, "Place Campsite");
        Selection.activeGameObject = go;
    }
}
