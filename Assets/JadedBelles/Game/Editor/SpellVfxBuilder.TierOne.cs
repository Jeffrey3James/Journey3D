using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>The Tier I spells that had no art yet.</summary>
    public static partial class SpellVfxBuilder
    {
        [MenuItem("Tools/Game Engine/Build spell VFX (finish tier I)")]
        static void BuildTierOneMenu()
        {
            var library = Begin();
            if (library == null) return;
            BuildTierOne();
            End(library, 5);
        }

        static void BuildTierOne()
        {
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/dot.png");
            var ring = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/ring.png");
            var star = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/star.png");
            if (dot == null || ring == null || star == null)
            {
                Debug.LogError("[VFX] Build wave 1 first: the shared textures are missing.");
                return;
            }

            Make("cast.ability.shoulder_charge", 0.5f, go => Burst(go, dot, Ward, 20, 0.5f, 0.3f, 4f, 0.3f));
            Make("strike.ability.shoulder_charge", 0f, go => Ring(go, ring, Ward, 2f, 0.25f, false, 0f));
            Make("cast.ability.guard_break", 1f, go => Burst(go, star, Ward, 1, 0f, 1.4f, 0f, 0.2f));
            Make("strike.ability.guard_break", 0f, go => { Burst(go, star, Color.white, 16, 0.3f, 0.4f, 6f, 0.35f); Ring(Child(go), ring, Ward, 2.2f, 0.3f, false, 0f); });
            Make("cast.ability.answering_block", 1f, go => Ring(go, ring, Ward, 1.8f, 0.6f, false, 0f));
            Make("cast.ability.cinder_palm", 1f, go => Burst(go, dot, Fire, 40, 0.3f, 0.35f, 7f, 0.35f));
            Make("strike.ability.cinder_palm", 0f, go => Burst(go, dot, Fire, 14, 0.2f, 0.3f, 3f, 0.3f));
            Make("cast.ability.pull", 1f, go => Ring(go, ring, Bind, 1.4f, 0.25f, true, 0f));
            Make("strike.ability.pull", 0f, go => Ring(go, ring, Bind, 2f, 0.35f, true, 0f));
            Make("cast.ability.tangle", 1f, go => Burst(go, dot, Bind, 8, 0.2f, 0.15f, 2f, 0.3f));
            Make("strike.ability.tangle", 0f, go => { Ring(go, ring, Bind, 1.8f, 0.4f, true, 0f); Ring(Child(go), ring, Bind, 1.2f, 0.4f, true, 0.1f); });
            Make("cast.ability.snare", 0.1f, go => Ring(go, ring, Bind, 2f, 0.35f, true, 0f));
            Make("zone.snare", 0.05f, go => Pulse(go, ring, Bind, 2f, 1.4f));
            Make("cast.ability.anchor_self", 0.1f, go => Ring(go, ring, Bind, 2.5f, 0.35f, true, 0f));
            Make("status.anchored", 0.05f, go => Pulse(go, ring, Bind, 1.5f, 1f));
            Make("cast.ability.taunt", 1.4f, go => Burst(go, star, Fire, 1, 0f, 0.9f, 0f, 0.3f));
            Make("strike.ability.taunt", 0f, go => Ring(go, ring, Fire, 1.6f, 0.35f, true, 0f));
            Make("status.taunted", 1.8f, go => Pulse(go, star, Fire, 0.5f, 0.6f));
        }
    }
}
