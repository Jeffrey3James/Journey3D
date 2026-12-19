# Journey to the End: 3D setup

The 3D controller, orbit camera, 3D input and 3D-aware AI brains were already in the project. What was missing was a
scene that uses them, a 3D target for the sword step, and a 3D quest trigger. This adds those.

> Not compiled or run in Unity yet (no Unity available when it was written). Run **Tools > Engine > Run self-tests**,
> then build the scene, and read the Console on first Play.

## 1. Project settings (once)

| Where | Set to | Why |
|---|---|---|
| Player > Other Settings > **Active Input Handling** | **Both** (or Input Manager (Old)) | `PlayerInputSource3D` reads the old Input Manager. With "Input System Package (New)" only, keys and mouse are compiled out and nothing responds. The builder warns you if this is wrong. |
| Window > TextMeshPro > Import TMP Essential Resources | done | the interaction prompt uses TextMeshPro (your zip already contains it) |
| Render pipeline | URP (already set up) | the builder makes URP/Lit materials |

## 2. Build the scene

**Tools > Journey To The End > Build 3D Scene.** It creates `Assets/Scenes/Journey3D.unity`, adds it to Build Settings, and puts
the materials in `Assets/Journey3D/Materials`. Press Play.

What it places (all greybox primitives, swap in your art, keep the components and ids):

| Object | Components | Notes |
|---|---|---|
| Engine | `EngineBootstrap` (Use Saturday Tutorial **off**, Controller Mode **ThirdPerson3D**), `EngineHud` | builds `JourneyToTheEnd.Create()` |
| Canvas > Prompt | `InteractionPromptView` + TMP text | wired to `EngineBootstrap > Prompt View` |
| Player (tag Player) | `CharacterController`, `PlayerInputSource3D`, `PlayerController3D` | Model child turns to face movement |
| Main Camera | `ThirdPersonCamera` | not parented to the player |
| Abraham | `TalkAuthoring` id `abraham`, conversation `abraham_1` | |
| Map, Dad's list, Dad's sword, Wagon | `PickAuthoring` + `HideWhenUsed` | item ids `world_map`, `dads_list`, `starter_sword`, `wagon` |
| Engine (extra) | `CombatWorld`, `CombatHud` | the weapon system's 3D target query, and the health / level / weapon HUD |
| 6 rabbits | `CharacterController`, `BrainHost` (Wander), `EnemyController3D` key `rabbit` | south of the start |

Pickups are gated with `requiresActive` (their quest step), so talk to Dad first. Clear the field to test freely.

## 3. Controls

WASD move, mouse look, Space jump, Shift sprint, Ctrl or E roll, left mouse attack, F interact/advance dialogue,
Esc frees the cursor (click to lock it again).

## 4. Building it by hand instead

Same table as above. The rules that matter in 3D:

- Ground plane is **world X/Z**. Interactables and the player both go through `GroundSpace`, so nothing else to convert.
- Set **EngineBootstrap > Controller Mode = ThirdPerson3D** and assign **Player** and **Prompt View**.
- `range` on interactables is in metres from the player's pivot (the default 1.7 is tight in 3D; 2 to 2.5 feels right).
- Anything a weapon can hit needs a Collider and a `DamageableBehaviour` (`EnemyController3D` is one).
- Ids must be unique and declared: the object's `id` in a class marked `[InteractableIds]` (`Who`, `Items`).

## 5. Combat in 3D

The 3D scene uses the real weapon system now (combos, wind-up, damage, health), the same as 2D:

| Piece | What it does |
|---|---|
| `CombatWorld` | answers "who is in this swing?" with a 3D physics query on the ground plane (world X and Z). The scene builder adds it; any 3D player or enemy adds one by itself if the scene has none. One CombatWorld serves 2D and 3D, by the engine's controller mode. |
| `PlayerCombat3D` | added by `PlayerController3D`. Player health, stats and level, the held weapon, hits from enemies (rolls still dodge), knocked out and respawn. |
| `EnemyController3D` | a target with health, knockback, a hit flinch and a death; raises the quest Defeat event, drops loot, gives XP. It does not attack back yet. |
| `CombatPuppet` | the animation. Added automatically to the player and to each enemy. |
| `WeaponSocket` | shows the held weapon. Equip from the bag and its model appears at the attachment point (see below). Added automatically to the player. |
| `CombatHud` | health bar (once the story reveals it), level and weapon. Add it next to `EngineHud` (the scene builder does). |

