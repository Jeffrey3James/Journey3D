using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The look of a fight, for anything that swings or gets hit (the 3D player, enemies). Combat code tells it what happened
    /// (an attack started, a hit landed, it died) and it shows that, one of two ways, decided per action:
    ///
    ///   Animator   if the Animator has the parameter for that action, it is used (names below). Plug in a model with a controller and it takes over.
    ///   Procedural otherwise: a swing / thrust / slam, a hit flash and flinch, and a fall-over death, done by moving the visual and tinting it.
    ///              This works on greybox primitives with no animation assets at all.
    ///
    /// Animator parameters, all optional, missing ones are skipped:
    ///   Attack (trigger)   ComboIndex (int)   AttackStyle (int: 0 Swing, 1 Thrust, 2 Area, 3 Projectile)   AttackSpeed (float, set the state's speed multiplier to it)
    ///   Hurt (trigger)     Die (trigger)      Dead (bool)
    /// The player's PlayerController3D already fires Attack, Hurt and Dead from its own state machine, so on the player this component
    /// only adds ComboIndex / AttackStyle / AttackSpeed (Trigger States is off there).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatPuppet : MonoBehaviour
    {
        [Header("What moves")]
        [Tooltip("The part that is animated. Empty = the first child (an enemy's body). With no child it falls back to this object, and then only the hit flash and a squash play (something else moves it). Only local position, rotation and scale are touched, and only while an effect plays.")]
        public Transform visual;
        [Tooltip("Optional. Empty = looks for one on this object or below.")]
        public Animator animator;
        [Tooltip("On: this fires the Attack / Hurt / Die / Dead animator parameters itself. Off when something else already does (PlayerController3D).")]
        public bool triggerStates = true;
        [Tooltip("On when something else sets the visual's rotation every frame (the player's model turns to face you each frame): the motion is added on top of that instead of replacing it.")]
        public bool composeRotation;

        [Tooltip("Off when another component animates the attack (WolfAttackAnimator).")]
        public bool proceduralAttack = true;

        [Header("Procedural motion (used when the Animator has no matching parameter)")]
        public float hurtSeconds = 0.25f;
        public Color flashColor = new Color(1f, 0.3f, 0.25f);
        [Tooltip("How long the death plays. With an Animator, set this to the length of your death clip.")]
        public float deathSeconds = 0.8f;

        Transform vis;
        bool limited;   // the visual is the moving root itself (no child to animate): only the flash and a squash are safe
        Vector3 basePos, baseScale;
        Quaternion baseRot;
        bool bound, dirty;

        readonly Dictionary<string, AnimatorControllerParameterType> animParams = new Dictionary<string, AnimatorControllerParameterType>();
        Renderer[] renderers = new Renderer[0];
        string[] colorProps = new string[0];
        Color[] baseColors = new Color[0];
        MaterialPropertyBlock block;
        bool flashing;

        float swingT = -1f, swingLen, swingWind;
        AttackStyle swingStyle;
        float hurtT = -1f;
        float deathT = -1f;
        bool deathVanish;

        public bool IsDying { get { return deathT >= 0f; } }
        public float DeathSeconds { get { return deathSeconds; } }

        /// <summary>Called by the owner right after adding this component. Safe to call again.</summary>
        public void Bind(Transform visualRoot, Animator anim)
        {
            if (visualRoot != null) visual = visualRoot;
            if (anim != null) animator = anim;

            vis = visual;
            if (vis == null) vis = transform.childCount > 0 ? transform.GetChild(0) : transform;
            limited = vis == transform;   // something else moves this transform every frame, so don't fight it
            if (animator == null) animator = GetComponentInChildren<Animator>();

            basePos = vis.localPosition;
            baseRot = vis.localRotation;
            baseScale = vis.localScale;

            animParams.Clear();
            if (animator != null)
                foreach (var p in animator.parameters) animParams[p.name] = p.type;

            CacheRenderers();
            bound = true;
        }

        void Start() { if (!bound) Bind(null, null); }

        // ------------------------------------------------------------------ what combat tells it

        /// <summary>An attack step began. speed is the weapon's attack speed multiplier (the step's timings are divided by it).</summary>
        public void PlayAttack(AttackStep step, int comboIndex, float speed)
        {
            speed = Mathf.Max(0.1f, speed);
            SetInt("ComboIndex", comboIndex);
            SetInt("AttackStyle", (int)step.Style);
            SetFloat("AttackSpeed", speed);

            if (triggerStates && Has("Attack", AnimatorControllerParameterType.Trigger)) { animator.SetTrigger("Attack"); return; }
            if (!triggerStates && Has("Attack", AnimatorControllerParameterType.Trigger)) return;   // the controller already fired it

            if (!proceduralAttack) return;

            float total = Mathf.Max(0.05f, (step.WindUp + step.Recovery) / speed);
            swingLen = total;
            swingWind = Mathf.Clamp(step.WindUp / Mathf.Max(0.0001f, step.WindUp + step.Recovery), 0.05f, 0.95f);
            swingStyle = step.Style;
            swingT = 0f;
        }

        /// <summary>Shield up or down. Needs a "Blocking" bool; without one nothing shows.</summary>
        public void SetBlocking(bool on)
        {
            if (Has("Blocking", AnimatorControllerParameterType.Bool)) animator.SetBool("Blocking", on);
        }

        /// <summary>The shield was knocked aside.</summary>
        public void PlayGuardBroken()
        {
            if (Has("GuardBroken", AnimatorControllerParameterType.Trigger)) animator.SetTrigger("GuardBroken");
        }

        /// <summary>It took a hit.</summary>
        public void PlayHurt()
        {
            if (IsDying) return;
            if (Has("Hurt", AnimatorControllerParameterType.Trigger))
            {
                // A controller that tags its swing states "Attack" keeps swinging: the hit still lands, so it must be seen.
                if (triggerStates && !animator.GetCurrentAnimatorStateInfo(0).IsTag("Attack")) animator.SetTrigger("Hurt");
                return;
            }
            hurtT = 0f;
        }

        /// <summary>
        /// It died. vanish: shrink away at the end (an enemy about to be destroyed); false holds the fallen pose until Revive() (the player).
        /// Returns how long to wait before destroying the object.
        /// </summary>
        public float PlayDeath(bool vanish)
        {
            swingT = hurtT = -1f;
            bool animated = Has("Die", AnimatorControllerParameterType.Trigger) || Has("Dead", AnimatorControllerParameterType.Bool);
            if (animated)
            {
                if (triggerStates)
                {
                    if (Has("Die", AnimatorControllerParameterType.Trigger)) animator.SetTrigger("Die");
                    if (Has("Dead", AnimatorControllerParameterType.Bool)) animator.SetBool("Dead", true);
                }
                return deathSeconds;
            }
            deathVanish = vanish;
            deathT = 0f;
            return deathSeconds;
        }

        public void Revive()
        {
            deathT = hurtT = swingT = -1f;
            if (triggerStates && Has("Dead", AnimatorControllerParameterType.Bool)) animator.SetBool("Dead", false);
            Restore();
        }

        // ------------------------------------------------------------------ procedural pose

        Vector3 lastPosition;

        // For controllers with a "Speed" float: how fast this object is moving over the ground.
        void FeedSpeed(float dt)
        {
            if (dt <= 0f || !Has("Speed", AnimatorControllerParameterType.Float)) return;
            var moved = transform.position - lastPosition;
            lastPosition = transform.position;
            moved.y = 0f;
            float speed = moved.magnitude / dt;
            if (speed > 20f) speed = 0f;   // a spawn or teleport, not walking
            animator.applyRootMotion = false;
            animator.SetFloat("Speed", speed, 0.1f, dt);
        }

        void LateUpdate()
        {
            if (!bound) return;
            float dt = Time.deltaTime;
            FeedSpeed(dt);

            Vector3 pos = Vector3.zero, euler = Vector3.zero, scale = Vector3.one;
            float flash = 0f;
            bool any = false;

            if (swingT >= 0f)
            {
                swingT += dt;
                if (swingT >= swingLen) swingT = -1f;
                else { PoseSwing(swingT / swingLen, ref pos, ref euler, ref scale); any = true; }
            }

            if (hurtT >= 0f)
            {
                hurtT += dt;
                float p = hurtT / Mathf.Max(0.01f, hurtSeconds);
                if (p >= 1f) hurtT = -1f;
                else
                {
                    float s = Mathf.Sin(p * Mathf.PI) * 0.12f;
                    scale = new Vector3(scale.x * (1f + s), scale.y * (1f - s), scale.z * (1f + s));
                    pos.z -= 0.12f * (1f - p);
                    flash = Mathf.Max(flash, 1f - p);
                    any = true;
                }
            }

            if (deathT >= 0f)
            {
                deathT = Mathf.Min(deathT + dt, deathSeconds);
                float p = Mathf.Clamp01(deathT / Mathf.Max(0.01f, deathSeconds));
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.55f));
                euler = new Vector3(0f, 0f, 90f * fall);
                pos = new Vector3(0f, -0.05f * fall, 0f);
                scale = Vector3.one;
                if (deathVanish) scale *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((p - 0.65f) / 0.35f));
                flash = Mathf.Max(flash, 1f - Mathf.Clamp01(p / 0.3f));
                any = true;
            }

            if (!any)
            {
                if (dirty) Restore();
                return;
            }

            dirty = true;
            if (!limited)
            {
                Quaternion current = composeRotation ? vis.localRotation : baseRot;
                vis.localPosition = basePos + current * pos;
                vis.localRotation = current * Quaternion.Euler(euler);
            }
            vis.localScale = Vector3.Scale(baseScale, scale);
            SetFlash(flash);
        }

        // k runs -1 (pulled back) .. +1 (at the strike) .. 0 (recovered). The strike lands where the weapon resolves the hit.
        void PoseSwing(float p, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            float k;
            if (p < swingWind) k = -Mathf.Sin(p / swingWind * Mathf.PI * 0.5f);
            else
            {
                float r = (p - swingWind) / (1f - swingWind);
                k = r < 0.2f ? Mathf.Lerp(-1f, 1f, r / 0.2f) : Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (r - 0.2f) / 0.8f));
            }

            switch (swingStyle)
            {
                case AttackStyle.Thrust:
                    pos.z = 0.45f * k; euler.x = 8f * k;
                    break;
                case AttackStyle.Area:
                    euler.x = 15f * k;
                    scale = new Vector3(1f + 0.1f * Mathf.Max(0f, k), 1f - 0.08f * Mathf.Max(0f, k), 1f + 0.1f * Mathf.Max(0f, k));
                    break;
                case AttackStyle.Projectile:
                    euler.x = 12f * k; pos.z = 0.12f * k;
                    break;
                default:   // Swing
                    euler.y = 40f * k; euler.x = 10f * k; pos.z = 0.1f * k;
                    break;
            }
        }

        void Restore()
        {
            dirty = false;
            if (vis == null) return;
            if (!limited)
            {
                vis.localPosition = basePos;
                if (!composeRotation) vis.localRotation = baseRot;   // composed rotation is rebuilt by its owner every frame
            }
            vis.localScale = baseScale;
            SetFlash(0f);
        }

        // ------------------------------------------------------------------ hit flash

        void CacheRenderers()
        {
            var found = vis.GetComponentsInChildren<Renderer>(true);
            var list = new List<Renderer>();
            var props = new List<string>();
            var colors = new List<Color>();
            foreach (var r in found)
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                var m = r.sharedMaterial;
                if (m == null) continue;
                string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : (m.HasProperty("_Color") ? "_Color" : null);
                if (prop == null) continue;
                list.Add(r); props.Add(prop); colors.Add(m.GetColor(prop));
            }
            renderers = list.ToArray(); colorProps = props.ToArray(); baseColors = colors.ToArray();
            if (block == null) block = new MaterialPropertyBlock();
        }

        void SetFlash(float f)
        {
            if (f <= 0.001f)
            {
                if (!flashing) return;
                flashing = false;
                for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(null);
                return;
            }
            flashing = true;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                block.Clear();
                block.SetColor(colorProps[i], Color.Lerp(baseColors[i], flashColor, f));
                renderers[i].SetPropertyBlock(block);
            }
        }

        // ------------------------------------------------------------------ animator helpers

        bool Has(string name, AnimatorControllerParameterType type)
        {
            AnimatorControllerParameterType t;
            return animator != null && animParams.TryGetValue(name, out t) && t == type;
        }

        void SetInt(string name, int v) { if (Has(name, AnimatorControllerParameterType.Int)) animator.SetInteger(name, v); }
        void SetFloat(string name, float v) { if (Has(name, AnimatorControllerParameterType.Float)) animator.SetFloat(name, v); }
    }
}
