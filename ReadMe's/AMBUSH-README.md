# Bandit ambush in the open world

## Install
1. From the repo root: `git apply ambush-cutscene-v2.patch`
2. Let Unity compile, then run **Tools > Journey To The End > Set Up Ambush Cutscene**.
3. Commit the changed `OpenWorld.unity` (and `Bootstrap.unity` if it changed) and the new `.meta` file.

## How it fires
Your existing `bandit_pass` pad is the trigger. It is live during **Travel To The Capital**. Walk into it and
`bandit_ambush` plays, then you wake at Simone's. The setup stages the bandits and cameras around the pad.

## Test without playing Chapter 1
Press Play from Bootstrap, go to the open world, then **Tools > Journey To The End > Play Ambush Cutscene**.
This also sends you to Simone's when it ends.

## Change it
- Position: move `bandit_pass`, delete both `BanditAmbush` and the `bandit_ambush` graph object, then run the setup
  again. Dialogue edits in that graph are lost.
- Dialogue: edit the `bandit_ambush` graph in the Fantacode window. The lines are drafts.
- Bandits: placeholders under `BanditAmbush/Cast`.

`simone_wake` has no cutscene graph yet, so it is skipped with a console warning and the quest moves on.
