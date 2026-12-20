using System.Collections.Generic;
using Game.Abilities;
using Game.Combat;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Shows statuses on a creature and sets how well it resists time stop. Added to enemies automatically (EnemyController,
    /// EnemyController3D); add it by hand to anything else that has a DamageableBehaviour.
    /// While Stilled: animators freeze (speed 0) and renderers take a cold tint. Both come back when time resumes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatusPresenter : MonoBehaviour
    {
        [Range(0f, 1f)]
        [Tooltip("How much of STILLDAWN this creature shrugs off. 0 = frozen for the full time. 0.5 = frozen half as long. 1 = immune. Give bosses 1 (or close to it).")]
        public float stillResistance = 0f;

        public Color stillTint = new Color(0.6f, 0.75f, 1f, 1f);

        CombatantBase combatant;
        bool shown;
        Animator[] animators;
        float[] animatorSpeeds;
        SpriteRenderer[] sprites;
        Color[] spriteColors;
        Renderer[] meshes;
        MaterialPropertyBlock block;

        void Start()
        {
            Resolve();
            ApplyResistance();
        }

        void OnEnable()
        {
            // Pooled enemies come back through here: start from a clean, unfrozen look.
            shown = false;
            ApplyResistance();
        }

        void OnDisable() { Show(false); }

        /// <summary>Change the resistance from code (a boss phase, say).</summary>
        public void SetStillResistance(float fraction)
        {
            stillResistance = Mathf.Clamp01(fraction);
            ApplyResistance();
        }

        void Resolve()
        {
            if (combatant != null) return;
            var d = GetComponent<DamageableBehaviour>();
            if (d != null) combatant = d.Damageable as CombatantBase;
        }

        void ApplyResistance()
        {
            Resolve();
            if (combatant != null) combatant.Status.SetResistance(StatusIds.Stilled, stillResistance);
        }

        void LateUpdate()
        {
            if (combatant == null) { Resolve(); if (combatant == null) return; }
            bool stilled = combatant.IsStilled;
            if (stilled != shown) Show(stilled);
        }

        void Show(bool stilled)
        {
            if (stilled == shown) return;
            shown = stilled;

            if (stilled)
            {
                animators = GetComponentsInChildren<Animator>(true);
                animatorSpeeds = new float[animators.Length];
                for (int i = 0; i < animators.Length; i++) { animatorSpeeds[i] = animators[i].speed; animators[i].speed = 0f; }

                sprites = GetComponentsInChildren<SpriteRenderer>(true);
                spriteColors = new Color[sprites.Length];
                for (int i = 0; i < sprites.Length; i++) { spriteColors[i] = sprites[i].color; sprites[i].color = Multiply(sprites[i].color, stillTint); }

                var all = GetComponentsInChildren<Renderer>(true);
                var list = new List<Renderer>();
                for (int i = 0; i < all.Length; i++) if (!(all[i] is SpriteRenderer)) list.Add(all[i]);
                meshes = list.ToArray();
                if (block == null) block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", stillTint);   // URP / HDRP
                block.SetColor("_Color", stillTint);       // built-in pipeline
                for (int i = 0; i < meshes.Length; i++) meshes[i].SetPropertyBlock(block);
            }
            else
            {
                if (animators != null)
                    for (int i = 0; i < animators.Length; i++) if (animators[i] != null) animators[i].speed = animatorSpeeds[i];
                if (sprites != null)
                    for (int i = 0; i < sprites.Length; i++) if (sprites[i] != null) sprites[i].color = spriteColors[i];
                if (meshes != null)
                    for (int i = 0; i < meshes.Length; i++) if (meshes[i] != null) meshes[i].SetPropertyBlock(null);
                animators = null; sprites = null; meshes = null;
            }
        }

        static Color Multiply(Color a, Color b) { return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a); }
    }
}
