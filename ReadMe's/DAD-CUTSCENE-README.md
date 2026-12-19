# Dad's errand as a cutscene (gestures from the idle pack)

Dad's first talk ("the errand", quest step `talk_abraham`) plays a short Fantacode cutscene instead of the dialogue box
conversation. He says the same lines, split into six beats, and each beat plays a simple gesture (nod, point, head shake...)
from `Synty/AnimationIdles`.

**Not run in Unity.** I can't open Unity from here, so the two C# files were only syntax-checked. Treat the first run as a test
(steps below).

## What's in the patch

| File | What it does |
|---|---|
| `Assets/Editor/DadCutsceneSetup.cs` (+ `.meta`) | Menu tool **Tools > Journey To The End > Set Up Dad Cutscene**. Does all the Unity-side setup (below). |
| `Assets/JadedBelles/Game/Unity/TalkAuthoring.cs` | Two new optional fields so an NPC's Talk can play a cutscene instead of its conversation. |
| `ReadMe's/DAD-CUTSCENE-README.md` | This file. |

Nothing else changes. With both new `TalkAuthoring` fields empty, every NPC behaves exactly as before.

### What the menu tool does (all steps skip what already exists)

1. Switches `Synty/PolygonGeneric/Models/Generic_Characters.fbx` to a **Humanoid** rig. The idle clips are Humanoid; Dad's model was
   Generic, and Humanoid clips can't play on a Generic rig. It then checks Unity built a valid Humanoid avatar and says so if not.
2. Creates `Assets/Animations/Dad/AC_DadTalk.controller`: an `Idle` loop (`A_POLY_IDL_Base_Masc`) plus one-shot gesture states
   (`Greet`, `NodSmall`, `NodLarge`, `ShakeSmall`, `PointForward`, `PointForwardSmall`, `PointLeft`, `PointRight`, `LookLeft`,
   `LookRight`, `Plead`). Every gesture returns to `Idle` by itself.
3. Opens `Journey3D.unity` and gives Dad's model (the child under `Abraham`) that controller. Root motion is turned off.
4. Builds a Fantacode graph named `abraham_errand` under the Cutscene Graph Editor object: Start, then six Dialogue nodes in a
   chain. Each Dialogue node has "play animation" ticked, pointing at Dad's Animator and one of the states above.
5. Sets `Abraham`'s `TalkAuthoring`: `cutsceneId = abraham_errand`, `cutsceneWhileActive = talk_abraham`.

### How the Talk change works

- While quest node `talk_abraham` is **Active**, pressing Talk on Dad plays the cutscene through your existing
  `FantacodeCutsceneBridge` (`engine.PlayCutscene`), so input locking and the camera hand-off behave as for any other cutscene.
- When the cutscene ends (finished or skipped), `TalkAuthoring` raises the same `Talk` / `abraham` quest event the conversation
  raises, so `talk_abraham` completes the same way.
- At any other time (rations step, idle nudge, etc.) Dad's normal conversation runs.

## Apply and test

1. `git apply dad-cutscene.patch`, then open the project and let it compile. Check the Console is clean.
2. **Tools > Journey To The End > Set Up Dad Cutscene** and read the summary it shows.
3. Press Play **from the Bootstrap scene**. The Cutscene Manager lives there, not in Journey3D, and the Fantacode player needs it.
4. Walk to Dad while `talk_abraham` is active and press Talk. Expect: dialogue box, Dad does a gesture per line, skip key
   advances, control returns after the last line, and the quest moves on.
5. Talk to him again: you should get the normal conversation.

Then commit what the tool made: `AC_DadTalk.controller` (+ meta, + the `Animations/Dad` folder meta), the changed
`Journey3D.unity`, and `Generic_Characters.fbx.meta`.

If your existing Fantacode test cutscene doesn't play yet, sort that out first; this relies on the same bridge.

## If something looks wrong

| Symptom | Likely cause |
|---|---|
| Dad stays in a T-pose or doesn't move | Rig step failed. Select `Generic_Characters.fbx` > Rig tab > Animation Type = Humanoid > Configure..., fix red bones, Apply. |
| Console: "no cutscene bridge" / "bridge has nothing with that id" | `FantacodeCutsceneBridge` missing from Journey3D, or the graph object isn't active. The graph's object name must be `abraham_errand`. |
| NullReference in `CutscenePlayer.Awake` | Played from Journey3D directly, so there is no Cutscene Manager. Start from Bootstrap. |
| Talk plays the old conversation | `talk_abraham` isn't Active at that moment (check the quest), or the Talk fields didn't save. |
| Dad pops back to idle between lines | Expected. Fantacode calls `Animator.Rebind()` at the end of each line, then the next gesture fades in. |

## Things to know / tweak

- **Text** is copied from `AbrahamConversation()` as-is, including its typos ("cant", "On the Table there is Map"). I only split it
  at sentence breaks. Edit the nodes in the Fantacode window, or fix it at the source and rebuild.
- **Gesture choices are guesses.** I don't know where the table is relative to Dad, so the table line uses a small forward point
  and "the back of the property" uses `LookRight`. To change one: click its Dialogue node in the Fantacode window and change the
  animation name to another state (`PointLeft`, `PointRight`, `LookLeft`...).
- **Adding a gesture:** add a state to `AC_DadTalk`, give it a clip from `Synty/AnimationIdles`, add a transition back to `Idle`
  (Has Exit Time ~0.9), and use the state's name in the node.
- **Not done:** the camera isn't moved to frame Dad, and Dad isn't turned to face the player. Both can be added as Fantacode
  nodes (Change Camera / Rotate) in the same graph.
- **Rebuilding:** the tool never overwrites. To rebuild, delete `AC_DadTalk.controller` and/or the `abraham_errand` object, then
  run it again.
- **Rig side effect:** the Humanoid switch applies to every character built from `Generic_Characters.fbx`. Nothing else in the repo
  references that avatar apart from the Synty prefabs in `PolygonGeneric/Prefabs/Characters`.
