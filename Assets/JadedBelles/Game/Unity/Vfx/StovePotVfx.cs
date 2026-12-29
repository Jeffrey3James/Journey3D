using CraftingSystem.Cooking.Kitchen;
using UnityEngine;

namespace GameUnity
{
    /// <summary>Plays the pot's effects from the stove's cooking state. Put it on a child of the stove interactable.</summary>
    public sealed class StovePotVfx : MonoBehaviour
    {
        [Tooltip("The stove's interactable id. Empty = read it from the parent.")]
        public string stoveId;
        public ParticleSystem flame, steam, bubbles, ready, smoke;
        [Tooltip("Smoke starts this far (0 to 1) through the burn window.")]
        [Range(0f, 1f)] public float smokeAt = 0.5f;

        void Start()
        {
            if (!string.IsNullOrEmpty(stoveId)) return;
            var source = GetComponentInParent<InteractableAuthoring>();
            if (source != null) stoveId = source.id;
            else Debug.LogWarning("StovePotVfx needs a stove id, or a stove interactable as its parent.", this);
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            Stove stove = null;
            if (engine != null && !string.IsNullOrEmpty(stoveId)) engine.Stoves.TryGetValue(stoveId, out stove);

            var phase = stove != null ? stove.Phase : StovePhase.Empty;
            bool on = stove != null && stove.IsOn;
            bool hasContents = phase != StovePhase.Empty && phase != StovePhase.Burnt;

            Set(flame, on);
            Set(steam, on && hasContents);
            Set(bubbles, on && hasContents);
            Set(ready, phase == StovePhase.Done);
            Set(smoke, phase == StovePhase.Burnt || (phase == StovePhase.Done && stove.BurnFraction >= smokeAt));
        }

        static void Set(ParticleSystem system, bool play)
        {
            if (system == null) return;
            if (play) { if (!system.isEmitting) system.Play(); }
            else if (system.isEmitting) system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
