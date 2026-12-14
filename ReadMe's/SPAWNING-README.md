# Spawning (pooled, pure C# core + Unity adapter)

## Layout

```
Game/Spawning/            JadedBelles.Game.Spawning  (noEngineReferences, depends on Game.Core for Vec2)
  ObjectPool.cs           generic pool, no Unity
  SpawnTypes.cs           SpawnKind, Spawner (the rules), SpawnEntry, SpawnRequest, DespawnReason
  SpawnSystem.cs          SpawnSystem<T> + ISpawnHost<T>  (T = whatever your engine calls a live object)
  SpawnSelfTest.cs        runs on plain objects, ends with ALL PASSED
Game/Unity/Spawning/      goes into JadedBelles.Game.Unity
  GameObjectSpawnHost.cs  ISpawnHost<GameObject>: instantiate / park / reuse
  SpawnWorld.cs           one per scene: owns the SpawnSystem, ticks it with the player position
  SpawnerAuthoring.cs     the scene component (inspector -> pure Spawner)
  PooledObject.cs         IPoolable (per-life reset hook) + PooledObject.ReleaseOrDestroy
Game/Editor/SpawnSelfTestMenu.cs   Tools > Game Engine > Run spawn self-test
```

## Changed existing files (all small, diff them)

- `Game/Unity/EnemyController.cs`: implements `IPoolable` (resets health, swing, knockback, brain, weapon level
  on every spawn) and calls `PooledObject.ReleaseOrDestroy` instead of `Destroy` when it dies.
  Enemies you placed by hand in a scene still get destroyed exactly as before.
- `Game/Unity/EnemyController3D.cs`: same treatment for the 3D enemy (health, `Dead`, knockback, brain reset; releases on death).
- `Game/Unity/BrainHost.cs`: new `ResetForSpawn()` (rebuilds the brain, new home = spawn position).
- `Game/Unity/WorldPickup.cs`: pickups come from the pool (`WorldPickup.Spawn` is unchanged for callers). Prefab pickups are
  pooled per prefab; the default coloured dot is pooled from one hidden template. Collected or expired pickups go back to the pool.
- `Game/Unity/CombatWorld.cs`: projectile visuals come from the pool and go back when the shot ends. New `Projectile Prewarm` field (default 16).
  Trails are cleared on reuse so a reused arrow doesn't streak.
- `JadedBelles.Game.Unity.asmdef`, `JadedBelles.Game.Editor.asmdef`: added a reference to `JadedBelles.Game.Spawning`.

## Setup

1. Merge the folders into `Assets/JadedBelles/`, overwriting the four files above.
2. Run **Tools > Game Engine > Run spawn self-test**. It must end in `ALL PASSED`.
3. Add **SpawnWorld** to your Engine object (next to EngineBootstrap / CombatWorld).
4. Make an enemy prefab (EnemyController, BrainHost, Rigidbody2D, Collider2D) in the Project window.
5. Empty GameObject > **SpawnerAuthoring**. Drag the prefab into Entries. Done.

Typical camp: Mode Refill, Max Alive 4, Respawn Delay 20, Radius 3, Activation Range 25, Despawn Range 40.
A raid: Refill, Max Alive 6, Total Limit 20, and listen to `SpawnerAuthoring.Spawned`.

## From code

```csharp
SpawnWorld.Spawn(prefab, position, level);          // one by hand, from the pool
PooledObject.ReleaseOrDestroy(gameObject);          // back to the pool (or Destroy if never pooled)
spawnerAuthoring.Spawner.Alive / .TotalSpawned / .Finished
```

Pure C# (tests, a console server, anything): implement `ISpawnHost<T>` (5 methods), then
`new SpawnSystem<T>(host)`, `AddSpawner(...)`, `Tick(dt, playerVec2)`, `Despawn(instance, reason)`.

## Rules worth knowing

- **Despawn reasons matter.** `Died` = replaced after Respawn Delay and counts toward Total Limit.
  `Recycled` (walked out of Despawn Range) = comes back instantly when the player does, not counted.
  `Cleared` = gone for good (`DespawnAll()` also switches spawners off; `Reset()` + `Enabled = true` restarts).
- **Awake/Start run once per object.** Anything that must happen every life goes in `IPoolable.OnSpawned`.
- Parked objects sit under an inactive root, so a prefab built ahead of time runs no code until first spawned.
- A new spawn keeps the prefab's own height (3D) or depth (2D). Add ground snapping in `GameObjectSpawnHost.Activate` if you need it.
- Despawn Range also limits spawning (otherwise things would spawn and be culled in a loop). Keep it larger than Radius.

## No SpawnWorld in the scene?

Everything above falls back to the old Instantiate/Destroy behaviour, so scenes without a SpawnWorld keep working.

## Global cap

`SpawnWorld > Global Max Alive` limits what SPAWNERS make. Loot drops and projectile visuals are spawned by hand,
so they never count toward it and a drop is never refused.
