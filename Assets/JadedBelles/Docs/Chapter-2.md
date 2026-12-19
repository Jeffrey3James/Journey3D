# Chapter 2: The Road to the Capital

The player is jumped on the road, wakes at Simone's, learns he cannot survive without his Hemdawn Aura, loses a fight to her twins (Carter and Carson), is rejected by all five orbs because he is the anomaly (Dawnbreak), beats the twins, and learns where Banyorp is.

## Steps (all in `JourneyToTheEndQuest.Chapter2()`)

| Step id | Kind | What completes it |
|---|---|---|
| `travel_to_capital` | `Q.Reach` | `Reach` event, key `bandit_pass` |
| `bandit_ambush` | `Q.Cutscene` | Cutscene `bandit_ambush` ends. Sets `ambush_survived` |
| `simone_wake` | `Q.Cutscene` | Cutscene `simone_wake` ends (waking up, trying to leave, the Aura warning) |
| `spar_loss` | `Q.Leaf` | Event `Spar` / `lost`, raised by `ScriptedLoss` when player health hits the floor |
| `kids_beat_you` | `Q.Cutscene` | Cutscene `kids_beat_you` ends (Simone: "see") |
| `try_the_orbs` | Group, all | Touching each of the five orbs: `touch_orb_dawnward`, `_dawnshift`, `_dawnreach`, `_dawnforge`, `_dawnbind` (conversations `orb_dawn*_1`, interactable ids `orb_dawn*`) |
| `orb_reveal` | `Q.Cutscene` | Cutscene `orb_reveal` ends. Sets `dawnbreak_revealed`, `skill_tree_unlocked`, `hud_mana` |
| `beat_kids` | Group, all | `beat_carter` (key `carter`) and `beat_carson` (key `carson`), one defeat each |
| `talk_simone_hideout` | `Q.Talk` | Conversation `simone_1`. Sets `hideout_known` (the map marker appears) |

Two cutscenes run back to back. `bandit_ambush` is started by the quest. `simone_wake` is started by `SceneTransitionOnCutscene` as soon as `SimoneProperty` has loaded, so it never plays over the scene that is unloading.

## Cutscene scripts (the dialogue lives in the Fantacode graphs, not in C#)

**`bandit_ambush`** (road, the pass)
- Crows lift off the rocks and go quiet. Camera pulls back over his shoulder.
- A rope snaps taut behind him. Bandits rise from the rocks, faces wrapped in cloth.
- Leader: "Easy now. Nobody needs to bleed today. Pack, purse, and boots, and you walk on."
- He lunges for a gap, a rider cuts him off, a blow drops him. Muffled sound, camera tilts to the sky, black.
- Leader (muffled): "...hits harder than he looks. Take the pack. Leave him."

**`simone_wake`** (SimoneProperty, the bed; plays right after the fade-in)
- He wakes under a quilt, shoulder bandaged. Simone sits by the window.
- Simone: "I wouldn't. Not unless you want to meet the floor. This is Simone's Hold. My hands found you face down in the road."
- He gets up to leave. Simone: "You won't make it to the capital."
- Simone: "Because you can't harness your Hemdawn Aura. Out there, without it, you will never survive."
- She nods at the door: "Come outside. Meet my kids."

**`kids_beat_you`** (outside, plays when the scripted loss triggers)
- The twins, Carter and Carson, stand over him, Aura glowing around their hands. He is on one knee.
- Simone, calm: "See. You stand no chance."
- Simone: "Round the back there are five orbs. Go and put your hand on each."

**`orb_reveal`** (behind the house; plays right after the fifth orb) - DRAFT beats, rewrite freely
- The player, Simone, and the twins Carter and Carson stand around the five orbs. The twins are the same age and move and react alike: they share glances, finish each other's reactions.
- Every orb has rejected him. Simone: he is the anomaly, Dawnbreak. He has no branch of his own.
- Carter (Dawnbind) and Carson (Dawnreach) react to it. Their usable branches overlap at Dawnforge.
- Simone: the Dawnbreak can put points into all five branches; everyone else is limited to three.

## Setup in Unity (the code does none of this)

1. **Pass trigger**, open-world scene: empty object on the road with a trigger collider and `QuestEventEmitter` (Event Type `Reach`, Key `bandit_pass`, Emit On Trigger on, Only For Tag `Player`).
2. **Cutscene graphs** named exactly `bandit_ambush`, `simone_wake`, `kids_beat_you` (see `Fantacode-Cutscenes.md`). No `CutsceneTrigger` on any of them.
3. **Bootstrap scene**, on any object (it must survive the scene change):
   - `SceneTransitionOnCutscene`: defaults are right (Cutscene Id `bandit_ambush`, Target `SimoneProperty`, Then Play Cutscene `simone_wake`).
   - `ScriptedLoss`: defaults are right (Step `spar_loss`, floor 20%, restore after `kids_beat_you`).
4. **`SimoneProperty` scene**:
   - `SpawnPoint` (Spawn Id `Default`) at the bed.
   - Simone: `TalkAuthoring`, interactable id `simone`, conversation `simone_1`.
   - The twins: two enemies, Quest Keys `carter` and `carson`. For the first fight they must hit hard enough to take the player to the floor but not to zero in one hit.
     For the second fight they must be alive again (spawn them on scene load, or use a spawner that respawns while `beat_kids` is Active).
   - Five orbs behind the house, in ring order Dawnward, Dawnshift, Dawnreach, Dawnforge, Dawnbind. Each is an interactable with the id `orb_dawn*` and the conversation `orb_dawn*_1`.
   - Map marker: an object with `ActivateWhenFlag` (flag `hideout_known`) whose Target is a child object with a `MapTracker` (kind Quest) placed over the castle.
5. `SimoneProperty` is in the `UnitySceneLoader` list and in Build Settings.

## Not built here

- The affinity, mana and skill tree systems themselves. This patch only decides *when* they open: `orb_reveal` sets `dawnbreak_revealed`, `skill_tree_unlocked` and `hud_mana`. Their screens and the mana bar must read those flags (like `CombatHud` reads `hud_health`).
  The rules (five-branch ring, most people limited to their primary plus the two adjacent branches, Dawnbreak free in all five) belong to the skill tree patch.
- The orb reaction lines are draft text, and Dawnforge as the orb that throws him back is a placeholder.
- Taking the player's pack, purse and boots in the ambush.
