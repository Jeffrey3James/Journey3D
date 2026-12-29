using System.Collections.Generic;
using Game.CastleRiddles;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A puzzle in Banyorp's castle. It sits at the middle of its room and builds itself from primitives.
    /// Solving it sets a story flag (which is saved), and the CastleDoor waiting on that flag opens.
    /// </summary>
    public abstract class CastlePuzzle : MonoBehaviour
    {
        public string flag = "";
        public string hint = "";
        public float hintRange = 11f;

        protected bool Solved { get; private set; }
        bool built, hinted;

        protected static readonly Color Dead = new Color(0.12f, 0.1f, 0.09f);
        protected static readonly Color Flame = new Color(1f, 0.4f, 0.02f);
        protected static readonly Color Stone = new Color(0.45f, 0.45f, 0.48f);

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            if (!built)
            {
                built = true;
                Solved = engine.Facts.HasFlag(flag);
                Build(Solved);
            }
            if (engine.UiBlocking || engine.Conversation.Active) return;

            if (!hinted && !Solved)
                foreach (var p in Players())
                    if (Flat(p.transform.position, transform.position) <= hintRange) { hinted = true; engine.ShowToast(hint); break; }

            Tick();
        }

        protected abstract void Build(bool alreadySolved);
        protected abstract void Tick();

        protected void Solve(string message)
        {
            if (Solved) return;
            Solved = true;
            var engine = EngineBootstrap.Engine;
            engine.Facts.SetFlag(flag);
            engine.ShowToast(message);
        }

        protected static PlayerCombat3D[] Players() { return FindObjectsByType<PlayerCombat3D>(FindObjectsSortMode.None); }

        protected static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        protected Renderer Shape(PrimitiveType type, Vector3 offset, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            var c = go.GetComponent<Collider>();
            c.enabled = false;
            Destroy(c);
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + offset;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            Paint(r, color);
            return r;
        }

        protected static void Paint(Renderer r, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }

        /// <summary>A rune plate that fires once each time somebody steps onto it.</summary>
        protected sealed class Plate
        {
            public Vector3 At;
            bool held;

            public bool Pressed()
            {
                bool on = false;
                foreach (var p in Players())
                    if (!p.IsDead && Flat(p.transform.position, At) <= 0.9f) on = true;
                bool pressed = on && !held;
                held = on;
                return pressed;
            }
        }

        protected Plate AddPlate(Vector3 offset)
        {
            Shape(PrimitiveType.Cylinder, offset + Vector3.up * 0.04f, new Vector3(1.8f, 0.03f, 1.8f), Stone);
            return new Plate { At = transform.position + offset };
        }
    }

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
