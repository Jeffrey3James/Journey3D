using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SceneSystem.Unity
{
    /// <summary>Additive scene loader. Fill the list in the Inspector (one row per SceneId).</summary>
    public sealed class UnitySceneLoader : MonoBehaviour, ISceneLoader
    {
        [Serializable]
        public struct Entry
        {
            public SceneId id;
            public string sceneName;   // must be in Build Settings
            public SceneKind kind;
        }

        [SerializeField] Entry[] scenes = new Entry[0];

        public SceneRegistry Registry { get; private set; }

        void Awake()
        {
            Registry = new SceneRegistry();
            foreach (var e in scenes)
                Registry.Register(new SceneDefinition(e.id, e.sceneName, e.kind));

            foreach (var missing in Registry.FindMissing())
                Debug.LogWarning($"[SceneSystem] SceneId.{missing} has no scene assigned in UnitySceneLoader.");
        }

        public void Load(SceneId scene, Action onLoaded) => StartCoroutine(LoadRoutine(scene, onLoaded));
        public void Unload(SceneId scene, Action onUnloaded) => StartCoroutine(UnloadRoutine(scene, onUnloaded));

        IEnumerator LoadRoutine(SceneId id, Action onLoaded)
        {
            string name = Registry.Get(id).UnitySceneName;
            AsyncOperation op = SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
            while (!op.isDone) yield return null;

            // New scene becomes active so its lighting/skybox settings are used.
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(name));
            onLoaded?.Invoke();
        }

        IEnumerator UnloadRoutine(SceneId id, Action onUnloaded)
        {
            string name = Registry.Get(id).UnitySceneName;
            AsyncOperation op = SceneManager.UnloadSceneAsync(name);
            while (op != null && !op.isDone) yield return null;
            onUnloaded?.Invoke();
        }
    }
}
