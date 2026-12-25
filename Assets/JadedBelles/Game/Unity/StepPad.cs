using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A spot that does something for one quest step: stand on it (or hold it for a while) while the step is Active and it
    /// raises the quest event once. Walking over it at any other time does nothing, so it cannot be used up early.
    /// </summary>
    public sealed class StepPad : MonoBehaviour
    {
        public string stepId;
        public string eventType = "Reach";
        public string eventKey = "";
        public float radius = 2.5f;
        [Tooltip("0 = fires as soon as you step on it. Leaving the spot starts the count again.")]
        public float holdSeconds;
        public string hint;
        [Tooltip("A child shown only while this pad is waiting for you.")]
        public GameObject marker;
        [Tooltip("Optional. Hidden once the pad has fired, for example a cache that gets destroyed.")]
        public GameObject hideWhenDone;

        float held;
        bool inside, done;

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            var step = engine == null || done ? null : engine.Quests.Get(stepId);
            bool waiting = step != null && step.State == NodeState.Active;
            if (marker != null && marker.activeSelf != waiting) marker.SetActive(waiting);

            var player = PlayerCombat3D.Instance;
            bool here = false;
            if (waiting && player != null)
            {
                var d = player.transform.position - transform.position;
                here = d.x * d.x + d.z * d.z <= radius * radius;
            }
            if (!here) { held = 0f; inside = false; return; }

            if (!inside && !string.IsNullOrEmpty(hint)) engine.ShowToast(hint);
            inside = true;
            if (engine.UiBlocking || engine.Conversation.Active) return;

            held += Time.deltaTime;
            if (held < holdSeconds) return;
            done = true;
            if (marker != null) marker.SetActive(false);
            if (hideWhenDone != null) hideWhenDone.SetActive(false);
            engine.RaiseQuestEvent(eventType, eventKey, 1);
        }
    }
}
