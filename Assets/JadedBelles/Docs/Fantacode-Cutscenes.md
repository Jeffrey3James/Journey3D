# Patch 004: Fantacode cutscenes

Plays Fantacode Studios cutscenes through the engine, so quests, "seen" flags and input locking keep working.

## Apply

From the repository root, on a branch that already has the Fantacode package:

```
git apply --check 004-fantacode-cutscenes.patch
git apply 004-fantacode-cutscenes.patch
```

## Setup in a scene

1. Drag in both prefabs from `Fantacode Studios/Dialogue & Cutscene System/Prefab/Manager`: **Cutscene Manager** and **Cutscene Graph Editor**.
2. Make a graph in **Tools > Cutscene System > Cutscene Editor** and name it, for example `intro`.
3. Add an empty object with `FantacodeCutsceneBridge`. Remove any `EngineCutsceneBridge` from the scene.
4. Trigger it one of these ways, using the graph's name as the id:

| From | How |
|---|---|
| An interactable | `CutsceneAuthoring`, Cutscene Id = `intro` |
| A quest step | The bridge's Quest Triggers list |
| Code | `engine.PlayCutscene("intro")` |

Don't use Fantacode's `CutsceneTrigger` components. The engine would not know the cutscene happened.

The bridge's Library list is only needed when the id differs from the graph name.

## What the bridge does

- Starts the graph, and tells the engine when it ends.
- Turns off the follow camera during the cutscene, then restores the cameras.
- Frees the mouse cursor for choices, then restores it.
- Ends a cutscene that has nothing left to run (for example, every branch's condition failed), with a warning.

## Controls (from the Fantacode database)

Advance: Space, Enter or left click. Choices: arrow keys, then Enter or Space, or click.

## Not included

- **Skip.** The package has no way to skip a whole cutscene.
- **Dialogue ownership.** Your conversation system is unchanged. Fantacode dialogue runs only inside its cutscenes.
- **Fantacode conditions.** Its facts are separate from your quest flags.

## Fix before you make a player build

Several Fantacode scripts have `using UnityEditor;` outside `#if UNITY_EDITOR`. Play mode works, but a standalone
build should fail to compile. This patch does not edit their code.

## Test checklist

The bridge was only simulated outside Unity, so this is its first real run.

- [ ] Project compiles
- [ ] A cutscene with two dialogue lines plays; you can't move; control returns after the last line
- [ ] A choice can be clicked
- [ ] A camera action: the follow camera comes back afterwards
- [ ] A quest step using `Q.Cutscene("watch_intro", "Watch", "intro")` completes
- [ ] A Play Animation node on the player (tag `Player`): sword animations still work afterwards
