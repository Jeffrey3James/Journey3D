using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Editor testing only: after a "Play ..." chapter button, waits for Bootstrap to load its first scene and then
    /// travels to the chapter zone through the normal SceneFlow. Never exists in a build.
    /// </summary>
    public sealed class ChapterPlayRequest : MonoBehaviour
    {
        public const string Key = "Journey3D.PlayChapter";

#if UNITY_EDITOR
        SceneId target;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var id = (SceneId)UnityEditor.SessionState.GetInt(Key, 0);
            if (id == SceneId.None) return;
            UnityEditor.SessionState.EraseInt(Key);

            var go = new GameObject("ChapterPlayRequest");
            DontDestroyOnLoad(go);
            go.AddComponent<ChapterPlayRequest>().target = id;
        }

        void Update()
        {
            var host = SceneFlowHost.Instance;
            if (host == null || host.Flow == null) return;
            // Go returns false until the first scene has finished loading.
            if (host.Flow.Go(SceneTransition.Normal(target, SpawnId.Default))) Destroy(gameObject);
        }
#endif
    }
}
