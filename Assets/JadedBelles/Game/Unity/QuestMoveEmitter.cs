using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Put this on the player. Once the player has walked "distance" units from where they started, it raises one
    /// quest event (default: Reach / intro_walk), which completes the "Look around" step and lets the next step
    /// (Dad's cutscene) begin. No collider or scene trigger needed.
    /// </summary>
    public sealed class QuestMoveEmitter : MonoBehaviour
    {
        [Tooltip("How far the player must walk before the event fires (world units).")]
        public float distance = 1.5f;
        public string eventType = "Reach";
        public string eventKey = "intro_walk";

        Vector2 origin;
        bool started;
        bool fired;

        void Update()
        {
            if (fired) return;

            var engine = EngineBootstrap.Engine;
            if (engine == null) return;

            // Measure from where the player is on the first frame the engine exists.
            if (!started)
            {
                origin = transform.position;
                started = true;
                return;
            }

            // Being pushed around while a cutscene or menu is up should not count as walking.
            if (engine.UiBlocking) { origin = transform.position; return; }

            if (((Vector2)transform.position - origin).sqrMagnitude < distance * distance) return;

            fired = true;
            engine.RaiseQuestEvent(eventType, eventKey);
        }
    }
}
