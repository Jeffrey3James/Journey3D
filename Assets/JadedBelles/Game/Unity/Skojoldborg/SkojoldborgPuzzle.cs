using System.Collections.Generic;
using Game.Puzzles;
using UnityEngine;

namespace GameUnity
{
    public enum ReachPuzzle { Books, Stacks, Lamps, Bells, Beacon, Levers, Captives, GrainLift, Chutes, Vanes, FogCubes }

    /// <summary>
    /// One puzzle of Regain Skojoldborg Reach, built from primitives. Step on a plate to use it.
    /// Put it under the quest step's ActivateWhileStep gate. Solving saves a flag and raises Puzzle / eventKey.
    /// </summary>
    public sealed class SkojoldborgPuzzle : MonoBehaviour
    {
        public ReachPuzzle kind;
        public string eventKey = "library";
        public float beaconSeconds = 12f;

        sealed class Plate { public Vector3 At; public Renderer Look; public bool Held; }

        static readonly Color Off = new Color(0.45f, 0.45f, 0.48f), Lit = new Color(1f, 0.8f, 0.2f), Done = new Color(0.2f, 0.8f, 0.35f);
        static readonly Color[] Marks = { new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.7f, 0.3f), new Color(0.2f, 0.4f, 0.9f) };
        static readonly string[] Bells = { "North", "East", "South", "West" };

        readonly List<Plate> plates = new List<Plate>();
        readonly List<GameObject> cubes = new List<GameObject>();
        readonly Transform[,] cases = new Transform[3, 2];
        GameObject door;
        LinkedCounters counters;
        OrderedPresses ordered;
        Counterweight lift;
        AllAtOnce all;
        BookReturn books;
        bool built, hinted, solved;

        public bool Solved { get { return solved; } }

        string Flag { get { return "reach_puzzle_" + kind.ToString().ToLowerInvariant(); } }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            if (!built) Build(engine.Facts.HasFlag(Flag));
            if (solved || engine.UiBlocking || engine.Conversation.Active) return;

            var player = PlayerCombat3D.Instance;
            if (!hinted && player != null && Flat(player.transform.position, transform.position) < 9f) { hinted = true; Say(Hint()); }

            if (kind == ReachPuzzle.FogCubes)
            {
                cubes.RemoveAll(c => c == null || c.GetComponent<EnemyController3D>().Dead);
                if (cubes.Count == 0) Solve();
                return;
            }

            if (all != null && all.Tick(Time.deltaTime)) { Say("Too slow. The beacon ropes are reset."); Refresh(); }

