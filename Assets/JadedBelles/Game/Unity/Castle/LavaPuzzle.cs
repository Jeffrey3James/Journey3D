using System.Collections.Generic;
using Game.CastleRiddles;
using UnityEngine;

namespace GameUnity
{
    public sealed class LavaPuzzle : CastlePuzzle
    {
        const float Spacing = 4.5f;
        readonly LavaGrid grid = new LavaGrid();
        readonly Plate[] plates = new Plate[9];
        readonly List<Renderer>[] arms = new List<Renderer>[9];
        readonly Transform[] tiles = new Transform[9];

        protected override void Build(bool alreadySolved)
        {
            if (alreadySolved) SolveGrid();
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3((i % 3 - 1) * Spacing, 0f, (i / 3 - 1) * Spacing);
                plates[i] = AddPlate(at);
                tiles[i] = new GameObject("Tile").transform;
                tiles[i].SetParent(transform, false);
                tiles[i].position = transform.position + at;
                DrawTile(i);
            }
            // Where the lava comes in, and where it has to get to.
            Shape(PrimitiveType.Cube, new Vector3(-7.9f, 0.08f, 0f), new Vector3(2.2f, 0.06f, 1f), Flame);
            Shape(PrimitiveType.Cylinder, new Vector3(8f, 0.6f, 0f), new Vector3(1.2f, 0.6f, 1.2f), new Color(0.6f, 0.1f, 0.05f));
            Colour();
        }

        // Turn channels along the one route until lava gets through (used when a save already solved it).
        void SolveGrid()
        {
            int[,] want = { { 0, 1, 9 }, { 0, 2, 6 }, { 1, 2, 10 }, { 2, 2, 12 }, { 2, 1, 3 } };
            for (int k = 0; k < 5; k++)
                for (int n = 0; n < 4 && grid.Open(want[k, 0], want[k, 1]) != want[k, 2]; n++) grid.Turn(want[k, 0], want[k, 1]);
        }

        void DrawTile(int i)
        {
            if (arms[i] != null) foreach (var a in arms[i]) Destroy(a.gameObject);
            arms[i] = new List<Renderer>();
            int open = grid.Open(i % 3, i / 3);
            var sides = new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };   // N, E, S, W
            for (int s = 0; s < 4; s++)
            {
                if ((open & (1 << s)) == 0) continue;
                var size = s % 2 == 0 ? new Vector3(0.8f, 0.06f, Spacing / 2f) : new Vector3(Spacing / 2f, 0.06f, 0.8f);
                var arm = Shape(PrimitiveType.Cube, Vector3.zero, size, Dead);
                arm.transform.position = tiles[i].position + sides[s] * (Spacing / 4f) + Vector3.up * 0.1f;
                arms[i].Add(arm);
            }
        }

        protected override void Tick()
        {
            if (Solved) return;
            for (int i = 0; i < 9; i++)
            {
                if (!plates[i].Pressed()) continue;
                grid.Turn(i % 3, i / 3);
                DrawTile(i);
                Colour();
            }
            if (grid.Solved) Solve("The lava finds its way. A gate grinds open.");
        }

        void Colour()
        {
            var wet = grid.Flow();
            for (int i = 0; i < 9; i++)
                foreach (var arm in arms[i]) Paint(arm, wet[i] ? Flame : Dead);
        }
    }
}
