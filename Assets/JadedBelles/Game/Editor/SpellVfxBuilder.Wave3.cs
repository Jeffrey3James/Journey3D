using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Wave 3: Twin Shot, Snap Fire, Charged Shot, Piercing Bolt, Arc Shot, Bounce Shot, Rapid Fire, Scatter Burst.</summary>
    public static partial class SpellVfxBuilder
    {
        static readonly Color Pierce = new Color(0.85f, 0.95f, 1f);
        static readonly Color Lob = new Color(0.4f, 1f, 0.6f);
        static readonly Color Ricochet = new Color(1f, 0.45f, 0.75f);

        [MenuItem("Tools/Game Engine/Build spell VFX (wave 3)")]
        static void Build3()
        {
            var library = Begin();
            if (library == null) return;

            var dot = Texture("dot", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.6f));
            var ring = Texture("ring", (u, v) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.82f) / 0.12f));
            var star = Texture("star", (u, v) => Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)) * Mathf.Clamp01(0.06f / (Mathf.Abs(u * v) + 0.02f) - 0.2f));
            var streak = Texture("streak", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 2f));

            // Every shot: a muzzle flash, a bolt, a hit. What differs is colour, size and trail (the flight is in SpellShots).
            Shot("twin_shot", dot, star, streak, Reach, 0.4f, 0.14f, 0.2f, 10);
            Shot("snap_fire", dot, star, streak, Color.white, 0.22f, 0.07f, 0.12f, 5);
            Shot("charged_shot", dot, star, streak, Reach, 0.6f, 0.25f, 0.35f, 26);
            Shot("piercing_bolt", dot, star, streak, Pierce, 0.35f, 0.22f, 0.45f, 12);
            Shot("arc_shot", dot, star, streak, Lob, 0.55f, 0.16f, 0.4f, 18);
            Shot("bounce_shot", dot, star, streak, Ricochet, 0.42f, 0.14f, 0.25f, 12);
            Shot("rapid_fire", dot, star, streak, Lightning, 0.25f, 0.08f, 0.1f, 6);

            Make("charge.ability.twin_shot", 1f, go => Gather(go, dot, Reach, 0.7f));
            Make("charge.ability.charged_shot", 1f, go =>
            {
                Gather(go, dot, Reach, 1.3f);
                Pulse(Child(go), ring, Reach, 1.6f, 0.5f);
            });

            // ---- Scatter Burst: a wide, short spray (100 degrees, 4 units)
            Make("cast.ability.scatter_burst", 1f, go =>
            {
                Cone(go, dot, Reach, 70, 0.28f, 16f, 0.25f);
                var shape = go.GetComponent<ParticleSystem>().shape;
                shape.angle = 50f;
                Burst(Child(go), star, Color.white, 1, 0f, 2f, 0f, 0.12f);
            });
            Make("strike.ability.scatter_burst", 0f, go => Burst(go, star, Reach, 8, 0.3f, 0.6f, 4f, 0.25f));

            End(library, 3);
        }

        static void Shot(string name, Texture2D dot, Texture2D star, Texture2D streak, Color color, float orb, float width, float trail, int sparks)
        {
            string id = "ability." + name;
            Make("cast." + id, 1f, go => Burst(go, star, color, 1, 0f, orb * 2.4f, 0f, 0.12f));
            Make("bolt." + id, 0f, go => { Orb(go, dot, color, orb); Trail(go, streak, color, width, trail); });
            Make("strike." + id, 0f, go =>
            {
                Burst(go, star, color, 1, 0f, orb * 3f, 0f, 0.18f);
                Burst(Child(go), dot, color, sparks, 0.15f, 0.16f, 5f, 0.3f);
            });
        }
    }
}
