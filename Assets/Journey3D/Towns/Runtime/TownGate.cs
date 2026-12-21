using UnityEngine;
using UnityEngine.Events;

namespace Journey3D.Towns
{
    public enum TownGateKind { Both, EntranceOnly, ExitOnly }

    /// <summary>
    /// A way into or out of the town: a trigger volume plus an arrival point just inside it.
    /// Tag the player "Player". Hook up OnPlayerEntered in the inspector (load a scene, start a cutscene, advance a quest...).
    /// To load another scene, add a SceneTransitionTrigger to the same object: it only needs the trigger collider that is already here.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class TownGate : MonoBehaviour
    {
        [Tooltip("Unique within the town, e.g. North, South, Harbour, MineMouth.")]
        public string gateId = "Gate";
        public TownGateKind kind = TownGateKind.Both;
        [Tooltip("Where the player stands when arriving here. Sits slightly inside the town, away from the trigger.")]
        public Transform arrivalPoint;
        [Tooltip("Raised when the Player walks into the trigger.")]
        public UnityEvent OnPlayerEntered;

        void Reset()
        {
            var c = GetComponent<BoxCollider>();
            c.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (OnPlayerEntered != null) OnPlayerEntered.Invoke();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = kind == TownGateKind.ExitOnly ? Color.red : kind == TownGateKind.EntranceOnly ? Color.green : Color.cyan;
            var c = GetComponent<BoxCollider>();
            if (c != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawWireCube(c.center, c.size);
                Gizmos.matrix = Matrix4x4.identity;
            }
            if (arrivalPoint != null)
            {
                Gizmos.DrawWireSphere(arrivalPoint.position, 0.4f);
                Gizmos.DrawLine(transform.position, arrivalPoint.position);
            }
        }
    }
}
