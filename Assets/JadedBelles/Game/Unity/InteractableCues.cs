using GameCore;
using Interactions;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Sound and animation for any interactable that is not a door (a stove, a chest, a well, an NPC, a pickup).
    /// Put it next to the InteractableAuthoring. Doors, gates and windows use OpeningView instead, which knows about open, shut and locked.
    ///   Used      -> the use sound, the Animator trigger "Use", and a small squash-and-stretch pulse if ticked
    ///   Rejected  -> the rejected sound and the trigger "Rejected" (the press was gated: "Not now.")
    /// "Used" fires on every press the engine accepts, so a once-only object plays it once.
    /// </summary>
    [RequireComponent(typeof(InteractableAuthoring))]
    [DisallowMultipleComponent]
    public sealed class InteractableCues : MonoBehaviour
    {
        [Header("Sounds")]
        public CueSound useSound = new CueSound();
        public CueSound rejectedSound = new CueSound();
        [Range(0f, 1f)] public float spatialBlend = 1f;
        public float minDistance = 3f;
        public float maxDistance = 25f;

        [Header("Animator (optional)")]
        public Animator animator;
        public string useTrigger = "Use";
        public string rejectedTrigger = "Rejected";

        [Header("Pulse (no Animator needed)")]
        [Tooltip("Squashes the object for a moment when it is used. Good for a pickup, a button, a barrel.")]
        public bool pulseOnUse;
        public float pulseScale = 1.12f;
        public float pulseSeconds = 0.2f;

        InteractableAuthoring authoring;
        AudioSource source;
        GameEngine engine;
        Vector3 baseScale;
        float pulseLeft;

        void Awake()
        {
            authoring = GetComponent<InteractableAuthoring>();
            baseScale = transform.localScale;
            source = CueAudio.CreateSource(gameObject, spatialBlend, minDistance, maxDistance);
        }

        void OnDestroy() { Unhook(); }

        void Update()
        {
            var e = EngineBootstrap.Engine;
            if (e != engine)
            {
                Unhook();
                engine = e;
                if (engine != null)
                {
                    engine.Interactions.Interacted += OnInteracted;
                    engine.Interactions.Rejected += OnRejected;
                }
            }

            if (pulseLeft > 0f)
            {
                pulseLeft -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(pulseLeft / Mathf.Max(0.01f, pulseSeconds));   // 0 -> 1 across the pulse
                float bump = Mathf.Sin(t * Mathf.PI);                                       // up and back down
                transform.localScale = baseScale * Mathf.Lerp(1f, pulseScale, bump);
                if (pulseLeft <= 0f) transform.localScale = baseScale;
            }
        }

        void Unhook()
        {
            if (engine == null) return;
            engine.Interactions.Interacted -= OnInteracted;
            engine.Interactions.Rejected -= OnRejected;
            engine = null;
        }

        void OnInteracted(Interactable it)
        {
            if (it.Id != authoring.id) return;
            CueAudio.Play(source, useSound);
            Trigger(useTrigger);
            if (pulseOnUse) pulseLeft = pulseSeconds;
        }

        void OnRejected(Interactable it)
        {
            if (it.Id != authoring.id) return;
            CueAudio.Play(source, rejectedSound);
            Trigger(rejectedTrigger);
        }

        void Trigger(string name)
        {
            if (animator == null || string.IsNullOrEmpty(name)) return;
            foreach (var p in animator.parameters)
                if (p.name == name) { animator.SetTrigger(name); return; }
        }
    }
}
