# The Den Below (DireWolfCave remodel and quest)

## Install
1. From the repo root: `git apply direwolf-den.patch`
2. Open Unity and let it compile.
3. Run **Tools > Journey To The End > Build Dire Wolf Den**. It rebuilds and saves `DireWolfCave.unity`.
4. Check the Console for "not found" warnings or errors.
5. Run **Tools > Engine > Run self-tests**.

The patch holds source only. Unity makes the `.meta` files, and the builder makes the scene changes and a few materials
in `Assets/Journey3D/Materials`. Commit those after building.

## The run
| Room | What happens | What opens the way on |
|---|---|---|
| 1 Den Mouth | Chapter 1 as before: Dad's axe (far west end), the 8 wolves | Sealed gate, after the Banyorp choice |
| 2 Howling Hall | Light 4 braziers from fewest skulls to most. A wrong one puts them all out | Solving it |
| 3 Pack Den | 2 elites and 3 wolves | Killing both elites |
| 4 Bone Vault | 5 stones; touching one flips it and both neighbours. Light all 5 | Solving it |
| 5 Guard's Watch | Miniboss | Killing it |
| 6 Alpha's Throne | Boss | Quest complete: 10 Dire Wolf Pelts |

An unlocked gate still needs the player to walk up and press **Open**.
Stone puzzle solution (spoiler): stones are numbered 0-4 clockwise from the north one. Touch 0, 1 and 3, in any order.

## Changes to existing code
- `JourneyToTheEndQuest.cs`: Skojoldborg and the den now sit side by side under a new `after_banyorp` group.
- `QuestManager.Load`: older saves do not have that group, so it is switched on if anything inside it had started.
- `JourneyToTheEndModel.cs`: 7 new step ids.
- `JadedBelles.Game.Unity.asmdef`: references `JadedBelles.Game.Puzzles`.

## Changing the cave
- Room sizes and gate positions: `Assets/Editor/DireWolfDenLayout.cs`.
- Props, enemy positions, lights: `Assets/Editor/DireWolfDenBuilder.cs`.
- A rebuild replaces the `DireWolfDen` object, so hand edits inside it are lost.
- The old scenery (`Enviroement`, `CenterRoom1`) is switched off, not deleted.

## Play-test these
- Art fit: rock walls, gates and arches are scaled from mesh bounds and have not been seen in Unity.
- Camera in the 6 m passages.
- Fog and ambient light only show when this scene is the active scene.
- The old map picture is removed (it no longer matches); the area is resized.
- Difficulty: the elite, miniboss and boss prefabs are used as they are.

## Already broken before this patch (main at 51fe83a)
The engine self-test still looks for `get_starter_sword` and `sword_collected` (now `get_starter_axe` and
`axe_collected`), so it throws partway. With those renamed in a scratch copy, 2 step-id checks still fail, with or
without this patch.
