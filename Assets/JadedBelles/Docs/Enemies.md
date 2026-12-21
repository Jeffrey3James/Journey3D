# Enemies: Normal, Elite, MiniBoss, Boss

How an enemy is built in Journey 3D, and how to make the three tougher kinds. Follows the engine rule: the thinking, the numbers and the
weapons are pure C#; Unity components only read them and move things.

## 1. How an enemy is put together

| Piece | Where | Pure C#? | What it does |
|---|---|---|---|
| `EnemyTier`, `EnemyTiers` | `Game/Combat/EnemyTier.cs` | yes | The tier table: health, XP, Attack, Defense, speed, knockback, flinch, default weapon |
| `EnemyWeapons` | `Game/Combat/EnemyWeapons.cs` | yes | Weapon ids 101 to 104 (100 Beast Claw is registered by `CombatWorld`) |
| `EnemyBrain`, `EnemyPhase` | `AI/Brains/EnemyBrain.cs` | yes | Idle, notice, fight, give up, walk home, flee, and now phases |
| `AttackBrain`, `WanderBrain`, ... | `AI/Brains/` | yes | The pieces `EnemyBrain` is built from |
| `BrainHost` | `Game/Unity/BrainHost.cs` | no (adapter) | Senses the world, asks the brain, moves the object, raises `AttackRequested` and `PhaseChanged` |
| `EnemyController3D` | `Game/Unity/EnemyController3D.cs` | no (adapter) | Health, weapon, knockback, loot, XP, quest Defeat event, pooling |
| `CombatWorld` | `Game/Unity/CombatWorld.cs` | no (adapter) | Shared weapon services, registers the enemy weapons |
| `LootTables` | `Game/Model/LootTables.cs` | yes | What each creature drops |
| `SpawnerAuthoring` | `Game/Unity/Spawning/` | no (adapter) | Camps, respawns, one-shot spawns |

One attack, start to finish: `BrainHost` thinks and the brain says *attack* -> `BrainHost.AttackRequested` -> `EnemyController3D` calls
`Weapon.TryAttack` -> the weapon's wind-up runs (the object stands still, `CombatPuppet` shows the swing) -> the hit resolves through the
3D target query -> `PlayerCombat3D` takes it through `PlayerController3D.TakeHit` (a roll still dodges it).

## 2. A normal enemy

1. Empty GameObject with a `CharacterController` (or any Collider) and a model child.
2. Add `BrainHost`: **Type** `Enemy`, **Aggro Range** 6, **Lose Aggro Range** 9, **Leash Range** 14, **Attack Range** 1.0, **Walk Speed** 1.2, **Run Speed** 2.5.
3. Add `EnemyController3D`: set **Key** (the quest Defeat key), **Max Health**, **XP**, a loot item or a **Loot Table Name**, and drag the `BrainHost` into **Brain**.
4. Leave **Tier** `Normal` and **Weapon Id** `0`: it swings the Beast Claw (reach 1.2).

Rule of thumb: **Attack Range** a little under the weapon's reach, or it swings at nothing.

A `Wander` or `Flee` brain never attacks, so animals stay harmless. The `Enemy` and `Attack` brain types fight.

## 3. The tiers

`Max Health`, `XP` and the rest on the enemy are its **Normal** values; the tier changes them from one table (`EnemyTiers`).

| Tier | Health | XP | +Attack | +Defense | Speed | Knockback taken | Flinches | Default weapon |
|---|---|---|---|---|---|---|---|---|
| Normal | x1 | x1 | 0 | 0 | x1 | x1 | yes | 100 Beast Claw |
| Elite | x2.5 | x3 | +2 | +10 | x1.1 | x0.6 | yes | 101 Elite Rend |
| MiniBoss | x6 | x8 | +4 | +20 | x1 | x0.3 | no | 102 Brute Slam |
| Boss | x15 | x25 | +8 | +30 | x1 | x0.1 | no | 103 Titan Cleave |

Defense cuts every hit to `100 / (100 + Defense)`: +10 takes about 9% off, +30 about 23%.

Weapons (every swing has a long wind-up on purpose, that is the dodge window):

| Id | Name | Moves | Reach |
|---|---|---|---|
| 100 | Beast Claw | one slow swipe | 1.2 |
| 101 | Elite Rend | two quick swipes, the second shoves | 1.4 |
| 102 | Brute Slam | swing, then a slow slam all around it | 2.2 |
| 103 | Titan Cleave | two wide cleaves, then a huge slam | 3.0 |
| 104 | Titan Fury | the same moves, 35% faster, harder | 3.0 |

## 4. Recipes

Start from a normal enemy, then:

**Elite** (a stronger version of something already in the world)
- `EnemyController3D`: **Tier** `Elite`. Same **Key** as the normal one, so quests that count it still count it.
- Scale the model up about 1.25x on the prefab, and give it its own colour. Make it a Prefab Variant of the normal enemy.
- `BrainHost`: **Attack Range** 1.25. Optional enrage: one phase at 0.3, **Speed Multiplier** 1.3.

**MiniBoss** (a guard, a camp leader)
- **Tier** `MiniBoss`, its own **Key** (for example `boar_chief`), **Max Health** about 40.
- `BrainHost`: **Attack Range** 1.7, **Aggro Range** 10, **Leash Range** 20.
- One phase "Second wind" at 0.5: **Speed Multiplier** 1.25.
- **Loot Table Name** for a real drop, and clear **Loot Item Id** (it defaults to `rabbit_meat`).

**Boss**
- **Tier** `Boss`, own **Key** (the quest `Defeat("...", "shadow_king", 1)` matches it), **Max Health** about 40 (= 600).
- `BrainHost`: **Attack Range** 1.8, **Aggro Range** 12, **Lose Aggro Range** 20, **Leash Range** 0 (it never gives up).
- Phases (the order of the list does not matter, the **Enter Below Health** value does):
  - "Quickened": 0.66, **Speed Multiplier** 1.2
  - "Fury": 0.33, **Speed Multiplier** 1.4, **Weapon Id** 104
- Spawner for a one-time fight: **Mode** `Refill`, **Max Alive** 1, **Total Limit** 1 (never respawns). Place it by hand instead and it never respawns either.

Phases only go forward: healing does not undo an enrage. A pooled boss starts again in phase one on its next spawn.

## 5. Loot

`EnemyController3D` takes either one item (**Loot Item Id**, **Loot Amount**, **Loot Chance**) or a table by name:

```csharp
// Game/Model/LootTables.cs
public static readonly LootTable BoarChief = new LootTable()
    .Always(Items.boarMeat, 2, 4)
    .Maybe(Items.boarTusk, 0.35f);
```

then **Loot Table Name** = `BoarChief`. You can also set `enemy.Loot = LootTables.BoarChief;` from code. A table wins over the single item.

## 6. Hooks

- `EnemyController3D.PhaseChanged(int index)`: a boss health bar, a cutscene, music.
- `EnemyController3D.Profile`: the tier numbers in use.
- `Tools > Engine > Run self-tests`: now also runs `EnemyTierSelfTest` and the phase tests in `BrainSelfTest`.

## 7. Not in yet

- A boss health bar on screen.
- A boss staying dead after a scene reload (`SceneStateStore.SetCleared` is the place for it).
- Tiers on the 2D `EnemyController` (the tier table is shared, it needs the same few lines).
- Elite visuals beyond a bigger model (a tint or an aura).
- Ranged and summoning attacks: the weapon system supports projectiles, there is just no boss weapon that uses one yet.
