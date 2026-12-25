using Game.Puzzles;
using GameModel;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Runs one Den puzzle: the pieces call Press, this lights the right objects and tells the quest when it is solved.
    /// The rules are in Game.Puzzles (BrazierOrderPuzzle, StoneRingPuzzle).
    /// </summary>
    public sealed class DenPuzzleController : MonoBehaviour
    {
        public enum Kind { BrazierOrder, StoneRing }

        public Kind kind;
        [Tooltip("The quest step this puzzle completes. Also the Key of the Puzzle event.")]
        public string stepId;
        [Tooltip("Brazier Order: the piece indices in the order they must be lit.")]
        public int[] order;
        [Tooltip("Stone Ring: which stones start lit (bit 0 = first stone).")]
        public int startMask = 23;
        [Tooltip("One per piece: switched on while that piece is lit.")]
        public GameObject[] glows;
        public string wrongHint = "The flames die. The skulls beside each fire are counting.";

        IPuzzle puzzle;
        BrazierOrderPuzzle braziers;
        StoneRingPuzzle ring;

        void Awake()
        {
            if (kind == Kind.BrazierOrder) puzzle = braziers = new BrazierOrderPuzzle(stepId, order);
            else puzzle = ring = new StoneRingPuzzle(stepId, glows.Length, startMask);
            puzzle.Start();
        }

        NodeState StepState
        {
            get
            {
                var e = EngineBootstrap.Engine;
                var node = e == null ? null : e.Quests.Get(stepId);
                return node == null ? NodeState.Locked : node.State;
            }
        }

        void Update()
        {
            bool done = StepState == NodeState.Completed;   // also holds after a save load
            for (int i = 0; i < glows.Length; i++)
            {
                if (glows[i] == null) continue;
                bool lit = done || (braziers != null ? braziers.IsLit(i) : ring.IsLit(i));
                if (glows[i].activeSelf != lit) glows[i].SetActive(lit);
            }
        }

        public void Press(int piece)
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return;
            if (StepState != NodeState.Active)
            {
                engine.ShowToast(StepState == NodeState.Completed ? "It is done." : "Nothing happens.");
                return;
            }
            if (puzzle.IsSolved) puzzle.Reset();   // solved before a save was loaded: play it again

            var result = braziers != null ? braziers.Move(piece) : ring.Move(piece);
            if (!result.Accepted) return;
            if (result.CompletedPuzzle) engine.RaiseQuestEvent(DireWolfDenModel.PuzzleEvent, stepId);
            else if (braziers != null && braziers.State == 0) engine.ShowToast(wrongHint);
        }
    }
}
