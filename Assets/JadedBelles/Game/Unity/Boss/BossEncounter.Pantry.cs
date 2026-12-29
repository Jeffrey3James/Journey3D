using System.Collections.Generic;
using UnityEngine;

namespace GameUnity
{
    /// <summary>The feast outside the boss room: walk up to it to be restored. Fall in the fight and you wake beside it.</summary>
    public sealed partial class BossEncounter
    {
        Vector3 pantry;
        readonly HashSet<PlayerCombat3D> fallen = new HashSet<PlayerCombat3D>();

        void BuildPantry()
        {
            pantry = OnGround(home + pantryOffset);
            var root = Group("Pantry");
            var wood = new Color(0.35f, 0.2f, 0.08f);
            Shape(PrimitiveType.Cube, root, pantry + Vector3.up * 0.8f, new Vector3(2.4f, 0.15f, 1f), wood, true);
            Shape(PrimitiveType.Cube, root, pantry + new Vector3(-1f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.8f), wood, false);
            Shape(PrimitiveType.Cube, root, pantry + new Vector3(1f, 0.4f, 0f), new Vector3(0.15f, 0.8f, 0.8f), wood, false);
            Shape(PrimitiveType.Sphere, root, pantry + new Vector3(-0.6f, 1.05f, 0f), new Vector3(0.5f, 0.35f, 0.4f), new Color(0.8f, 0.55f, 0.25f), false);
            Shape(PrimitiveType.Sphere, root, pantry + new Vector3(0.1f, 1.05f, 0f), Vector3.one * 0.3f, new Color(0.75f, 0.1f, 0.1f), false);
            Shape(PrimitiveType.Cylinder, root, pantry + new Vector3(0.7f, 1.1f, 0f), new Vector3(0.25f, 0.22f, 0.25f), new Color(0.6f, 0.6f, 0.65f), false);

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.position = pantry + Vector3.up * 2.5f;
            glow.color = new Color(1f, 0.75f, 0.4f);
            glow.range = 7f;
            glow.intensity = 2f;
        }

        void TickPantry()
        {
            foreach (var p in Players())
            {
                if (p.IsDead) { if (engaged) fallen.Add(p); continue; }

                if (fallen.Remove(p))
                {
                    var body = p.GetComponent<PlayerController3D>();
                    if (body != null) body.Warp(pantry + new Vector3(0f, 0.1f, -1.5f));
                    p.Combatant.Health.SetFull();
                    continue;
                }

                var health = p.Combatant.Health;
                if (engaged || health.Current >= health.Max || (p.transform.position - pantry).sqrMagnitude > 6f) continue;
                health.SetFull();
                Toast(Def.Pantry + ": " + Def.PantryLine + " Health restored.");
            }
        }
    }
}
