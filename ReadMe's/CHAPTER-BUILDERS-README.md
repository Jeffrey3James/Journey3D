# Chapter scene builders

**Tools > Journey To The End > Chapters** has one button per chapter after the first:
Build Chapter 2, Build Chapter 3, Build Regain Skojoldborg Reach, Build Reign of Glory.
Each saves a greybox test scene in `Assets/Scenes/Chapters/`. Art scenes are not touched.

Press Play: the quest skips to that chapter (with rewards, flags and Dad's axe). Stations run north in story order.
Grey pads stand in for places, puzzles and minigames. Enemies appear when their step opens.
Cutscenes are skipped because these scenes have no cutscene bridge. Banyorp choice: skipping past it takes the money.

## PR description

Adds chapter scene builders and `GameEngine.SkipTo` for testing later chapters.

Also fixes gaps that stopped the Skojoldborg campaign from finishing:
- Feast conversation never raised Talk/jedburg.
- No conversation for Christian (added a PLACEHOLDER line).
- Skojoldborg conversations were never registered; the letter and both Ansly scenes were never triggered.

Not included: Bouncing Bobbi and Abraham's Past (not attached to the Journey to the End quest tree).
Known, unchanged from main: the engine self-test throws in `InterruptTest` (EngineSelfTest.cs line 916).
