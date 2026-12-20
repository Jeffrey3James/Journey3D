# "The Orbs" cutscene (beats 1 to 7), built as a Fantacode cutscene

Simone walks the player to the five orbs. He touches them one by one (Dawnward, Dawnshift, Dawnreach, Dawnforge, Dawnbind),
each rejects him in its own way, and Simone names it: **Dawnbreak**. Beat 8 (the rematch, the skill tree and mana bar unlocking)
is gameplay, so the cutscene ends on a hook for it instead of building it.

**Not run in Unity.** I can't open Unity from here; both C# files were only syntax-checked. Treat the first run as a test.

## What's in the patch

| File | What it does |
|---|---|
| `Assets/Editor/OrbsCutsceneSetup.cs` (+ `.meta`) | Menu tool **Tools > Journey To The End > Set Up Orbs Cutscene**: builds the controllers, the placeholder set and the graph. Also **Play Orbs Cutscene (Play mode)** to start it for testing. |
| `Assets/JadedBelles/Loose/Fantacode/OrbsCutsceneStage.cs` (+ `.meta`) | Runtime script that animates the orbs, the player's knock-back and the twins' reactions. Lives next to your Fantacode bridge. |
| `ReadMe's/ORBS-CUTSCENE-README.md` | This file. |

It doesn't touch any existing file, and doesn't depend on the Dad cutscene patch (the rig step is repeated and skips if already done).

## What the menu tool does (each step skips what already exists)

1. Makes `Generic_Characters.fbx` a **Humanoid** rig, so the idle-pack clips can play on the placeholder cast.
2. Creates `Assets/Animations/Orbs/AC_OrbsSimone.controller` (Idle, NodSmall, PointForward, ChinScratch, ShakeSmall) and
   `AC_OrbsTwin.controller` (Smug arms-folded default, GlanceRight/Left, ScaredRight/Left, ShakeSmall, Wary).
3. Opens `Journey3D.unity` and adds an **OrbsCutscene** object: a ring of five orbs on pedestals, Simone, Carter and Carson
   (Synty placeholder characters), two inactive cameras, and the `OrbsCutsceneStage` component. Materials go in `Animations/Orbs/Materials`.
4. Builds the graph **`orbs`** under your Cutscene Graph Editor object: 20 lines of dialogue, each with small Trigger Event / Change
   Camera nodes that fire as that line starts.

### Staging

- Simone stands outside the ring facing it; **Carter on her left, Carson on her right**, same arms-folded pose, so the framing is symmetrical.
- The player is placed in the middle of the ring and turns to each orb in turn.
- Camera 1 (`OrbsCam_Wide`) is behind the cast. At the Dawnreach beat it cuts to `OrbsCam_Reverse` (past the ring, looking back at the
  player and the three of them) so you see the faces during the loud part.
- **Twins:** on the burst they flinch and look scared in the same frame (one routine drives both). Glances are mirrored. Carter's
  and Carson's lines differ in voice: Carter jokes, Carson is short and dry.
- **Orbs** are driven by code, not clips: Dawnward dulls to stone-grey; Dawnshift flickers through colors and sputters out;
  Dawnreach flashes and bursts (and throws the player back); Dawnforge shakes, darkens and shrinks; Dawnbind slides away from him.
  I used code instead of the "one orb controller, five variants" idea because it needs no authored clips and swaps cleanly when you
  have real orb art.

## The dialogue

The lines you quoted are word for word: Carter's "Ha. It's picky.", "Mom, what's wrong with him?", and Carson's "That explains why we
could beat him." (lightly worded to fit). **Everything else is a draft** in the same voices. Narration lines (no speaker) cover the
orb reactions and stage directions. Edit text in the Fantacode window, or edit the `Script` array at the top of `OrbsCutsceneSetup.cs`,
delete the `orbs` graph object, and run the tool again.

## Apply and test

1. `git apply orbs-cutscene.patch`, open the project, let it compile, check the Console.
2. **Tools > Journey To The End > Set Up Orbs Cutscene**, read the summary.
3. Move the **OrbsCutscene** object to the real spot (it starts at about -22, 22 on the ground).
4. Press Play **from the Bootstrap scene** (the Cutscene Manager lives there), then **Tools > Journey To The End > Play Orbs Cutscene (Play mode)**.
5. Check: the player is placed in the ring; each orb reacts; the third one throws him down and both twins flinch together; he gets
   back up; the last orb pulls away; the dialogue ends on the "more careful than confident" line and control comes back.

Commit what the tool made: `Animations/Orbs/` (controllers, materials, folder metas), the changed `Journey3D.unity`, and
`Generic_Characters.fbx.meta`.

## Starting it in the real game

I don't know which quest node is "after the first fight", so nothing triggers it yet. Either:
- call `engine.PlayCutscene("orbs")` from your flow, or
- on `FantacodeCutsceneBridge` in the scene, add a quest trigger: that quest node's id, `Completed`, cutscene id `orbs`.

## Beat 8 hook

On the last line, the stage sets him facing the twins, puts them in the careful `Wary` pose, and invokes
**`OrbsCutsceneStage.onFinished`** (a UnityEvent). Hook the rematch, the skill tree unlock and the mana bar there. It fires as the
last line appears; the cutscene closes when the player dismisses it.

## Not done / things to know

- **Twin affinities** aren't decided, so the twins have none (worth settling before the rematch).
- Dawnforge has no actual crack art; it shakes, darkens and shrinks. Swap in a cracked-orb mesh or texture later.
- The player has no "touch" animation (he turns toward each orb). His body is the `Model` child of the Player object; if that is
  missing, the player root is moved instead and its CharacterController is off until the cutscene ends.
- Camera positions are guesses; adjust the two cameras under `OrbsCutscene`.
- Placeholder cast uses masculine idle clips on every character; the Humanoid rig handles it. Feminine clips exist in the pack if
  you want to swap them.
- The orbs and cast are visible in the world all the time. Keep the object active (the stage starts coroutines); to hide them
  until the scene, move it somewhere out of view.

## If something looks wrong

| Symptom | Likely cause |
|---|---|
| Cast stuck in a T-pose | Rig step failed: select `Generic_Characters.fbx` > Rig > Configure..., fix red bones, Apply. |
| "can't play 'orbs'" / bridge warning | No active graph named `orbs`, or no `FantacodeCutsceneBridge` or Cutscene Manager (play from Bootstrap). |
| Nothing moves / orbs don't react | The Trigger Event nodes lost their target (e.g. the OrbsCutscene object was replaced). Delete the `orbs` graph object and the OrbsCutscene object and run the tool again. |
| Player ends lying down or can't move | Cutscene was interrupted. Leave Play mode and re-enter; the stage restores him when it is disabled. |
