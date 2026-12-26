using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AllIn1Assets
{
	//The demo scenes carry components for every pipeline (Post Processing v2, URP and HDRP volumes, the Input System module); the ones whose package this project lacks are removed from builds and Play mode, never from the saved scene
	public class DemoMissingScriptsStripper : IProcessSceneWithReport
	{
		private const string SUITE_FOLDER = "/AllIn1Assets/";

		public int callbackOrder => 0;

		public void OnProcessScene(Scene scene, BuildReport report)
		{
			//With scene reload off, Play mode runs on the open scene itself, and a save would drop the components from the demo
			if (report == null && EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableSceneReload) != 0) return;
			if (!scene.path.Replace('\\', '/').Contains(SUITE_FOLDER)) return;

			foreach (GameObject root in scene.GetRootGameObjects())
			{
				foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
				{
					if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
					{
						GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
					}
				}
			}
		}
	}
}
