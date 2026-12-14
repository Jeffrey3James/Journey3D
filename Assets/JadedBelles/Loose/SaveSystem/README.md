# Save System

Namespace `SaveSystem`. It owns the save **file** and the **player extras**. The game engine owns almost everything else.

## Layout (pure C# core, Unity adapter on top)

```
SaveSystem/
  Core/                             JadedBelles.Save.Core (noEngineReferences = true)
    GameData.cs                     GameData + PlayerSave (plain data)
    ISerializer.cs                  text format, supplied by the engine layer
    IDataService.cs                 where saves live (list / load / save / delete)
    FileDataService.cs              one file per player in a folder (System.IO only)
    FileDataServiceSelfTest.cs      FileDataServiceSelfTest.Run(), no framework needed
  UnityAdapter/                     JadedBelles.Save.Unity
    JsonUtilitySerializer.cs        ISerializer using JsonUtility
  SaveLoadSystem.cs                 the Unity MonoBehaviour that drives save / load
```

Everything in `Core/` is pure C#, so a different game engine only needs its own `ISerializer`, a save folder path, and a replacement for `SaveLoadSystem.cs`.
`SaveLoadSystem.cs` still holds Unity-specific work (scenes, finding the player, map host). Moving that logic into `Core` behind interfaces is a possible follow-up.

Saves are written as `<playerName>.json` in `Application.persistentDataPath`. The file is written to a `.tmp` file first and swapped in, so a crash mid-save cannot destroy the previous save.

## What gets saved

One save file per player, serialized from `GameData`:

| Field | What it holds | Who fills it |
|---|---|---|
| `playerName` | Save slot name | `SaveLoadSystem` (from `PlayerMediator`) |
| `CurrentLevelName` | Active scene name at save time (defaults to `"Demo"`) | `SaveLoadSystem` |
| `hasSave` | `true` once a real save was written. `JsonUtility` turns null objects into empty ones, so this says whether `engine` and `player` are real | `SaveLoadSystem` |
| `player` (`PlayerSave`) | Position, Y rotation, level, XP, skill/paragon points, health, `SpellIds` | `CapturePlayer()` |
| `engine` (`GameCore.EngineSave`) | Quests, flags, bag, gold, armor, weapons (gear), doors/openings, used interactables, canisters, stash | `GameEngine.Save()` |
| `mapFog` (`Maps.ExplorationSnapshot`) | Fog of war. An empty one means nothing explored | `MapHost.SaveFog()` |

Not saved yet: cooked food (`GameEngine.Food` is marked "Not saved yet"), spells and skills (hook in through the events below).

## Flow

### New game
```
NewGame()
  -> new GameData { playerName, CurrentLevelName = "Demo" }
  -> EngineBootstrap.PendingLoad = null        (so the engine runs StartGame)
  -> ApplyMapFog()                             (whole map unexplored)
  -> dataService.Save(gameData)                (empty file so the slot shows in the list)
```

### Save
```
SaveGame()
  -> engine = EngineBootstrap.Engine           (warns and returns if no game is running)
  -> gameData.engine  = engine.Save()
  -> gameData.player  = CapturePlayer()        (fires CapturingPlayer so others can add data)
  -> gameData.mapFog  = MapHost.SaveFog()      (if a map exists)
  -> gameData.CurrentLevelName = active scene name
  -> gameData.hasSave = true
  -> dataService.Save(gameData)
```

### Load
```
LoadGameAsync(playerName)
  -> gameData = dataService.Load(playerName)
  -> default CurrentLevelName to "Demo" if blank; default mapFog if null
  -> ApplyMapFog()                             (applied again later if the map isn't up yet)
  -> EngineBootstrap.PendingLoad = gameData.engine   (only if hasSave && engine != null)
  -> sceneLoader.LoadSceneGroup(1)             (game scene starts)

EngineBootstrap (in the game scene)
  Awake : PendingLoad set?  -> skip StartGame
  Start : register scene content, then engine.Load(PendingLoad), clear PendingLoad
          -> raise LoadApplied(engine)

SaveLoadSystem.OnEngineLoaded(engine)          (subscribed to LoadApplied)
  -> ApplyMapFog()
  -> restore level/XP/points/health, move the player to saved position and rotation
  -> fire RestoringPlayer so others can restore their extras
```

The order matters: the engine is loaded only after the scene's content is registered, and the player is restored only after the engine has loaded.

### Other entry points
- `ReloadGame()` reloads the current player's save.
- `DeleteGame(name)` deletes a save file.
- `GetSaveData()` runs on `Start` and pushes each known save name to `SaveChannel` so the UI can build its slot list.

## Extending the save

To save something the engine does not hold (spells, skills):

```csharp
SaveLoadSystem.CapturingPlayer += save => save.SpellIds.AddRange(myIds);
SaveLoadSystem.RestoringPlayer += save => Restore(save.SpellIds);
```

To save something that belongs to the game state itself, add it to `EngineSave` in `GameEngine.cs`. Every field must be something `JsonUtility` can store (no dictionaries); `EngineSelfTest` checks this.

## Known issues (as of this commit)

**1. `IDataService`, `FileDataService`, `JsonSerializer`: resolved.** They were referenced but not defined anywhere in the repo. `IDataService` and `FileDataService` now exist in `Core/`. `JsonSerializer` is replaced by `ISerializer` plus `UnityAdapter/JsonUtilitySerializer`.

**2. Still missing (referenced by `SaveLoadSystem.cs`, not defined in the repo):** `PersistentSingleton<T>`, `Systems.SceneManagement.SceneLoader` (`LoadSceneGroup(int)`), `StringEventChannel`, `PlayerMediator`, and the `KBCore.Refs` package (`[Anywhere]`).

**3. Nothing calls it yet.** No other script references `SaveLoadSystem`, and no scene or prefab uses its script GUID.

**4. Dead compatibility code.** Nothing references `ISaveable`, `IBind<T>`, or the `[Obsolete]` `Update*` / `ExposePlayer*` methods outside `SaveLoadSystem.cs`. They can be deleted.

**5. Old scene loader.** `SceneLoader.LoadSceneGroup(1)` belongs to the old system. The repo now has `SceneSystem` (`ISceneLoader`, `SceneId`, `SceneFlow`). Decide whether the game scene loads through it before rewriting `LoadGameAsync`.
