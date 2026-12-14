using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GameUnity
{
    /// <summary>
    /// Put this next to an interactable (PickAuthoring, UseAuthoring, OpeningAuthoring...) that should be acted out.
    /// It holds what to play; InteractionAnimationPlayer on the player does the playing. An interactable without one
    /// runs its action the moment the button is pressed.
    /// </summary>
    [RequireComponent(typeof(InteractableAuthoring))]
    [DisallowMultipleComponent]
    public sealed class InteractionAnimation : MonoBehaviour
    {
        [Header("Player")]
        public AnimationClip playerClip;
        [Tooltip("Seconds into the clip where the hand connects. The action (item granted, lever thrown) happens here.")]
        [Min(0f)] public float contactTime = 0.5f;
        [Min(0f)] public float blendSeconds = 0.15f;
        [Tooltip("Optional. The player is moved here and faces its forward (blue) axis. Empty = stay put and face this object.")]
        public Transform standPoint;

        [Header("This object (optional)")]
        public Animator objectAnimator;
        [Tooltip("A lid opening, a lever swinging. Not looped; it stays on its last frame.")]
        public AnimationClip objectClip;
        [Tooltip("Seconds after the player starts before the object does.")]
        [Min(0f)] public float objectDelay;

        static readonly List<InteractionAnimation> all = new List<InteractionAnimation>();

        InteractableAuthoring authoring;
        PlayableGraph graph;
        AnimationClipPlayable playable;

        public static InteractionAnimation Find(string id)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].authoring.id == id) return all[i];
            return null;
        }

        void Awake() { authoring = GetComponent<InteractableAuthoring>(); }
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }
        void OnDestroy() { ResetObject(); }

        // A one-shot that was already used (scene reload, loaded save) is shown in its finished pose.
        void Update()
        {
            if (graph.IsValid() || objectAnimator == null || objectClip == null) return;
            var engine = EngineBootstrap.Engine;
            var it = engine == null ? null : engine.Interactions.Get(authoring.id);
            if (it == null || !it.Once || !it.Used) return;
            PlayObject();
            playable.SetTime(objectClip.length);
        }

        /// <summary>Starts the object's clip; "since" is how long ago the player's clip started, minus objectDelay.</summary>
        public void PlayObject(float since = 0f)
        {
            if (objectAnimator == null || objectClip == null) return;
            ResetObject();
            graph = PlayableGraph.Create("Interaction object " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "Object", objectAnimator);
            playable = AnimationClipPlayable.Create(graph, objectClip);
            playable.SetTime(Mathf.Max(0f, since));
            output.SetSourcePlayable(playable);
            graph.Play();
        }

        public bool ObjectPlaying { get { return graph.IsValid(); } }

        /// <summary>Lets go of the object: its Animator goes back to whatever it was doing.</summary>
        public void ResetObject()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
