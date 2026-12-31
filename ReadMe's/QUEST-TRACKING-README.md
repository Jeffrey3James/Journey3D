# Side quest tab and quest tracking

**Not compiled or run in Unity.**

## PR description
The mission tab now has Main and Side tabs. The player can track one side quest; its map markers and glow turn pink
and the main quest markers are hidden until the player goes back to Main. The Dire Wolf den ("The Den Below") is now
listed as a side quest. The choice is saved with the game.

## Controls
- Click the Side tab, then a quest, to track it. Click it again, or the Main tab, to go back.
- N: track the next quest. Controller: hold LT and click L3.

## Test
1. Finish the Banyorp decision. "The Den Below" appears under Side.
2. Track it: the gold marker goes away and a pink one points at the way into the Dire Wolf Cave.
3. Save and load: it is still tracked.

## Known gap
Puzzle and defeat steps inside the den have no marker.
