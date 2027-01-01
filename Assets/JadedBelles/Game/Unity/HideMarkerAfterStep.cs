using MapsUnity;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Takes this object's map marker away once a quest step is completed. Only the marker goes:
    /// the object itself (for example a scene entrance) keeps working.
    /// </summary>
    [RequireComponent(typeof(MapTracker))]
    public sealed class HideMarkerAfterStep : MonoBehaviour
    {
        [Tooltip("The quest step id, e.g. defeat_banyorp.")]
        public string stepId = "defeat_banyorp";

        MapTracker marker;

        void Awake() { marker = GetComponent<MapTracker>(); }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            var step = engine.Quests.Get(stepId);
            bool show = step == null || step.State != NodeState.Completed;
            if (marker.enabled != show) marker.enabled = show;
        }
    }
}
