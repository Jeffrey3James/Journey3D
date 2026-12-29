using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>Wave 4, Dawnforge: the hammer, rope, shields, constructs and big weapons.</summary>
    public static partial class SpellVfxBuilder
    {
        static readonly Color Steel = new Color(0.75f, 0.85f, 0.95f);
        static readonly Color Dust = new Color(0.6f, 0.52f, 0.42f);

        [MenuItem("Tools/Game Engine/Build spell VFX (wave 4)")]
        static void Build4()
        {
            var library = Begin();
            if (library == null) return;

            var dot = Texture("dot", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.6f));
            var ring = Texture("ring", (u, v) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.82f) / 0.12f));
            var star = Texture("star", (u, v) => Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)) * Mathf.Clamp01(0.06f / (Mathf.Abs(u * v) + 0.02f) - 0.2f));
            var streak = Texture("streak", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 2f));
            var disc = Texture("disc", (u, v) => Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) / 0.2f));
            var arc = Texture("arc", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return Mathf.Clamp01((r - 0.5f) / 0.35f) * Mathf.Clamp01((0.98f - r) / 0.08f) * Mathf.Clamp01((v / Mathf.Max(0.001f, r) - 0.15f) / 0.5f);
            });
            var links = Texture("chain", (u, v) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u / 0.8f + v * v / 0.3f) - 0.8f) / 0.25f));
            var chainImporter = (TextureImporter)AssetImporter.GetAtPath(Root + "/Textures/chain.png");
            chainImporter.wrapMode = TextureWrapMode.Repeat;
            chainImporter.SaveAndReimport();

            // ---- Hammer Strike: gather, then a slam on the ground ahead
            Make("charge.ability.hammer_strike", 1f, go => Gather(go, dot, Forge, 1.1f));
            Make("cast.ability.hammer_strike", 0.1f, go =>
            {
                var slam = Child(go);
                slam.transform.localPosition = new Vector3(0f, 0f, 1.5f);
                Ring(slam, ring, Forge, 5f, 0.35f, false, 0f);
                var flash = Child(slam);
                flash.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                Burst(flash, star, Forge, 1, 0f, 3f, 0f, 0.15f);
                var dust = Child(slam);
                Burst(dust, dot, Dust, 24, 0.4f, 0.7f, 4f, 0.5f);
                dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat(dot, Dust, true);
            });
            Make("strike.ability.hammer_strike", 0f, go => Burst(go, star, Forge, 8, 0.3f, 0.8f, 5f, 0.25f));

            // ---- Aura Rope and Chain Whip: a line from the hand to the target
            Make("charge.ability.aura_rope", 1f, go => Gather(go, dot, Forge, 0.5f));
            Make("link.ability.aura_rope", 0f, go => Line(go, streak, Forge, 0.14f, 2));
            Make("strike.ability.aura_rope", 0f, go => Ring(go, ring, Forge, 1.8f, 0.4f, true, 0f));
            Make("link.ability.chain_whip", 0f, go =>
            {
                Line(go, links, Steel, 0.35f, 2);
                go.GetComponent<LineRenderer>().textureMode = LineTextureMode.Tile;
            });
            Make("strike.ability.chain_whip", 0f, go => Burst(go, star, Steel, 10, 0.2f, 0.5f, 5f, 0.25f));

            // ---- Shields: a flash on cast, then a shell for as long as they hold
            Make("charge.ability.aura_shield", 1f, go => Gather(go, dot, Forge, 1f));
            Make("cast.ability.aura_shield", 1f, go => Burst(go, star, Forge, 1, 0f, 3f, 0f, 0.25f));
            Make("shield.ability.aura_shield", 1f, go => { Shell(go, ring, Forge, 2.2f); Motes(Child(go), dot, Forge, 0.6f, 14f, 0.1f, 1f, 0f, 0f); });
            Make("cast.ability.armor_plate", 1f, go => Burst(go, star, Steel, 14, 0.8f, 0.7f, -1f, 0.35f));
            Make("shield.ability.armor_plate", 1f, go =>
            {
                Shell(go, ring, Steel, 2.4f);
                Shell(Child(go), ring, Ward, 1.8f);
                Motes(Child(go), star, Steel, 0.7f, 10f, 0.25f, 1f, 0f, 0f);
            });

            // ---- Spike Wall (built at radius 1) and Spear Wall
            Make("charge.ability.spike_wall", 1f, go => Gather(go, dot, Forge, 0.8f));
            Make("zone.spikes", 0.05f, go =>
            {
                Ring(go, ring, Forge, 2f, 0.3f, false, 0f);
                var spikes = Child(go);
                Spikes(spikes, streak, Steel, true, 26, 0.45f, 2.2f, new Vector3(0f, 0f, 0f), 0.95f, 0f);
                Pulse(Child(go), ring, Steel, 2f, 1f);
            });
            Make("cast.ability.spear_wall", 0.05f, go => Spikes(go, streak, Steel, false, 18, 0.3f, 9f, new Vector3(0f, 0f, 2.2f), 0f, 3.5f));
            Make("strike.ability.spear_wall", 0f, go => Burst(go, star, Steel, 8, 0.2f, 0.5f, 4f, 0.25f));

            // ---- Stepping Stone: light around the platform
            Make("charge.ability.stepping_stone", 1f, go => Gather(go, dot, Forge, 0.5f));
            Make("zone.platform", 0.8f, go => { Pulse(go, ring, Forge, 2.4f, 1.2f); Motes(Child(go), dot, Forge, 0.6f, 12f, 0.08f, 1f, 0.15f, 0f); });

            // ---- Turret: a hovering core over a base ring, with its shots
            Make("cast.ability.turret", 1f, go => Burst(go, star, Forge, 10, 0.3f, 0.6f, 3f, 0.3f));
            Make("zone.turret", 0.05f, go =>
            {
                Pool(go, disc, new Color(Forge.r, Forge.g, Forge.b, 0.35f), 1.4f, false);
                Pulse(Child(go), ring, Forge, 1.6f, 1f);
                var core = Child(go);
                core.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                Orb(core, dot, Forge, 0.7f);
                Motes(Child(core), star, Color.white, 0.4f, 12f, 0.2f, 0.35f, 0f, 0f);
            });
            Make("bolt.zone.turret", 0f, go => { Orb(go, dot, Forge, 0.25f); Trail(go, streak, Forge, 0.09f, 0.12f); });
            Make("strike.zone.turret", 0f, go => Burst(go, dot, Forge, 8, 0.1f, 0.14f, 3f, 0.25f));

            // ---- Greatsword: a huge half-circle sweep
            Make("cast.ability.greatsword", 0.9f, go => { Slash(go, arc, Forge, 7.5f, 0.3f); Slash(Child(go), arc, Color.white, 6f, 0.26f); });
            Make("strike.ability.greatsword", 0f, go => Burst(go, star, Forge, 12, 0.3f, 0.8f, 6f, 0.3f));

            // ---- Siege Cannon: a huge shot and a blast as wide as its 4 unit splash
            Make("cast.ability.siege_cannon", 1f, go => { Burst(go, star, Forge, 1, 0f, 4f, 0f, 0.2f); Ring(Child(go), ring, Forge, 4f, 0.3f, false, 0f); });
            Make("bolt.ability.siege_cannon", 0f, go => { Orb(go, dot, Forge, 1.4f); Trail(go, streak, Forge, 0.8f, 0.35f); });
            Make("strike.ability.siege_cannon", 0f, go =>
            {
                Burst(go, dot, Forge, 60, 0.6f, 0.9f, 9f, 0.45f);
                Burst(Child(go), star, Color.white, 1, 0f, 5f, 0f, 0.2f);
                var shock = Child(go);
                shock.transform.localPosition = new Vector3(0f, -0.9f, 0f);
                Ring(shock, ring, Forge, 8f, 0.45f, false, 0f);
            });

            End(library, 4);
        }

        // A ring that always faces the camera: reads as a bubble around the caster.
        static void Shell(GameObject go, Texture2D texture, Color color, float diameter)
        {
            var ps = Particles(go, texture, color, true, 0.9f, 0f, diameter);
            var emission = ps.emission;
            emission.rateOverTime = 2.5f;
            Fade(ps);
        }

        // Streaks that shoot up out of the ground: from a circle of this radius, or a line this wide.
        static void Spikes(GameObject go, Texture2D texture, Color color, bool loop, int count, float life, float speed,
                           Vector3 centre, float radius, float width)
        {
            var ps = Particles(go, texture, color, loop, life, speed, 0.16f);
            if (loop) { var emission = ps.emission; emission.rateOverTime = count / life; }
            else ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.enabled = true;
            shape.position = centre;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // emit upward
            if (width > 0f) { shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(width, 0.6f, 0.05f); }
            else { shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(radius * 1.6f, radius * 1.6f, 0.05f); }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6f;
            Fade(ps);
        }
    }
}
