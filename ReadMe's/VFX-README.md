# VFX System

One system for every effect. Rules (what plays, how long, how many) are pure C#. Unity only draws.

| Part | Where | Engine |
|---|---|---|
| `VfxSystem`, `VfxCatalog`, `VfxDef`, `IVfxBackend` | `Assets/JadedBelles/Game/Vfx` | none |
| `VfxDirector` (pooling, anchors), `Vfx`, `VfxLibrary`, `VfxEmitter`, `VfxCombatHooks` | `Assets/JadedBelles/Game/Unity/Vfx` | Unity |

`VfxDirector` creates itself when the game starts. No scene setup.

## Plays by itself
| When | Id |
|---|---|
| Someone takes damage | `hit` |
| A heal of 3 or more | `heal` |
| Death | `death` |
| Player levels up | `levelup` |
| A status is on | `status.stilled`, `status.chilled`, `status.beast_form`, ... |
| Ability wind-up / cast | `charge.<ability id>` / `cast.<ability id>` |
| Projectile flying / gone | `projectile` / `impact` |

## Play your own
From code:

    Vfx.Play(VfxIds.Explosion, transform.position);
    var burning = Vfx.Attach(VfxIds.Fire, barrel.transform);
    Vfx.Stop(burning);

From a scene object, with no code: add **VfxEmitter**. A burning house is `fire` with Play On Enable.
To put it out, drop the object's InteractableAuthoring into the emitter and set When Used to Stop.

## Change how it looks
Every id has a plain built-in particle look (small coloured squares), so it works before any art.

1. **Tools > Game Engine > Create VFX library** makes `Assets/Resources/VfxLibrary.asset` with Synty fire and smoke.
2. Add a row: id and prefab.

Ids fall back toward the front: a row for `cast` covers every ability, and `cast.ability.ground_slam` overrides it for one.

The PolygonDarkFantasy effects use their own shader, and some PolygonPrototype ones use old built-in particle shaders.
Check they render under URP before putting them in the library.

## A new kind of effect
A new id under an existing one (`fire.blue`) needs nothing. A new top-level id needs one `Register` call
(see `VfxCatalog`) with its duration (0 = loops), max live, spam guard and priority. An unknown id logs a warning once.

## Test
**Tools > Game Engine > Run VFX self-test** must end in `ALL PASSED`.

## Spell VFX, wave 1
**Tools > Game Engine > Build spell VFX (wave 1)** builds prefabs for Aura Shot, Aura Pulse, Thread, Iron Stance, Aura Blade,
Spark Touch, Ember Edge and Chill Touch in `Assets/JadedBelles/Art/SpellVfx`, using the All In 1 VFX shader, and adds them to
the library. Tune the prefabs and materials freely: building again only fills in what is missing.

| Id | Where it plays |
|---|---|
| `charge.<ability id>` | on the caster during the wind-up |
| `cast.<ability id>` | on the caster, facing the aim |
| `bolt.<ability id>` | flies to each target (Aura Shot, Thread: see `SpellVfx`) |
| `strike.<ability id>` | on each target |
| `imbue.fire` / `ice` / `lightning` | on the held weapon |
| `status.braced` / `status.slowed` | while the status is on (from any source) |

Damage still lands the instant the spell does; a bolt arrives a fraction of a second later.
To try spells without the skill tree, add ability ids (`ability.aura_shot`) to **Grant On Start** on PlayerAbilities.

## Spell VFX, wave 2
**Tools > Game Engine > Build spell VFX (wave 2)**: Slick Patch, Sticky Palm, Dull the Edge, Flame Wave, Shock Chain,
Brittle Frost, Corrosion Touch, Mud Step. Adds two kinds of id: `link.<ability id>` (a jagged line between targets) and
`zone.<kind>` (on the ground while a zone lasts, built at radius 1). A zone with a prefab replaces the placeholder disc.
`status.rooted`, `dulled` and `sundered` show on any source of that status.

## Spell VFX, wave 3
**Tools > Game Engine > Build spell VFX (wave 3)**: Twin Shot, Snap Fire, Charged Shot, Piercing Bolt, Arc Shot, Bounce Shot,
Rapid Fire, Scatter Burst. How each shot flies is in `SpellShots` (pure C#): piercing passes through, arc lobs, bounce goes
target to target, rapid fires five. Charged Shot gathers while held and its bolt is up to twice the size.

## Spell VFX, wave 4 (Dawnforge)
**Tools > Game Engine > Build spell VFX (wave 4)**: Hammer Strike, Aura Rope, Aura Shield, Armor Plate, Spike Wall,
Spear Wall, Stepping Stone, Chain Whip, Turret, Greatsword, Siege Cannon. New id: `shield.<ability id>` loops while that
shield holds. Turrets now show their shots (`bolt.zone.turret`, `strike.zone.turret`).
