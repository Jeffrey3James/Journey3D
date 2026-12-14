# SceneSystem

Pure C# scene-loading for a Cat Quest-style game: connected overworld zones, dungeons and interiors as separate scenes, all loaded additively behind a persistent bootstrap scene.

**Status:** written but not compiled or run in Unity yet. Expect to fix a typo or two on first import.

## Layout

```
SceneSystem/
  SceneSystem.asmdef              (noEngineReferences = true, pure C#)
  Core/
    SceneId.cs                    SceneId + SpawnId enums (edit these for your world)
    SceneTypes.cs                 SceneLocation, SceneTransition, snapshot
    SceneRegistry.cs              SceneId -> Unity scene name (the only scene strings)
    Interfaces.cs                 ISceneLoader, IScreenFader, ISpawnPlacer
    SceneFlow.cs                  The transition state machine + return stack
    SceneStateStore.cs            Per-scene persistent facts (cleared bosses, respawn timers)
  UnityAdapter/
    SceneSystem.Unity.asmdef      references SceneSystem
    UnitySceneLoader.cs, ScreenFader.cs, SpawnPoint.cs,
    UnitySpawnPlacer.cs, SceneFlowHost.cs, SceneTransitionTrigger.cs
```

## Setup

1. Copy the folder into `Assets/`.
2. Create a **Bootstrap** scene (first in Build Settings). Put in it: the Player (tagged `Player`), the camera, a Canvas with a full-screen black Image + `CanvasGroup` + `ScreenFader`, and one empty GameObject with `UnitySceneLoader`, `UnitySpawnPlacer`, and `SceneFlowHost`. Wire the references in the Inspector.
3. Add every zone/dungeon scene to Build Settings. In `UnitySceneLoader`, add one row per `SceneId` (id, exact scene name, kind). A warning prints for any enum value you forgot.
4. In each scene, add `SpawnPoint` objects (set the `SpawnId`) and `SceneTransitionTrigger` objects (trigger collider).
5. Always press Play from the Bootstrap scene.

## Transitions

| Thing | Kind | Fields |
|---|---|---|
| Zone edge (east of Meadow) | `Normal` | target = Forest, spawn = FromWest |
| Cave mouth | `Enter` | target = Cavern01, spawn = CavernEntrance, returnSpawn = CavernEntrance |
| Dungeon exit door | `Exit` | nothing else; it returns to wherever `Enter` came from |

`Enter` pushes (current scene + returnSpawn) onto a stack, `Exit` pops it. Nested dungeons work, and the stack is saved in the snapshot.

From code: `SceneFlowHost.Instance.Flow.Go(SceneTransition.Normal(SceneId.Kingdom, SpawnId.FromSouth));`

## Sequence

Fade out, `SceneUnloading` event, load new scene additively, unload old scene, update current location, place player at spawn, `SceneLoaded` event, fade in. `Go()` returns false and does nothing while a transition is running, so double triggers are harmless. Use `TransitionStyle.Cut` to skip the fade.

## Dungeon data

Replace the old `Scene` string with the enum:

```csharp
public class DungeonData { public string Name; public int Id; public SceneId Scene; /* LootPool, Boss... */ }
```

The entrance trigger can be built from it: `SceneTransition.Enter(dungeon.Scene, SpawnId.CavernEntrance, returnSpawn)`.

## Per-scene state (respawns, cleared bosses)

Scenes reload fresh every visit. Give each placed boss/chest/enemy spawner a stable int `ObjectId` in the scene, then:

```csharp
if (state.IsCleared(SceneId.Cavern01, bossObjectId)) { /* don't spawn the boss */ }
state.SetCleared(SceneId.Cavern01, bossObjectId);                       // permanent
state.StartRespawn(SceneId.Meadow, spawnerId, now + 300.0);             // timed
if (state.IsReady(SceneId.Meadow, spawnerId, now)) { /* spawn it */ }
```

Spawn from a `SceneLoaded` handler (or from each scene's own start-up script).

## Saving

```csharp
var flowSave  = flow.Snapshot();     // current location + return stack
var stateSave = state.Export();      // cleared + timers
// both are [Serializable] and work with JsonUtility
// load: state.Import(stateSave); flow.Boot(flowSave);
```

`SceneStateStore` is standalone because I haven't seen your Game Facts interface. To fold it in, put the `Export()` result inside Game Facts, or have Game Facts implement the same four calls (`IsCleared`, `SetCleared`, `StartRespawn`, `IsReady`).

## Gotchas

- **Camera:** after a teleport the Cat Quest camera will glide across the map. Subscribe to `Flow.SceneLoaded` and snap it to the player.
- **Spawn placement:** put spawn points a little inside the zone, not on the exit strip.
- **Persistent objects:** anything that must survive transitions (player, camera, UI, your engines) lives in Bootstrap, never in a zone scene.
- **Lighting:** the newly loaded scene is set active, so its lighting settings apply. Bake lighting per scene.
- **2D colliders:** if your triggers are 2D, change `OnTriggerEnter(Collider)` to `OnTriggerEnter2D(Collider2D)`.
- **Enum order:** `SceneId`/`SpawnId` are saved as ints. Only append new values, never reorder.

## Using it with the GameEngine

If you use the `2.5D-RPG-Engine`, add `SceneInteractableSync` (in `2.5D-RPG-Engine (C#)/Unity/SceneBridge/`) to the
Bootstrap scene. When a zone loads, its authoring components (Talk, Use, Pick, Open...) are registered with the engine;
when it unloads they are removed, and a used one-shot interactable stays used. Interactable ids must be unique across
all scenes. Save order and setup are in section 11 of the engine's README.
