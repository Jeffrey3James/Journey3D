using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Raises a quest event from the scene without code. Call Emit() from a UnityEvent (an enemy's death, a pickup),
    /// or tick "emitOnTrigger" and put it on a trigger collider (2D or 3D): a cow entering the barn zone emits Herd/cow.
    /// </summary>
    public sealed class QuestEventEmitter : MonoBehaviour
    {
        public string eventType = "Reach";
        public string eventKey = "";
        public int amount = 1;
        public bool emitOnTrigger;
        public string onlyForTag = "";      // empty = anything that enters
        public bool once = true;

        bool fired;

        public void Emit()
        {
            if (once && fired) return;
            fired = true;
            var e = EngineBootstrap.Engine;
            if (e != null) e.RaiseQuestEvent(eventType, eventKey, amount);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!emitOnTrigger) return;
            if (onlyForTag.Length > 0 && !other.CompareTag(onlyForTag)) return;
            Emit();
        }

        // 3D version of the same trigger (a trigger Collider on this object; the mover needs a CharacterController or Rigidbody).
        void OnTriggerEnter(Collider other)
        {
            if (!emitOnTrigger) return;
            if (onlyForTag.Length > 0 && !other.CompareTag(onlyForTag)) return;
            Emit();
        }
    }
}
