using GameCore;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Loads another scene when a given cutscene ends, so a story beat can end somewhere else.
    /// Chapter 2: the bandit ambush cutscene ends and the player wakes up in the SimoneProperty scene.
    ///
    ///   engine.CutsceneEnded(cutsceneId)  ->  the SceneSystem fades out and loads Target at Spawn
    ///
    /// Put it on any object in the Bootstrap scene (it must exist while the cutscene plays, so not in the scene that is unloaded).
    /// The engine only reports that the cutscene ended; the scene change itself stays on the Unity side, like OpeningSceneTransition.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneTransitionOnCutscene : MonoBehaviour
    {
        [Tooltip("The cutscene id that triggers the change, e.g. bandit_ambush (JourneyToTheEndModel.CutsceneIds).")]
        public string cutsceneId = "bandit_ambush";
        [Tooltip("The scene to load, as listed in the UnitySceneLoader.")]
        public SceneId target = SceneId.SimoneProperty;
        [Tooltip("The SpawnPoint in that scene where the player arrives (the bed at Simone's).")]
        public SpawnId spawn = SpawnId.Default;
        public TransitionStyle style = TransitionStyle.Fade;
        [Tooltip("Optional: a cutscene to start as soon as the target scene has loaded (back to back cutscenes). Chapter 2: simone_wake.")]
        public string thenPlayCutscene = "simone_wake";
        [Tooltip("Off: a skipped cutscene does not change scene. Leave on: the story needs the player at Simone's either way.")]
        public bool alsoWhenSkipped = true;

        GameEngine engine;
        SceneFlow pendingFlow;

        void OnDestroy()
        {
            Unbind();
            if (pendingFlow != null) pendingFlow.SceneLoaded -= OnSceneLoaded;
        }

        // Polled like OpeningSceneTransition: the engine is replaced on scene and save loads, so this re-binds itself.
        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e == engine) return;
            Unbind();
            engine = e;
            if (engine != null) engine.CutsceneEnded += OnCutsceneEnded;
        }

        void Unbind()
        {
            if (engine != null) engine.CutsceneEnded -= OnCutsceneEnded;
            engine = null;
        }

        void OnCutsceneEnded(string id, bool skipped)
        {
            if (id != cutsceneId) return;
            if (skipped && !alsoWhenSkipped) return;

            var host = SceneFlowHost.Instance;
            if (host == null || host.Flow == null)
            {
                Debug.LogWarning("[SceneSystem] Cutscene '" + id + "' ended, but there is no SceneFlowHost. Is the Bootstrap scene running?", this);
                return;
            }

            if (target == SceneId.None)
            {
                Debug.LogWarning("[SceneSystem] " + name + " has no Target scene set.", this);
                return;
            }

            bool started = host.Flow.Go(SceneTransition.Normal(target, spawn, style));

            // Back to back cutscenes: the second one waits for the new scene, so it does not play over the old one while it unloads.
            if (started && !string.IsNullOrEmpty(thenPlayCutscene))
            {
                if (pendingFlow != null) pendingFlow.SceneLoaded -= OnSceneLoaded;
                pendingFlow = host.Flow;
                pendingFlow.SceneLoaded += OnSceneLoaded;
            }
        }

        void OnSceneLoaded(SceneId loaded)
        {
            if (loaded != target) return;
            pendingFlow.SceneLoaded -= OnSceneLoaded;
            pendingFlow = null;

            var e = EngineBootstrap.Engine;
            if (e != null) e.PlayCutscene(thenPlayCutscene);
        }
    }
}
