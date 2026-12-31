using System.Collections.Generic;
using Game.CastleRiddles;
using UnityEngine;

namespace GameUnity
{
    /// <summary>A lava floor the width of the hall, crossed north to south on stones that heat and cool.</summary>
    public sealed class CoolingStonesPuzzle : CastlePuzzle
    {
        const int Columns = 3, Rows = 4;
        const float HalfWidth = 11f, HalfDepth = 4f, StoneSize = 2f;
        public float burnDamage = 8f;

        readonly Renderer[,] stones = new Renderer[Columns, Rows];
        float clock;

        // Row 0 is the north side, where the player arrives.
        static Vector3 StoneAt(int column, int row) { return new Vector3((column - 1) * 3f, 0f, HalfDepth - 1f - row * StoneSize); }

        protected override void Build(bool alreadySolved)
        {
            Shape(PrimitiveType.Cube, Vector3.up * 0.03f, new Vector3(HalfWidth * 2f, 0.04f, HalfDepth * 2f), new Color(0.8f, 0.2f, 0f));
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < Rows; r++)
                    stones[c, r] = Shape(PrimitiveType.Cube, StoneAt(c, r) + Vector3.up * 0.1f, new Vector3(StoneSize, 0.1f, StoneSize), Stone);
        }

        protected override void Tick()
        {
            clock += Time.deltaTime;
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < Rows; r++)
                    Paint(stones[c, r], Solved ? Stone : !CoolingWave.IsCool(clock, c, r) ? Flame
                        : CoolingWave.Warning(clock, c, r) ? new Color(0.8f, 0.5f, 0.25f) : Stone);

            if (Solved) return;   // crossed once, the lava stays crusted over
            foreach (var p in Players())
            {
                if (p.IsDead) continue;
                var d = p.transform.position - transform.position;
                if (Mathf.Abs(d.x) > HalfWidth) continue;
                if (d.z < -HalfDepth && d.z > -HalfDepth - 4f) { Solve("Across. The stones crust over and a gate grinds open."); return; }
                if (Mathf.Abs(d.z) > HalfDepth || OnCoolStone(d)) continue;

                p.Combatant.Health.Damage(burnDamage);
                var body = p.GetComponent<PlayerController3D>();
                if (body != null && !p.IsDead) body.Warp(transform.position + new Vector3(d.x, 0.1f, HalfDepth + 1.5f));
            }
        }

        bool OnCoolStone(Vector3 d)
        {
            const float reach = StoneSize * 0.5f + 0.15f;   // a little forgiveness at the edges
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < Rows; r++)
                {
                    var s = StoneAt(c, r);
                    if (Mathf.Abs(d.x - s.x) <= reach && Mathf.Abs(d.z - s.z) <= reach && CoolingWave.IsCool(clock, c, r)) return true;
                }
            return false;
        }
    }
}
