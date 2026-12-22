using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Switches its target on when a quest step becomes Active, so enemies are not killed and triggers are not used up
    /// before the step can count them. Optionally plays a cutscene at that moment.
    /// Keep this on an object that stays active; the target is a child.
    /// </summary>
    public sealed class ActivateWhileStep : MonoBehaviour
    {
        public string stepId;
        public GameObject target;
        [Tooltip("Hide the target again once the step is over.")]
        public bool hideAfter;
        public string playCutscene;

        bool shown;

        void Update()
        {
            var e = EngineBootstrap.Engine;
            var step = e == null ? null : e.Quests.Get(stepId);
            if (step == null) return;

            bool active = step.State == NodeState.Active;
            if (active && !shown)
            {
                shown = true;
                if (target != null) target.SetActive(true);
                if (!string.IsNullOrEmpty(playCutscene) && !e.HasSeenCutscene(playCutscene)) e.PlayCutscene(playCutscene);
            }
            else if (!active && shown && hideAfter && target != null) target.SetActive(false);
        }
    }
}