No weapon in hand, no swing. Equip one from the bag (the starter sword) or set `startingWeaponId` on `PlayerCombat3D`.

### The held weapon (`WeaponSocket`)

The weapon appears at an attachment point called **WeaponSocket**. With a real model it is created on the model's right-hand bone
(`Hand Bone Name`, `Hand_R` on the Synty rigs; a Humanoid rig's right hand is the fallback), so the weapon follows every animation.
The grip is worked out from where the thumb and finger bones start: the blade comes out of the top of the fist on the thumb's side,
with the crossguard along the fingers. If it sits a little off, tune `Grip Offset` (metres, in the weapon's own axes: y runs along the
blade) and `Grip Euler` (degrees) on `WeaponSocket`; they move the weapon straight away, even in Play mode. In Play mode the player already
has the component (it adds itself); to keep the numbers, use the component's `Copy Component` menu, stop, then `Paste Component Values`. To use a different bone, drag it (or an empty object under it) into the `Hand` field.
With no hand bone to be found (a greybox capsule), the socket is created under the player's `Model` (right side, a little in front,
tilted forward) instead; move or rotate that object until the weapon looks right, and your changes are kept.

To use your own model for a weapon, add an entry to `WeaponSocket > Visuals`: the weapon's id (Abraham's Blade is `1` in
`JourneyToTheEndWeapons`) and the prefab. The prefab's up axis should run along the blade or shaft and its origin should be in the
grip (the Synty props, such as `SM_Prop_Sword_01`, are modelled that way); position, rotation and scale on the entry fine-tune it. Weapons with no entry get a simple placeholder shaped by their type. Colliders on held models are switched off.

### Animations (`CombatPuppet`)

Each action uses the Animator if it has the matching parameter, and falls back to procedural motion if not, so greybox
primitives animate with no assets, and a real model takes over as soon as its controller has the parameters. All are optional:

| Parameter | Type | When |
|---|---|---|
| `Attack` | trigger | a swing starts (the player's `PlayerController3D` fires it) |
| `ComboIndex` | int | which step of the weapon's combo: 0, 1, 2... |
| `AttackStyle` | int | 0 Swing, 1 Thrust, 2 Area, 3 Projectile |
| `AttackSpeed` | float | the weapon's attack speed multiplier; set it as the swing state's Speed Multiplier |
| `Hurt` | trigger | it took a hit |
| `Die` / `Dead` | trigger / bool | it died. Set `Death Seconds` on the puppet to the length of your death clip |

Procedural motion: a swing (twist), thrust (lunge), slam or cast depending on the step's style, timed to the weapon's
wind-up and recovery; a squash, recoil and red flash when hit; falling over (and shrinking away, for an enemy) when dead.
It animates a child of the object (the player's `Model`, an enemy's first child). An object with no child only gets the
flash and squash, so keep the art in a child.

## 6. Switching between 2D and 3D in one scene

Add `ControllerModeSelector`: put the 2D player and 2D camera in `only2D`, the 3D player and camera in `only3D`, and set
`player2D` / `player3D`. It follows `engine.ControllerMode` and repoints `EngineBootstrap.player`.

## 7. Troubleshooting

| Symptom | Cause |
|---|---|
| Nothing moves | Active Input Handling is "New" only (section 1) |
| Prompt never shows | player out of `range`, or `requiresActive` step is not Active yet ("Not now.") |
| Sword hits nothing | no weapon equipped (open the bag), or the target has no Collider or no `DamageableBehaviour` |
| Health bar is missing | `CombatHud` is not in the scene, or the story has not set the `hud_health` flag yet |
| Rabbit dies but quest does not count | step not Active yet (talk to Dad, pick up the sword, talk again), or `key` is not exactly `rabbit` |
| Red `[Content]` line | a quest id typo; the validator names it |
| Camera jumps in close | something on the camera's `obstructions` layers is behind the player; narrow the mask |
