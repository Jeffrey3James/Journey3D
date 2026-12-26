using Game.Vfx;
using GameCore;
using Interactions;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Effects for scene objects, no code. A burning house: id "fire", Play On Enable on. Put it out by using it: give the object's
    /// InteractableAuthoring here and pick Stop. A chest that sparkles when opened: id "pickup", When Used = Play.
    /// Play() and Stop() are public for UnityEvents, animation events and cutscenes.
    /// </summary>
    public sealed class VfxEmitter : MonoBehaviour
    {
        public enum UseAction { Nothing, Play, Stop }

        public string id = VfxIds.Fire;
        public bool playOnEnable = true;
        public float scale = 1f;
        public Vector3 offset;

        [Header("When an interactable is used (optional)")]
        public InteractableAuthoring interactable;
        public UseAction whenUsed = UseAction.Nothing;

        VfxHandle handle;
        GameEngine engine;
        bool wantsPlay;

        void OnEnable() { wantsPlay = playOnEnable; }

        void OnDisable()
        {
            Stop();
            Unhook();
        }

        public void Play()
        {
            if (VfxDirector.Instance != null && VfxDirector.Instance.Effects.IsPlaying(handle)) Stop();
            handle = Vfx.Play(id, transform.TransformPoint(offset), Vector3.zero, scale);
        }

        public void Stop()
        {
            wantsPlay = false;
            Vfx.Stop(handle);
        }

        void Update()
        {
            // Played from Update, not OnEnable: the director does not exist yet while the first scene loads.
            if (wantsPlay && VfxDirector.Instance != null) { wantsPlay = false; Play(); }

            var e = EngineBootstrap.Engine;
            if (e == engine) return;
            Unhook();
            engine = e;
            if (engine != null) engine.Interactions.Interacted += OnInteracted;
        }

        void Unhook()
        {
            if (engine != null) engine.Interactions.Interacted -= OnInteracted;
            engine = null;
        }

        void OnInteracted(Interactable it)
        {
            if (interactable == null || it.Id != interactable.id) return;
            if (whenUsed == UseAction.Play) Play();
            else if (whenUsed == UseAction.Stop) Stop();
        }
    }
}
