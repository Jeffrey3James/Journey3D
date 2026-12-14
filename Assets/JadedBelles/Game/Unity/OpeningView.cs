using System.Collections.Generic;
using GameCore;
using Interactions;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Makes a door, gate or window actually move and make noise. Put it on the same object as its OpeningAuthoring.
    /// It watches the engine's Opening (the rules and state live there, this is only the look and the sound):
    ///   opens        -> the leaf swings or slides, the open sound plays, blockers (colliders) switch off so you can walk through
    ///   closes       -> the reverse
    ///   unlocks      -> the unlock sound, then it opens
    ///   refused      -> the locked sound and a little rattle (locked, needs a key, wrong code)
    /// It follows the engine across scene loads and save loads: an opening that is already open when its scene appears is shown open at once, silently.
    ///
    /// Swing needs the leaf's pivot on the hinge: put the door mesh under an empty child whose position is the hinge, and drag that child into Leaf.
    /// An Animator can do the moving instead: pick "Animator Only" and give it a bool "Open" (and optional triggers "Unlock" and "Locked").
    /// </summary>
    [RequireComponent(typeof(OpeningAuthoring))]
    [DisallowMultipleComponent]
    public sealed class OpeningView : MonoBehaviour
    {
        public enum Motion { Swing, Slide, AnimatorOnly, None }

        [Header("Motion")]
        public Motion motion = Motion.Swing;
        [Tooltip("The part that moves. Empty = this object. For a swinging door it should be a child whose pivot is on the hinge.")]
        public Transform leaf;
        [Tooltip("Swing: the hinge axis in the leaf's parent space. Up (0,1,0) for the 3D controller, Forward (0,0,1) for 2D.")]
        public Vector3 swingAxis = Vector3.up;
        [Tooltip("Swing: how far it turns when open. Negative swings the other way.")]
        public float openAngle = 95f;
        [Tooltip("Slide: how far it moves when open, in the leaf's parent space (a portcullis: 0,3,0. A sliding gate: 3,0,0).")]
        public Vector3 slideOffset = new Vector3(0f, 3f, 0f);
        [Tooltip("Seconds to open or close.")]
        public float duration = 0.6f;
        public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Blocking")]
        [Tooltip("Colliders that stop the player while it is shut. They are switched off while it is open.")]
        public Collider[] blockers3D;
        public Collider2D[] blockers2D;

        [Header("Animator (optional)")]
        public Animator animator;
        public string openBool = "Open";
        public string unlockTrigger = "Unlock";
        public string lockedTrigger = "Locked";

        [Header("Sounds")]
        public CueSound openSound = new CueSound();
        public CueSound closeSound = new CueSound();
        public CueSound unlockSound = new CueSound();
        [Tooltip("Played when it refuses to open: locked, needs its key, wrong code.")]
        public CueSound lockedSound = new CueSound();
        [Tooltip("1 = heard from where the door is (fades with distance), 0 = the same volume everywhere.")]
        [Range(0f, 1f)] public float spatialBlend = 1f;
        public float minDistance = 3f;
        public float maxDistance = 25f;
        [Tooltip("When it unlocks and opens in one go, how long the unlock click gets before the door starts to move.")]
        public float unlockDelay = 0.3f;

        [Header("Locked rattle")]
        [Tooltip("Swing only: degrees the door shudders when it refuses to open. 0 = none.")]
        public float rattleDegrees = 2.5f;
        public float rattleSeconds = 0.25f;

        OpeningAuthoring authoring;
        AudioSource source;
        GameEngine engine;
        Opening bound;
        bool wasOpen, wasLocked, wantOpen;
        float progress;           // 0 shut .. 1 open, before easing
        float moveFrom;           // the time before which the leaf holds still (the unlock click)
        float rattleLeft;
        Vector3 closedPos;
        Quaternion closedRot;
        HashSet<string> animatorParams;

        void Awake()
        {
            authoring = GetComponent<OpeningAuthoring>();
            if (leaf == null) leaf = transform;
            closedPos = leaf.localPosition;
            closedRot = leaf.localRotation;
            source = CueAudio.CreateSource(gameObject, spatialBlend, minDistance, maxDistance);
            if (animator != null)
            {
                animatorParams = new HashSet<string>();
                foreach (var p in animator.parameters) animatorParams.Add(p.name);
            }
        }

        void OnDestroy()
        {
            Unbind();
            if (engine != null) engine.OpeningRefused -= OnRefused;
            engine = null;
        }

        void Update()
        {
            Bind();
            if (bound != null && Time.time >= moveFrom)
                progress = Mathf.MoveTowards(progress, wantOpen ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, duration));
            if (rattleLeft > 0f) rattleLeft -= Time.deltaTime;
            Apply();
        }

        // ------------------------------------------------------------------ following the engine

        // Polled, like HideWhenUsed: the engine and its interactables are replaced on scene and save loads, so this re-binds itself.
        void Bind()
        {
            var e = EngineBootstrap.Engine;
            if (e != engine)
            {
                if (engine != null) engine.OpeningRefused -= OnRefused;
                engine = e;
                if (engine != null) engine.OpeningRefused += OnRefused;
            }

            Opening opening = null;
            if (engine != null)
            {
                var it = engine.Interactions.Get(authoring.id);
                var door = it == null ? null : it.Action as OpeningAction;
                if (door != null) opening = door.Opening;
            }
            if (opening == bound) return;

            Unbind();
            bound = opening;
            if (bound == null) return;
            bound.Changed += OnChanged;
            wasOpen = bound.IsOpen;
            wasLocked = bound.IsLocked;
            SnapTo(bound.IsOpen);   // however it starts (or comes back from a save), it is shown that way at once and silently
        }

        void Unbind()
        {
            if (bound != null) bound.Changed -= OnChanged;
            bound = null;
        }

        void OnChanged()
        {
            bool open = bound.IsOpen, locked = bound.IsLocked;
            bool unlocked = wasLocked && !locked;

            if (unlocked)
            {
                CueAudio.Play(source, unlockSound);
                Trigger(unlockTrigger);
            }

            if (open != wasOpen)
            {
                wantOpen = open;
                moveFrom = unlocked && unlockSound.HasClip ? Time.time + unlockDelay : Time.time;
                SetBlocking(!open);
                SetBool(openBool, open);
                CueAudio.Play(source, open ? openSound : closeSound);
            }

            wasOpen = open;
            wasLocked = locked;
        }

        void OnRefused(Interactable it, OpenResult result)
        {
            if (it.Id != authoring.id) return;
            CueAudio.Play(source, lockedSound);
            Trigger(lockedTrigger);
            rattleLeft = rattleSeconds;
        }

        // ------------------------------------------------------------------ the look

        void SnapTo(bool open)
        {
            wantOpen = open;
            progress = open ? 1f : 0f;
            moveFrom = 0f;
            SetBlocking(!open);
            SetBool(openBool, open);
            Apply();
        }

        void Apply()
        {
            float k = ease.Evaluate(progress);
            switch (motion)
            {
                case Motion.Swing:
                {
                    var axis = swingAxis.sqrMagnitude < 0.0001f ? Vector3.up : swingAxis.normalized;
                    float shudder = rattleLeft > 0f && rattleSeconds > 0f
                        ? Mathf.Sin(Time.time * 70f) * rattleDegrees * (rattleLeft / rattleSeconds)
                        : 0f;
                    leaf.localRotation = closedRot * Quaternion.AngleAxis(openAngle * k + shudder, axis);
                    break;
                }
                case Motion.Slide:
                    leaf.localPosition = closedPos + slideOffset * k;
                    break;
            }
        }

        void SetBlocking(bool blocking)
        {
            if (blockers3D != null) foreach (var c in blockers3D) if (c != null) c.enabled = blocking;
            if (blockers2D != null) foreach (var c in blockers2D) if (c != null) c.enabled = blocking;
        }

        void SetBool(string name, bool value)
        {
            if (animator != null && !string.IsNullOrEmpty(name) && animatorParams.Contains(name)) animator.SetBool(name, value);
        }

        void Trigger(string name)
        {
            if (animator != null && !string.IsNullOrEmpty(name) && animatorParams.Contains(name)) animator.SetTrigger(name);
        }
    }
}
