# Cutscene script template

A cutscene is one text file ending in `.script.txt`. Unity builds it with
**Tools > Journey To The End > Build Cutscene From Script** (The Road from Stormfang)
or **Build Cutscene From Another Script...** (any other file).

## Blank template

Copy this into a new file in this folder and fill it in.

```
# Title of the scene
id: my_cutscene_id
scene: Assets/Scenes/OpenWorld.unity

# actor: name (one word) | model in Synty/PolygonGeneric/Prefabs/Characters
actor: Jedburg | SM_Gen_Chr_Peasent_Male_01
actor: Berber  | SM_Gen_Chr_Street_Female_02

# box: name | x y z (centre) | width height depth | colour
box: Ground | 0 -0.5 0 | 30 1 30 | #5A5348

# mark: name | x y z | facing in degrees (180 faces the camera)
mark: Left  | -1.5 0 2 | 160
mark: Right | 1.5 0 2  | 200
mark: Back  | 0 0 8    | 180

# camera: name | position | point it looks at
camera: Wide  | 0 3 -9  | 0 1.2 2
camera: Close | 0 1.8 -3 | 0 1.4 2

---
# Where and when.
@black on
@cam Wide
@show Jedburg Left
> Narration line that sets the time and place.
@black off
@show Berber Back
@walk Berber Right
Jedburg: First line. Say what changed since we last saw them.
@cam Close
@gesture Berber NodSmall
Berber: Second line.
```

## Commands

A command runs as the **next** line starts. Several can share one line.

| Command | What it does |
|---|---|
| `Name: words` | A spoken line. The name must be an actor. |
| `> words` | Narration, with no speaker. |
| `@cam Camera` | Cuts to a camera. |
| `@show Actor Mark` | Puts an actor on a mark. Actors start hidden. |
| `@walk Actor Mark` | Walks there, then faces the mark's direction. |
| `@hide Actor` | Removes an actor. |
| `@face Actor Other` | Turns an actor toward another actor. |
| `@gesture Actor X` | `NodSmall`, `ShakeSmall`, `Point` or `ChinScratch`. |
| `@black on` / `@black off` | Cuts to black / fades back. Use it for time skips. |

Lines starting with `#` are notes and are ignored.

## Writing tips

- Keep a line under about 120 characters so it fits the dialogue box.
- One thought per line. The player presses a button for each.
- The player's character can be male or female, so write "you" and avoid "son", "he" or "she" for them.
- Don't call Bobbi "she" or spell it "Bobbi" before the jail reveal.
- Open each part with where and when, and end it on a reason to keep watching.

## Playing a new cutscene

A new `id` needs something to start it: a quest step such as
`Q.Cutscene(stepId, "Title", "my_cutscene_id")` plus
`e.PlayCutsceneWhen(stepId, NodeState.Active, "my_cutscene_id", false)`, or a call to
`engine.PlayCutscene("my_cutscene_id")`. The Road from Stormfang is already wired up this way.
