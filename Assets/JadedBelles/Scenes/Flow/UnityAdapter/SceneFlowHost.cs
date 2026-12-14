using UnityEngine;

namespace SceneSystem.Unity
{
    /// <summary>Lives in the persistent Bootstrap scene. Builds the SceneFlow and loads the first zone.</summary>
    public sealed class SceneFlowHost : MonoBehaviour
    {
        public static SceneFlowHost Instance { get; private set; }

        [SerializeField] UnitySceneLoader loader;
        [SerializeField] ScreenFader fader;
        [SerializeField] UnitySpawnPlacer placer;
        [SerializeField] SceneId startScene = SceneId.Home;
        [SerializeField] SpawnId startSpawn = SpawnId.Default;

        public SceneFlow Flow { get; private set; }
        public SceneStateStore State { get; } = new SceneStateStore();

        void Awake()
        {
            Instance = this;
            Flow = new SceneFlow(loader, fader, placer);
        }

        void Start()
        {
            // For a loaded save, call Flow.Boot(snapshot) instead and State.Import(...) first.
            Flow.Boot(new SceneLocation(startScene, startSpawn));
        }
    }
}
