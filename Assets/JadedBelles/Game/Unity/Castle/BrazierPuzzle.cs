using System.Collections.Generic;
using Game.CastleRiddles;
using UnityEngine;

namespace GameUnity
{
    public sealed class BrazierPuzzle : CastlePuzzle
    {
        const float Spacing = 3f;
        readonly BrazierRow row = new BrazierRow();
        readonly Renderer[] flames = new Renderer[BrazierRow.Count];
        readonly Light[] lights = new Light[BrazierRow.Count];
        readonly Plate[] plates = new Plate[BrazierRow.Count];
        Plate reset;

        protected override void Build(bool alreadySolved)
        {
            for (int i = 0; i < BrazierRow.Count; i++)
            {
                float x = (i - 2) * Spacing;
                Shape(PrimitiveType.Cylinder, new Vector3(x, 0.5f, 2f), new Vector3(1f, 0.5f, 1f), Dead);
                flames[i] = Shape(PrimitiveType.Sphere, new Vector3(x, 1.4f, 2f), new Vector3(0.7f, 1.1f, 0.7f), Flame);
                lights[i] = flames[i].gameObject.AddComponent<Light>();
                lights[i].color = Flame;
                lights[i].range = 5f;
                plates[i] = AddPlate(new Vector3(x, 0f, -0.5f));
            }
            reset = AddPlate(new Vector3(0f, 0f, -5f));
            Show(alreadySolved);
        }

        protected override void Tick()
        {
            if (Solved) return;
            if (reset.Pressed()) { row.Reset(); Show(false); return; }
            for (int i = 0; i < plates.Length; i++)
                if (plates[i].Pressed()) { row.Strike(i); Show(false); }
            if (row.Solved) Solve("All five burn. A gate grinds open.");
        }

        void Show(bool all)
        {
            for (int i = 0; i < flames.Length; i++)
            {
                bool lit = all || row.Lit[i];
                flames[i].enabled = lit;
                lights[i].enabled = lit;
            }
        }
    }
}
