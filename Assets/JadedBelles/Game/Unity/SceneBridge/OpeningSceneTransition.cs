using GameCore;
using Interactions;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Makes a gate, door or window load another scene when the player opens it.
    /// Put it on the same object as its OpeningAuthoring (for example the PropertyGate).
    ///
    ///   the opening goes from shut to open  ->  the SceneSystem fades out and loads Target at Spawn
    ///
    /// An opening that is already open when this object appears does nothing, so loading a save or coming back to the
    /// scene never sends the player away by itself. By default the opening is shut again after the transition, so it
    /// works again next time. The opening's own rules still apply: if it is locked, a key or a quest unlock comes first.
    /// </summary>
    [RequireComponent(typeof(OpeningAuthoring))]
    [DisallowMultipleComponent]
    public sealed class OpeningSceneTransition : MonoBehaviour
    {
        [Tooltip("The scene to load, as listed in the UnitySceneLoader.")]
        public SceneId target;
        [Tooltip("The SpawnPoint in that scene where the player arrives.")]
        public SpawnId spawn = SpawnId.Default;
        public TransitionStyle style = TransitionStyle.Fade;
        [Tooltip("On: the opening shuts itself again after the transition, so it can be used again when the player comes back.")]
        public bool shutAfter = true;

        OpeningAuthoring authoring;
        GameEngine engine;
        Opening bound;
        bool wasOpen;
        bool shutNext;

        void Awake()
        {
            authoring = GetComponent<OpeningAuthoring>();
        }

        void OnDestroy()
        {
            Unbind();
        }

        void Update()
        {
            Bind();

            // Shut it from here and not from inside the event, so the change is never made while it is still being reported.
            if (shutNext && bound != null)
            {
                shutNext = false;
                bound.Close();
            }
        }

        // Polled like OpeningView: the engine and its interactables are replaced on scene and save loads, so this re-binds itself.
        void Bind()
        {
            var e = EngineBootstrap.Engine;
            if (e != engine) engine = e;

            Opening opening = null;
            if (engine != null)
            {
                var it = engine.Interactions.Get(authoring.id);
                var door = it == null ? null : it.Action as OpeningAction;
                if (door != null) opening = door.Opening;
            }
            if (opening == bound) return;

            Unbind();
            bound = opening;
            if (bound == null) return;
            bound.Changed += OnChanged;
            wasOpen = bound.IsOpen;   // however it starts, that is not a reason to leave
        }

        void Unbind()
        {
            if (bound != null) bound.Changed -= OnChanged;
            bound = null;
        }

        void OnChanged()
        {
            bool open = bound.IsOpen;
            bool justOpened = open && !wasOpen;
            wasOpen = open;
            if (!justOpened) return;

            var host = SceneFlowHost.Instance;
            if (host == null || host.Flow == null)
            {
                Debug.LogWarning("[SceneSystem] " + name + " opened, but there is no SceneFlowHost. Is the Bootstrap scene running?", this);
                return;
            }

            if (target == SceneId.None)
            {
                Debug.LogWarning("[SceneSystem] " + name + " has no Target scene set.", this);
                return;
            }

            if (host.Flow.Go(SceneTransition.Normal(target, spawn, style)) && shutAfter)
                shutNext = true;
        }
    }
}
