using System;
using System.Reflection;
using UnityEngine;

namespace GameUnity
{
    public enum VisualState { Idle, Move, Attack, Damaged, Death, Other }

    /// <summary>
    /// Adapter between the engine and a SPUM unit. SPUM's scripts live in Assembly-CSharp, which an assembly
    /// definition cannot reference, so this finds SPUM_Prefabs.PlayAnimation(PlayerState, int) by reflection.
    /// If your SPUM version differs, use the StatePlayed event to drive your Animator instead.
    /// </summary>
    public sealed class SpumVisual : MonoBehaviour
    {
        [Tooltip("The object whose scale flips to face left/right (usually the SPUM unit root). Defaults to this object.")]
        public Transform flipTarget;

        [Tooltip("Tick if your sprites face RIGHT when scale.x is positive. SPUM units usually face left.")]
        public bool spriteFacesRight;

        [Tooltip("How many attack animations the unit has; swings cycle through them.")]
        public int attackVariants = 1;

        public event Action<VisualState> StatePlayed;

        Component spum;
        MethodInfo play;
        Type stateEnum;
        int attackCounter;
        float baseScaleX = 1f;
        bool warned;

        void Awake()
        {
            if (flipTarget == null) flipTarget = transform;
            baseScaleX = Mathf.Abs(flipTarget.localScale.x);
            FindSpum();
        }

        void FindSpum()
        {
            var comps = GetComponentsInChildren<Component>(true);
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] != null && comps[i].GetType().Name == "SPUM_Prefabs") { spum = comps[i]; break; }
            }
            if (spum == null)
            {
                Debug.LogWarning("SpumVisual: no SPUM_Prefabs found on this object or its children, so no animations will play.", this);
                return;
            }

            InitSpum();

            var methods = spum.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name != "PlayAnimation") continue;
                var ps = methods[i].GetParameters();
                if (ps.Length == 2 && ps[0].ParameterType.IsEnum && ps[1].ParameterType == typeof(int))
                {
                    play = methods[i];
                    stateEnum = ps[0].ParameterType;
                    break;
                }
            }
        }

        /// <summary>
        /// SPUM's own sample (PlayerObj.Start) does this before any PlayAnimation call: fill the per-state clip lists
        /// if they are empty, then build the AnimatorOverrideController. Nothing in the engine did, so PlayAnimation
        /// threw on every call and SpumVisual swallowed it.
        /// </summary>
        void InitSpum()
        {
            var t = spum.GetType();
            try
            {
                var allHave = t.GetMethod("allListsHaveItemsExist", BindingFlags.Public | BindingFlags.Instance);
                var populate = t.GetMethod("PopulateAnimationLists", BindingFlags.Public | BindingFlags.Instance);
                if (populate != null && (allHave == null || !(bool)allHave.Invoke(spum, null)))
                    populate.Invoke(spum, null);

                var init = t.GetMethod("OverrideControllerInit", BindingFlags.Public | BindingFlags.Instance);
                if (init != null) init.Invoke(spum, null);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("SpumVisual: could not initialise SPUM animations: " + ex.Message, this);
            }
        }

        public void Play(VisualState state)
        {
            if (StatePlayed != null) StatePlayed(state);

            if (play == null)
            {
                if (!warned && spum != null)
                {
                    warned = true;
                    Debug.LogWarning("SpumVisual: no PlayAnimation(PlayerState, int) found on SPUM_Prefabs. Use the StatePlayed event to drive your animator.");
                }
                return;
            }

            string name;
            switch (state)
            {
                case VisualState.Idle: name = "IDLE"; break;
                case VisualState.Move: name = "MOVE"; break;
                case VisualState.Attack: name = "ATTACK"; break;
                case VisualState.Damaged: name = "DAMAGED"; break;
                case VisualState.Death: name = "DEATH"; break;
                default: name = "OTHER"; break;
            }

            int index = 0;
            if (state == VisualState.Attack && attackVariants > 1) index = (attackCounter++) % attackVariants;

            try
            {
                object value = Enum.Parse(stateEnum, name, true);
                play.Invoke(spum, new object[] { value, index });
            }
            catch (Exception ex)
            {
                if (!warned) { warned = true; Debug.LogWarning("SpumVisual: could not play " + name + ": " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message), this); }
            }
        }

        public void SetFacing(float dirX)
        {
            if (Mathf.Abs(dirX) < 0.01f || flipTarget == null) return;
            bool wantRight = dirX > 0f;
            float sign = (wantRight == spriteFacesRight) ? 1f : -1f;
            var s = flipTarget.localScale;
            flipTarget.localScale = new Vector3(sign * baseScaleX, s.y, s.z);
        }
    }
}