            for (int i = 0; i < plates.Count; i++)
            {
                var plate = plates[i];
                bool on = player != null && !player.IsDead && Flat(player.transform.position, plate.At) < 0.9f;
                if (on && !plate.Held) Press(i);
                plate.Held = on;
                if (solved) return;
            }
        }

        string Hint()
        {
            switch (kind)
            {
                case ReachPuzzle.Books: return "Three books, three shelf marks. Carry each one to its colour.";
                case ReachPuzzle.Stacks: return "Push the rolling bookcases until the gaps line up down the middle.";
                case ReachPuzzle.Lamps: return "Work the shutters until only the family crest (the third book) is lit.";
                case ReachPuzzle.Bells: return "A guard mutters the call order: East, West, North, South.";
                case ReachPuzzle.Beacon: return "Cut all the beacon ropes before reinforcements answer.";
                case ReachPuzzle.Levers: return "Pull the cell levers in the order that builds a path up: second, fourth, first, third.";
                case ReachPuzzle.Captives: return "Call a freed captive onto every pressure plate.";
                case ReachPuzzle.GrainLift: return "Load sacks until the counterweight is exactly 15.";
                case ReachPuzzle.Chutes: return "Open the far two chutes and shut the near two, so the grain clears the fire.";
                case ReachPuzzle.Vanes: return "Turn every wind vane to point away from the stairs.";
                default: return "Break the fog cubes.";
            }
        }

        void Build(bool already)
        {
            built = true;
            if (already) { solved = true; return; }

            switch (kind)
            {
                case ReachPuzzle.Books:
                    books = new BookReturn(3);
                    for (int i = 0; i < 3; i++) Add(new Vector3((i - 1) * 4f, 0f, -3f), Marks[i]);           // reading tables
                    for (int i = 0; i < 3; i++) Add(new Vector3((1 - i) * 4f, 0f, 3f), Marks[2 - i] * 0.6f);   // shelves, mirrored
                    break;
                case ReachPuzzle.Stacks:
                    counters = new LinkedCounters(3, new[] { 0, 2, 0 }, new[] { 1, 1, 1 },
                        new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2 } });
                    for (int row = 0; row < 3; row++)
                    {
                        for (int c = 0; c < 2; c++) cases[row, c] = Block("Bookcase", new Vector3(0f, 1.25f, row * 2.5f), new Vector3(3f, 2.5f, 0.8f), new Color(0.35f, 0.2f, 0.08f)).transform;
                        Add(new Vector3((row - 1) * 3.2f, 0f, -3f), Off);   // push plates, clear of the cases
                    }
                    break;
                case ReachPuzzle.Lamps:
                    counters = new LinkedCounters(2, new[] { 1, 0, 0, 1 }, new[] { 0, 0, 1, 0 },
                        new[] { new[] { 0, 1 }, new[] { 0, 1, 2 }, new[] { 1, 2, 3 }, new[] { 2, 3 } });
                    Row(4);
                    break;
                case ReachPuzzle.Bells: ordered = new OrderedPresses(1, 3, 0, 2); Row(4); break;
                case ReachPuzzle.Beacon:
                    all = new AllAtOnce(3, beaconSeconds);
                    Add(new Vector3(-6f, 0f, -3f), Off); Add(new Vector3(6f, 0f, 0f), Off); Add(new Vector3(-4f, 0f, 4f), Off);
                    break;
                case ReachPuzzle.Levers: ordered = new OrderedPresses(1, 3, 0, 2); Row(4); break;
                case ReachPuzzle.Captives: all = new AllAtOnce(3, 0f); Row(3); break;
                case ReachPuzzle.GrainLift: lift = new Counterweight(15, 2, 3, 5, 7, 8); Row(5); break;
                case ReachPuzzle.Chutes:
                    counters = new LinkedCounters(2, new[] { 1, 0, 0, 0 }, new[] { 0, 0, 1, 1 },
                        new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 }, new[] { 3 } });
                    Row(4);
                    Block("Fire", new Vector3(5f, 0.5f, 3f), new Vector3(1.5f, 1f, 1.5f), new Color(1f, 0.35f, 0f), false);
                    break;
                case ReachPuzzle.Vanes:
                    counters = new LinkedCounters(4, new[] { 1, 3, 2, 1 }, new[] { 0, 0, 0, 0 },
                        new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 }, new[] { 3 } });
                    Row(4);
                    for (int i = 0; i < 4; i++) cubes.Add(Block("Vane", plates[i].At - transform.position + new Vector3(0f, 1.2f, 1.6f), new Vector3(0.25f, 0.25f, 1.6f), Lit, false));
                    break;
                case ReachPuzzle.FogCubes:
                    for (int i = -1; i <= 1; i++)
                        cubes.Add(SkojoldborgSpawn.FogCube(transform, transform.position + new Vector3(i * 4f, 0f, 0f)).gameObject);
                    break;
            }
            if (kind == ReachPuzzle.Books) door = Block("Stacks Door", new Vector3(0f, 1.25f, 5f), new Vector3(4f, 2.5f, 0.6f), new Color(0.35f, 0.2f, 0.08f));
            Refresh();
        }

        void Press(int i)
        {
            switch (kind)
            {
                case ReachPuzzle.Books:
                    if (i < 3) { if (books.PickUp(i)) Say("You pick up the book. Find its shelf."); }
                    else
                    {
                        int shelf = 2 - (i - 3);
                        if (books.Place(shelf)) Say("The book slides home.");
                        else if (books.Carried >= 0) Say("The mark doesn't match.");
                    }
                    break;
                case ReachPuzzle.Bells:
                    Say(ordered.Press(i) ? "The " + Bells[i] + " bell rings." : "Wrong call. Start again.");
                    break;
                case ReachPuzzle.Levers:
                    Say(ordered.Press(i) ? "Cell door " + (i + 1) + " swings out into a step." : "The cells slam shut. Start again.");
                    break;
                case ReachPuzzle.Beacon: all.Press(i); Say("A beacon rope snaps."); break;
                case ReachPuzzle.Captives: all.Press(i); Say("A captive takes the plate and holds it."); break;
                case ReachPuzzle.GrainLift: lift.Toggle(i); Say("Counterweight: " + lift.Total + " / " + lift.Target); break;
                default: counters.Press(i); break;
            }
            Refresh();
            if ((books != null && books.Solved) || (ordered != null && ordered.Solved) || (all != null && all.Solved)
                || (lift != null && lift.Solved) || (counters != null && counters.Solved)) Solve();
        }

        void Refresh()
        {
            for (int i = 0; i < plates.Count; i++)
            {
                if (lift != null) Paint(plates[i].Look, lift.On[i] ? Lit : Off);
                else if (ordered != null) Paint(plates[i].Look, Off);
                else if (all != null) Paint(plates[i].Look, all.Done[i] ? Done : Off);
                else if (books != null && i < 3) plates[i].Look.enabled = !books.Shelved[i] && books.Carried != i;
                else if (counters != null && kind != ReachPuzzle.Stacks) Paint(plates[i].Look, counters.Values[i] > 0 ? Lit : Off);
            }
            if (kind == ReachPuzzle.Vanes)
                for (int i = 0; i < cubes.Count; i++) cubes[i].transform.rotation = Quaternion.Euler(0f, counters.Values[i] * 90f, 0f);
            if (kind != ReachPuzzle.Stacks) return;
            for (int row = 0; row < 3; row++)
            {
                int used = 0;
                for (int column = 0; column < 3; column++)
                    if (column != counters.Values[row]) cases[row, used++].position = transform.position + new Vector3((column - 1) * 3.2f, 1.25f, row * 2.5f);
            }
        }

        void Solve()
        {
            solved = true;
            var engine = EngineBootstrap.Engine;
            engine.Facts.SetFlag(Flag);
            foreach (var p in plates) Paint(p.Look, Done);
            if (door != null) Destroy(door);
            Say(kind == ReachPuzzle.Books ? "The last shelf slides open to the stacks." : "Solved.");
            engine.RaiseQuestEvent(GameModel.SkojoldborgModel.StoryEvents.Puzzle, eventKey);
        }

        void Row(int count)
        {
            for (int i = 0; i < count; i++) Add(new Vector3((i - (count - 1) / 2f) * 2.8f, 0f, 0f), Off);
        }

        void Add(Vector3 offset, Color color)
        {
            var look = Block("Plate", offset + Vector3.up * 0.04f, new Vector3(1.6f, 0.06f, 1.6f), color, false).GetComponent<Renderer>();
            plates.Add(new Plate { At = transform.position + offset, Look = look });
        }

        GameObject Block(string name, Vector3 offset, Vector3 scale, Color color, bool solid = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!solid) { var c = go.GetComponent<Collider>(); c.enabled = false; Destroy(c); }
            go.transform.SetParent(transform, false);
            go.transform.position = transform.position + offset;
            go.transform.localScale = scale;
            Paint(go.GetComponent<Renderer>(), color);
            return go;
        }

        static void Paint(Renderer r, Color color) { SkojoldborgSpawn.Paint(r, color); }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
        static void Say(string text) { var e = EngineBootstrap.Engine; if (e != null) e.ShowToast(text); }
    }
}
