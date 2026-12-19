using GameCore;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A fight the player is meant to lose (chapter 2: Simone's twins beat him). While the named quest step is Active and the player's health
    /// drops to the floor, the player becomes unhittable and the quest event Spar/lost is raised. The quest then plays the "kids_beat_you"
    /// cutscene; when it ends the player is healed to full and can be hit again.
    ///
    /// Tune the twins so one hit cannot take the player from above the floor to zero (the check runs once per frame).
    /// Put it on an object in the Bootstrap scene, next to SceneTransitionOnCutscene, so it survives the scene change.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScriptedLoss : MonoBehaviour
    {
        [Tooltip("The quest step that is the fight, e.g. spar_loss. Nothing happens while it is not Active.")]
        public string whileStepActive = "spar_loss";
        [Tooltip("The fight is lost when the player's health is at or below this fraction.")]
        [Range(0.05f, 0.5f)] public float healthFloor = 0.2f;
        public string eventType = "Spar";
        public string eventKey = "lost";
        [Tooltip("The player is healed and hittable again when this cutscene ends.")]
        public string restoreAfterCutscene = "kids_beat_you";

        GameEngine engine;
        bool waiting;

        void OnDestroy()
        {
            if (engine != null) engine.CutsceneEnded -= OnCutsceneEnded;
        }

        void Update()
        {
            var e = EngineBootstrap.Engine;
            var player = PlayerCombatLink.Combatant;
            if (e == null || player == null || waiting) return;

            var step = e.Quests.Get(whileStepActive);
            if (step == null || step.State != NodeState.Active) return;
            if (player.Health.Fraction > healthFloor) return;

            waiting = true;
            player.Health.Invulnerable = true;
            engine = e;
            engine.CutsceneEnded += OnCutsceneEnded;
            engine.RaiseQuestEvent(eventType, eventKey);
        }

        void OnCutsceneEnded(string id, bool skipped)
        {
            if (id != restoreAfterCutscene) return;
            engine.CutsceneEnded -= OnCutsceneEnded;
            engine = null;
            waiting = false;

            var player = PlayerCombatLink.Combatant;
            if (player == null) return;
            player.Health.Invulnerable = false;
            player.Health.SetFull();
        }
    }
}
