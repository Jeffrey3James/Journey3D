# Bouncing Bobbi, wired up

Apply AFTER quest-triggers.patch and wolfmoor-prison.patch, on the same branch:

    git am bouncing-bobbi.patch

In Unity, run (again, if you already have):
1. Tools > Journey3D > Move Prison To Wolfmoor
2. Tools > Journey3D > Rebuild Quest Triggers

## Play through
| Step | What you do |
| --- | --- |
| Jedburg, mole letter, drop-off | Conversations start on their own |
| Travel to Wolfmoor | Walk into town |
| Get arrested (any one) | Stand 2s: wolf pen, muster fire, Hunt Hall front, or Moor Inn. You wake in a cell |
| Locate Bobby | Walk up to her in the middle cell |
| Riot (any one) | Bribe: hold 3s by the guard spot. Self: rally all three cells. Frame: take the item, plant it in the right cell |
| Guards | Defeat 4 |
| Hide bodies | Hold 2s behind the crates |
| Joshua | Defeat him |
| Walk out | Go to the front door |

## Placeholders
- Arrests and riot routes are hold-still spots, not minigames, so you cannot fail one. No chocolate milks needed.
- The tavern brawl has no cutscene asset, so it is skipped.
- Bobbi, guards and Joshua are capsules.
- Joshua is a tough regular fight: no chain phases, and Bobbi does not help.

Not compiled or run in Unity. If the Console shows compile errors, send them to me.
