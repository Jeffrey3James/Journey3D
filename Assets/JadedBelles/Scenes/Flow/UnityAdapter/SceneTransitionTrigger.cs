using UnityEngine;

namespace SceneSystem.Unity
{
    /// <summary>
    /// A door, cave mouth, or zone-edge strip. Add a trigger Collider, tag the player "Player".
    /// Zone edge: Kind=Normal. Dungeon entrance: Kind=Enter (+ returnSpawn). Dungeon exit: Kind=Exit.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SceneTransitionTrigger : MonoBehaviour
    {
        [SerializeField] TransitionKind kind = TransitionKind.Normal;
        [SerializeField] SceneId target;
        [SerializeField] SpawnId targetSpawn = SpawnId.Default;
        [SerializeField] SpawnId returnSpawn = SpawnId.Default; // Enter only
        [SerializeField] TransitionStyle style = TransitionStyle.Fade;

        /// <summary>The scene this leads to (None for an exit).</summary>
        public SceneId Target => target;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            SceneTransition t;
            switch (kind)
            {
                case TransitionKind.Enter: t = SceneTransition.Enter(target, targetSpawn, returnSpawn, style); break;
                case TransitionKind.Exit:  t = SceneTransition.Exit(style); break;
                default:                   t = SceneTransition.Normal(target, targetSpawn, style); break;
            }

            // Go() ignores the call if a transition is already running, so double-triggers are harmless.
            SceneFlowHost.Instance.Flow.Go(t);
        }
    }
}
