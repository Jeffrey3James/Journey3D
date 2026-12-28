using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace GameUnity
{
    /// <summary>Test scene only: swap animator controllers, preview their clips, toggle the wolf spawn.</summary>
    public sealed class ControllerTestLab : MonoBehaviour
    {
        public PlayerController3D player;
        public Animator animator;
        public GameObject wolfSpawn;
        [Tooltip("Drop any controller here, including a pack's own.")]
        public List<RuntimeAnimatorController> controllers = new List<RuntimeAnimatorController>();
        [Tooltip("Optional weapon model shown in the right hand.")]
        public GameObject handProp;

        int current, clip;
        PlayableGraph graph;
        AnimationClipPlayable playing;

        void Start()
        {
            animator.fireEvents = false;   // pack clips call methods on the pack's own scripts
            if (handProp != null && animator.isHuman)
                Instantiate(handProp, animator.GetBoneTransform(HumanBodyBones.RightHand), false);
            Use(0);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.RightBracket)) Use(current + 1);
            if (Input.GetKeyDown(KeyCode.LeftBracket)) Use(current - 1);
            if (Input.GetKeyDown(KeyCode.Period)) Play(clip + 1);
            if (Input.GetKeyDown(KeyCode.Comma)) Play(clip - 1);
            if (Input.GetKeyDown(KeyCode.P)) StopPreview();
            if (Input.GetKeyDown(KeyCode.K) && wolfSpawn != null) wolfSpawn.SetActive(!wolfSpawn.activeSelf);
            if (Input.GetKeyDown(KeyCode.Backspace)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

            if (graph.IsValid() && playing.GetTime() > playing.GetAnimationClip().length) playing.SetTime(0);
        }

        AnimationClip[] Clips()
        {
            var c = animator.runtimeAnimatorController;
            return c != null ? c.animationClips : new AnimationClip[0];
        }

        void Use(int index)
        {
            if (controllers.Count == 0) return;
            StopPreview();
            current = (index + controllers.Count) % controllers.Count;
            animator.runtimeAnimatorController = controllers[current];
            player.SetAnimator(animator);   // re-reads the parameter names
            clip = 0;
        }

        void Play(int index)
        {
            var clips = Clips();
            if (clips.Length == 0) return;
            StopPreview();
            clip = (index + clips.Length) % clips.Length;
            playing = AnimationPlayableUtilities.PlayClip(animator, clips[clip], out graph);
        }

        void StopPreview()
        {
            if (!graph.IsValid()) return;
            graph.Destroy();
            animator.Rebind();
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        void OnGUI()
        {
            var clips = Clips();
            string name = controllers.Count > 0 && controllers[current] != null ? controllers[current].name : "none";
            string preview = graph.IsValid() ? clips[clip].name + "  (" + (clip + 1) + "/" + clips.Length + ")" : "off";
            GUI.Box(new Rect(Screen.width - 430, 10, 420, 110),
                "Controller [ ]: " + name + "\nClip preview , . : " + preview +
                "\nP: stop preview    K: wolves on/off\nBackspace: restart");
        }
    }
}
