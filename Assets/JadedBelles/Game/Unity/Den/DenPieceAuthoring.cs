using GameCore;
using GameUnity;
using Interactions;
using UnityEngine;

/// <summary>A brazier or stone the player touches. It passes the press to its puzzle.</summary>
public sealed class DenPieceAuthoring : InteractableAuthoring {
  [Header("Puzzle piece")]
  public DenPuzzleController puzzle;
  public int index;

  // A piece only needs a unique id: nothing in the quests or conversations names it.
  protected override bool RequiresDeclaredId { get { return false; } }

  protected override InteractionAction BuildAction () {
    if (puzzle == null) throw new System.ArgumentException("drag a DenPuzzleController into Puzzle.");
    return InteractionAction.Custom(_ => puzzle.Press(index));
  }
}
