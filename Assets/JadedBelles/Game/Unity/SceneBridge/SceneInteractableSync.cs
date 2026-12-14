using System.Collections.Generic;
using GameCore;
using SceneSystem;
using SceneSystem.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameUnity
{
    /// <summary>
    /// Connects the SceneSystem to the engine's interactables. Put one in the persistent Bootstrap scene, next to
    /// EngineBootstrap and SceneFlowHost.
    ///
    ///   a zone scene finishes loading  ->  every authoring component in it (Talk, Use, Pick, Open...) is registered
    ///   a zone scene is about to go    ->  those interactables are removed again
    ///
    /// A used one-shot interactable (once = on) stays used while its scene is away and across saves, so a gate you
    /// opened stays open when you walk back. Interactable ids must be unique across ALL scenes.
    ///
    /// Delete this folder if you don't use the SceneSystem; nothing else depends on it.
    /// </summary>
    public sealed class SceneInteractableSync : MonoBehaviour
    {
        GameEngine engine;
        SceneFlow flow;
        readonly Dictionary<SceneId, List<string>> registered = new Dictionary<SceneId, List<string>>();

        void Update()
        {
            if (engine != null) return;
            var e = EngineBootstrap.Engine;
            var host = SceneFlowHost.Instance;
            if (e == null || host == null || host.Flow == null) return;

            engine = e;
            flow = host.Flow;
            flow.SceneLoaded += OnSceneLoaded;
            flow.SceneUnloading += OnSceneUnloading;

            // If the first zone finished loading before this component woke up, catch up now.
            if (flow.HasScene) OnSceneLoaded(flow.Current.Scene);
        }

        void OnSceneLoaded(SceneId id)
        {
            // Moving within the same scene fires this again; there is nothing new to register.
            if (registered.ContainsKey(id)) return;

            // The loader makes the new zone the active scene before this event, so the active scene is the one that just arrived.
            registered[id] = SceneInteractableBinder.RegisterScene(engine, SceneManager.GetActiveScene());
        }

        void OnSceneUnloading(SceneId id)
        {
            List<string> ids;
            if (!registered.TryGetValue(id, out ids)) return;
            for (int i = 0; i < ids.Count; i++) engine.RemoveInteractable(ids[i]);
            registered.Remove(id);
        }

        void OnDestroy()
        {
            if (flow == null) return;
            flow.SceneLoaded -= OnSceneLoaded;
            flow.SceneUnloading -= OnSceneUnloading;
        }
    }
}
