using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Follows one quest step. While the step is Active it wakes the listed enemies; once the step is Active or
    /// Completed it unlocks the listed gate. It reads the quest state, so it also works after a save load.
    /// </summary>
    public sealed class DenStepSwitch : MonoBehaviour
    {
        public string stepId;
        [Tooltip("Opening id to unlock. Empty = none.")]
        public string unlocksOpening;
        [Tooltip("Placed inactive in the scene; switched on when the step becomes Active.")]
        public GameObject[] wake;

        bool woke;

        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e == null) return;
            var node = e.Quests.Get(stepId);
            if (node == null) return;

            bool active = node.State == NodeState.Active;
            if (!string.IsNullOrEmpty(unlocksOpening) && (active || node.State == NodeState.Completed))
                e.UnlockOpening(unlocksOpening);   // does nothing once unlocked

            if (!active || woke || wake == null) return;
            woke = true;
            foreach (var go in wake) if (go != null) go.SetActive(true);
        }
    }
}
