using Characters;
using GameCore;
using Interactions;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace GameUnity
{
    /// <summary>
    /// Acts interactions out with Playables. Add it to the Player (the object with PlayerController3D).
    /// The clip is blended over whatever the Animator Controller is doing and blended back out afterwards,
    /// so the controller needs no state per chest or lever. Being hit or killed cancels it; nothing is granted
    /// unless the contact time was reached.
    /// </summary>
    [RequireComponent(typeof(PlayerController3D))]
    [DisallowMultipleComponent]
    public sealed class InteractionAnimationPlayer : MonoBehaviour
    {
        [Tooltip("Empty = the first Animator found on this object or below.")]
        [SerializeField] Animator animator;

        PlayerController3D player;
        GameEngine engine;

        PlayableGraph graph;
        AnimationPlayableOutput output;
        InteractionAnimation current;
        float time;
        bool contacted, objectStarted, hadRootMotion;
        Vector3 facing;

        void Awake()
        {
            player = GetComponent<PlayerController3D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        void OnEnable() { player.Core.StateChanged += OnPlayerState; }

        void OnDisable()
        {
            player.Core.StateChanged -= OnPlayerState;
            Interrupt();
            if (engine != null && engine.InteractionPresenter == Present) engine.InteractionPresenter = null;
            engine = null;
        }

        void Update()
        {
            // The engine is replaced on scene and save loads, so keep checking which one we are plugged into.
            var latest = EngineBootstrap.Engine;
            if (latest != engine)
            {
                Stop();
                engine = latest;
                if (engine != null) engine.InteractionPresenter = Present;
            }

            if (current == null) return;
            if (!engine.InteractionBusy) { Stop(); return; }   // cancelled from the engine side (a save was loaded)

            time += Time.deltaTime;
            float length = current.playerClip.length;
            player.Core.FaceToward(facing.x, facing.z);

            float blend = Mathf.Max(0.001f, current.blendSeconds);
            output.SetWeight(Mathf.Clamp01(Mathf.Min(time, length - time) / blend));

            if (!objectStarted && time >= current.objectDelay) StartObject();

            if (!contacted && time >= Mathf.Min(current.contactTime, length))
            {
                contacted = true;
                engine.InteractionContact();
                if (current == null) return;   // the action took us somewhere else
            }

            if (time >= length)
            {
                var done = engine;
                Stop();
                done.InteractionFinished();
            }
        }

        bool Present(Interactable it)
        {
            var next = InteractionAnimation.Find(it.Id);
            if (next == null || next.playerClip == null || animator == null) return false;
            if (!player.Core.Grounded) return false;   // no reaching in mid-air: the action just happens

            Stop();
            current = next;
            time = 0f;
            contacted = objectStarted = false;

            var stand = current.standPoint;
            if (stand != null)
            {
                var p = stand.position;
                player.Warp(new Vector3(p.x, transform.position.y, p.z));
                facing = stand.forward;
            }
            else facing = current.transform.position - transform.position;

            hadRootMotion = animator.applyRootMotion;
            animator.applyRootMotion = false;   // the CharacterController owns the player's position

            graph = PlayableGraph.Create("Interaction " + it.Id);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            output = AnimationPlayableOutput.Create(graph, "Player", animator);
            output.SetSourcePlayable(AnimationClipPlayable.Create(graph, current.playerClip));
            output.SetWeight(0f);
            graph.Play();
            return true;
        }

        void StartObject()
        {
            objectStarted = true;
            current.PlayObject(time - current.objectDelay);
        }

        void OnPlayerState(PlayerState from, PlayerState to)
        {
            if (to == PlayerState.Hurt || to == PlayerState.Dead) Interrupt();
        }

        void Interrupt()
        {
            if (current == null) return;
            if (!contacted) current.ResetObject();   // the lid closes again
            Stop();
            if (engine != null) engine.CancelInteraction();
        }

        // Ends the player's clip only; the engine is told separately.
        void Stop()
        {
            if (graph.IsValid()) graph.Destroy();
            if (current == null) return;
            current = null;
            if (animator != null) animator.applyRootMotion = hadRootMotion;
        }
    }
}
