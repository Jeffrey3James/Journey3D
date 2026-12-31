using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>The Tier II spells that had no art yet.</summary>
    public static partial class SpellVfxBuilder
    {
        [MenuItem("Tools/Game Engine/Build spell VFX (finish tier II)")]
        static void BuildTierTwoMenu()
        {
            var library = Begin();
            if (library == null) return;
            BuildTierTwo();
            End(library, 6);
        }

        static void BuildTierTwo()
        {
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/dot.png");
            var ring = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/ring.png");
            var star = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/star.png");
            var streak = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/streak.png");
            var arc = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/arc.png");
            if (dot == null || ring == null || star == null || streak == null || arc == null)
            {
                Debug.LogError("[VFX] Build wave 1 first: the shared textures are missing.");
                return;
            }

            // ---- Dawnward
            Make("cast.ability.stoneskin", 0.5f, go => Burst(go, dot, Dust, 24, 0.7f, 0.3f, 1f, 0.5f));
            Make("status.stoneskin", 0.1f, go => Pulse(go, ring, Dust, 1.6f, 1f));
            Make("cast.ability.second_wind", 0.1f, go => Burst(go, dot, Forge, 24, 0.5f, 0.2f, 3f, 0.6f));
            Make("cast.ability.ground_slam", 0.05f, go => { Ring(go, ring, Dust, 8f, 0.35f, false, 0f); Burst(Child(go), dot, Dust, 30, 1f, 0.45f, 6f, 0.5f); });
            Make("strike.ability.ground_slam", 0f, go => Burst(go, star, Dust, 6, 0.2f, 0.4f, 3f, 0.3f));
            Make("cast.ability.rallying_shout", 1.2f, go => { Ring(go, ring, Ward, 5f, 0.5f, false, 0f); Ring(Child(go), ring, Ward, 5f, 0.5f, false, 0.15f); });
            Make("cast.ability.counter_stance", 1f, go => Ring(go, ring, Color.white, 2f, 1f, true, 0f));
            Make("cast.ability.sunfall", 0.05f, go => { Ring(go, ring, Ward, 10f, 0.4f, false, 0f); Burst(Child(go), star, Ward, 24, 2f, 0.6f, 6f, 0.4f); });
            Make("strike.ability.sunfall", 0f, go => Burst(go, star, Ward, 8, 0.2f, 0.6f, 4f, 0.35f));

            // ---- Dawnshift
            Make("cast.ability.lighten", 0.1f, go => Burst(go, star, Ice, 16, 0.6f, 0.25f, 2f, 0.7f));
            Make("cast.ability.fire_nova", 0.3f, go => { Ring(go, ring, Fire, 12f, 0.4f, false, 0f); Burst(Child(go), dot, Fire, 60, 1f, 0.45f, 11f, 0.45f); });
            Make("strike.ability.fire_nova", 0f, go => Burst(go, dot, Fire, 16, 0.2f, 0.35f, 3f, 0.35f));
            Make("status.brittle", 1f, go => Pulse(go, star, Ice, 1.2f, 0.8f));

            // ---- Dawnreach
            Make("cast.ability.fireball", 1f, go => Burst(go, dot, Fire, 20, 0.2f, 0.4f, 2f, 0.25f));
            Make("bolt.ability.fireball", 0f, go => { Orb(go, dot, Fire, 0.8f); Trail(go, streak, Fire, 0.4f, 0.3f); });
            Make("strike.ability.fireball", 0f, go => { Burst(go, dot, Fire, 40, 0.3f, 0.5f, 6f, 0.45f); Ring(Child(go), ring, Fire, 3f, 0.3f, false, 0f); });
            Make("cast.ability.aura_beam", 1f, go => Burst(go, star, Reach, 8, 0.2f, 0.7f, 1f, 0.4f));

            // ---- Dawnforge
            Make("cast.ability.barricade", 0.1f, go => Burst(go, dot, Forge, 24, 1.5f, 0.25f, 2f, 0.4f));
            Make("cast.ability.staircase", 0.1f, go => Ring(go, ring, Forge, 2.5f, 0.35f, true, 0f));
            Make("cast.ability.aura_cleaver", 1f, go => Slash(go, arc, Forge, 9f, 0.3f));
            Make("strike.ability.aura_cleaver", 0f, go => Burst(go, star, Forge, 9, 0.3f, 0.8f, 4f, 0.3f));

            // ---- Dawnbind
            Make("cast.ability.rooting_cord", 1f, go => Burst(go, dot, Bind, 10, 0.2f, 0.15f, 2f, 0.3f));
            Make("strike.ability.rooting_cord", 0f, go => Ring(go, ring, Bind, 2f, 0.4f, true, 0f));
            Make("cast.ability.puppet_hand", 1.2f, go => Burst(go, star, Bind, 6, 0.3f, 0.4f, 1f, 0.5f));
            Make("status.puppeted", 1.8f, go => Pulse(go, star, Bind, 0.8f, 0.6f));
            Make("cast.ability.web", 0.1f, go => Ring(go, ring, Color.white, 6f, 0.4f, false, 0f));
            Make("zone.web", 0.05f, go => Pulse(go, ring, Color.white, 2f, 2f));
            Make("cast.ability.link_damage", 1f, go => Ring(go, ring, Bind, 4f, 0.45f, false, 0f));
            Make("strike.ability.link_damage", 0f, go => Ring(go, ring, Bind, 1.4f, 0.6f, true, 0f));
            Make("cast.ability.binding_lash", 1f, go => Slash(go, arc, Bind, 5f, 0.25f));
            Make("strike.ability.binding_lash", 0f, go => Ring(go, ring, Bind, 1.8f, 0.4f, true, 0f));
            Make("cast.ability.rope_swing", 0.8f, go => Burst(go, dot, Bind, 16, 0.3f, 0.2f, 4f, 0.3f));
            Make("cast.ability.disarm_thread", 1f, go => Burst(go, dot, Bind, 8, 0.2f, 0.15f, 2f, 0.3f));
            Make("strike.ability.disarm_thread", 0f, go => Burst(go, star, Bind, 10, 0.2f, 0.3f, 4f, 0.35f));
            Make("status.disarmed", 1.8f, go => Pulse(go, ring, Bind, 0.7f, 0.7f));
            Make("cast.ability.sapping_cord", 1f, go => Burst(go, dot, Forge, 12, 0.5f, 0.2f, 1f, 0.5f));
            Make("strike.ability.sapping_cord", 0f, go => Ring(go, ring, Bind, 1.6f, 0.5f, true, 0f));
            Make("status.shackled", 0.1f, go => Pulse(go, ring, Bind, 1.2f, 0.7f));
        }
    }
}
