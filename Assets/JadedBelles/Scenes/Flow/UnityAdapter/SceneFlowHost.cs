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

        /// <summary>Set by a loaded save before this scene starts: boot there instead of at startScene.</summary>
        public static SceneFlowSnapshot PendingBoot;
        public static SceneStateStore.Snapshot PendingState;

        public SceneFlow Flow { get; private set; }
        public SceneStateStore State { get; } = new SceneStateStore();

        void Awake()
        {
            Instance = this;
            Flow = new SceneFlow(loader, fader, placer);
        }

        void Start()
        {
            var saved = PendingBoot;
            if (PendingState != null) State.Import(PendingState);
            PendingBoot = null;
            PendingState = null;
            if (saved != null) Flow.Boot(saved);
            else Flow.Boot(new SceneLocation(startScene, startSpawn));
        }
    }
}
