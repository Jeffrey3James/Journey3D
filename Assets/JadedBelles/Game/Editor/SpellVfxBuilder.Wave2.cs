using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Wave 2: Slick Patch, Sticky Palm, Dull the Edge, Flame Wave, Shock Chain, Brittle Frost, Corrosion Touch, Mud Step.</summary>
    public static partial class SpellVfxBuilder
    {
        static readonly Color Grip = new Color(0.95f, 0.65f, 0.95f);
        static readonly Color Oil = new Color(0.45f, 0.75f, 0.8f);
        static readonly Color Mud = new Color(0.36f, 0.24f, 0.12f);
        static readonly Color Dull = new Color(0.45f, 0.45f, 0.5f);
        static readonly Color Acid = new Color(0.55f, 1f, 0.15f);

        [MenuItem("Tools/Game Engine/Build spell VFX (wave 2)")]
        static void Build2()
        {
            var library = Begin();
            if (library == null) return;

            var dot = Texture("dot", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.6f));
            var ring = Texture("ring", (u, v) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.82f) / 0.12f));
            var star = Texture("star", (u, v) => Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)) * Mathf.Clamp01(0.06f / (Mathf.Abs(u * v) + 0.02f) - 0.2f));
            var streak = Texture("streak", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 2f));
            var disc = Texture("disc", (u, v) => Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) / 0.2f));

            // ---- Ground zones, built at radius 1 and scaled to the zone
            Make("cast.ability.slick_patch", 1f, go => Burst(go, dot, Oil, 14, 0.2f, 0.18f, 3f, 0.3f));
            Make("zone.slick", 0.05f, go =>
            {
                Pool(go, disc, new Color(Oil.r, Oil.g, Oil.b, 0.45f), 2f, false);
                Pulse(Child(go), ring, Oil, 2f, 1.4f);
                Rise(Child(go), star, Color.white, 0.8f, 5f);
            });
            Make("cast.ability.mud_step", 1f, go => Burst(go, dot, Ward, 10, 0.2f, 0.2f, 2f, 0.3f));
            Make("zone.mud", 0.05f, go =>
            {
                Pool(go, disc, new Color(Mud.r, Mud.g, Mud.b, 0.9f), 2f, true);
                var bubbles = Child(go);
                Rise(bubbles, dot, Mud, 0.85f, 14f);
                bubbles.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat(dot, Mud, true);
            });

            // ---- Sticky Palm: a grabbing flash, then bands around the legs while held
            Make("charge.ability.sticky_palm", 1f, go => Gather(go, dot, Grip, 0.5f));
            Make("cast.ability.sticky_palm", 1f, go => Burst(go, dot, Grip, 10, 0.2f, 0.2f, 2f, 0.25f));
            Make("strike.ability.sticky_palm", 0f, go => { Burst(go, star, Grip, 1, 0f, 1.6f, 0f, 0.25f); Ring(Child(go), ring, Grip, 2.2f, 0.3f, true, 0f); });
            Make("status.rooted", 0.15f, go => { Pulse(go, ring, Grip, 1.2f, 0.7f); Rise(Child(go), dot, Grip, 0.45f, 8f); });

            // ---- Dull the Edge: a grey weight over the enemy
            Make("cast.ability.dull_the_edge", 1f, go => Burst(go, dot, Dull, 8, 0.2f, 0.2f, 2f, 0.3f));
            Make("strike.ability.dull_the_edge", 0f, go => Ring(go, ring, Dull, 2.4f, 0.4f, true, 0f));
            Make("status.dulled", 1.7f, go => Drip(go, dot, Dull, 10f, true));

            // ---- Flame Wave: a 70 degree cone of fire out to 5 units
            Make("cast.ability.flame_wave", 1f, go =>
            {
                Cone(go, dot, Fire, 90, 0.9f, 13f, 0.38f);
                Cone(Child(go), dot, Lightning, 45, 0.45f, 11f, 0.34f);
            });
            Make("strike.ability.flame_wave", 0f, go => Burst(go, dot, Fire, 16, 0.25f, 0.45f, 2f, 0.45f));

            // ---- Shock Chain: jagged lines from target to target
            Make("cast.ability.shock_chain", 1f, go => Burst(go, star, Lightning, 6, 0.3f, 0.7f, 2f, 0.2f));
            Make("link.ability.shock_chain", 0f, go => Line(go, streak, Lightning, 0.22f, 14));
            Make("strike.ability.shock_chain", 0f, go => Burst(go, star, Lightning, 10, 0.35f, 0.7f, 3f, 0.3f));

            // ---- Brittle Frost: shards that stand around the enemy for the 3 seconds it is frozen
            Make("cast.ability.brittle_frost", 1f, go => Burst(go, star, Ice, 10, 0.3f, 0.3f, 3f, 0.3f));
            Make("strike.ability.brittle_frost", -0.6f, go =>
            {
                Burst(go, star, Ice, 22, 0.55f, 0.45f, 0f, 3f);
                Ring(Child(go), ring, Ice, 2.6f, 0.35f, false, 0f);
            });

            // ---- Corrosion Touch: acid that keeps dripping while armor is eaten
            Make("cast.ability.corrosion_touch", 1f, go => Burst(go, dot, Acid, 10, 0.2f, 0.18f, 2f, 0.3f));
            Make("strike.ability.corrosion_touch", 0f, go => Burst(go, dot, Acid, 20, 0.3f, 0.22f, 3f, 0.4f));
            Make("status.sundered", 1.4f, go => Drip(go, dot, Acid, 9f, false));

            End(library, 2);
        }

        // A steady disc on the ground.
        static void Pool(GameObject go, Texture2D texture, Color color, float diameter, bool solid)
        {
            var ps = Particles(go, texture, color, true, 1000f, 0f, diameter);
            var main = ps.main;
            main.maxParticles = 1;
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat(texture, color, solid);
            Flat(ps);
        }

        static void Drip(GameObject go, Texture2D texture, Color color, float rate, bool solid)
        {
            var ps = Particles(go, texture, color, true, 0.7f, 0f, 0.14f);
            var main = ps.main;
            main.gravityModifier = 0.35f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            Sphere(ps, 0.4f);
            Fade(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat(texture, color, solid);
        }

        // Sprays along +Z, the way the caster aims.
        static void Cone(GameObject go, Texture2D texture, Color color, int count, float size, float speed, float life)
        {
            var ps = Particles(go, texture, color, false, life, speed, size);
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.2f;
            Fade(ps);
        }

        static void Line(GameObject go, Texture2D texture, Color color, float width, int points)
        {
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Mat(texture, color);
            line.useWorldSpace = true;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
        }
    }
}
