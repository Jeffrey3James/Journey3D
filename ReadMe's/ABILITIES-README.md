# Abilities (modular, pure C# core + Unity adapter)

First user: **STILLDAWN**, the Dawnbind pinnacle (time stop). Three small abilities ship alongside it as proof the system is modular.
**Every number is a placeholder.**

## How it fits together

An **ability** is data: a *target selector* (who) + a list of *effects* (what) + cost, cooldown, cast time.

```
AbilityDef  = Selector + [Effect, Effect, ...] + ManaCost / Cooldown / CastTime / Pinnacle / RequireTargets
AbilityBook = which abilities you own (skill tree + grants) and the hotbar they sit on
AbilityCaster = checks, mana, cooldowns, cast time, then runs the selector and effects
```

New behaviour is a new small class, nothing else changes:

- new **effect**: implement `IAbilityEffect` (one method, `Apply(ctx)`). Shipped: `DamageEffect`, `PushEffect`, `InflictStatus`.
- new **shape**: subclass `TargetSelector`. Shipped: `SelfSelector`, `RadiusSelector`, `ConeSelector`, `NearestSelector`.
- new **status**: register a `StatusDef` (see `StatusRegistry.CreateDefault`). Shipped: Slowed, Stilled (time stop), Braced.
- new **ability**: add an `AbilityDef` in `AbilityLibrary.CreateDefault()` and its id in `AbilityIds`.

### Time stop (how STILLDAWN works)

`Stilled` is a status. A stilled creature does not think, move, swing, animate or get knocked back.
Damage it takes meanwhile is **banked** and lands in one lump when time resumes (this echoes the tree's *Time Debt* / *Delay* nodes).
Want untouchable instead? In `StatusRegistry.CreateDefault` set `BanksDamage = false` on Stilled.
Death clears the status and discards the bank.

## Layout

```
Game/Abilities/                  JadedBelles.Game.Abilities  (noEngineReferences)
  StatusSystem.cs                StatusIds, StatusDef/Registry, StatusHost (per-creature statuses)
  AbilityDef.cs                  AbilityIds, AbilityDef, AbilityRegistry, AbilityContext, services, CastFail
  TargetSelectors.cs             Self / Radius / Cone / Nearest
  AbilityEffects.cs              Damage / Push / InflictStatus
  AbilityCaster.cs               ManaPool, AbilityBook (+save), AbilityCaster (IAbilityTrigger)
  AbilityLibrary.cs              Stilldawn, Thread, Iron Stance, Aura Pulse
  AbilityTreeLinks.cs            skill node id -> ability id
  AbilitySelfTest.cs             ends with ALL PASSED
Game/Combat/CombatStatusSelfTest.cs   CombatantBase + statuses
Game/Progression/SkillTree/
  HemdawnTreeImporter.cs         data classes + importer
  HemdawnTreeSelfTest.cs         gates, refunds, bad data
  Data/hemdawn_skill_tree.json   the design data
Game/Unity/Abilities/            goes into JadedBelles.Game.Unity
  PlayerAbilities.cs             put on the player: builds the caster, keys 1-4, small hotbar + mana bar
  StatusPresenter.cs             freezes animators / tints while stilled; per-creature stillResistance
  HemdawnSkillTreeHost.cs        loads the JSON, builds the player's SkillTreeState, binds it
  PhysicsLineOfSight.cs          walls block sight, characters and triggers do not
Game/Editor/AbilitySelfTestMenu.cs    Tools > Game Engine > Run ability self-test
```

## Changed existing files (small, diff them)

- `Game/Combat/CombatantBase.cs`: now has a `Status` (StatusHost), implements `IStatusReceiver`/`IStatusReadout`;
  `ApplyDamage` banks damage while stilled; `Tick` ticks statuses; death clears them.
- `Game/Unity/EnemyController.cs`: stilled = no thinking, swinging or sliding; slows scale movement; auto-adds `StatusPresenter`; status reset on spawn.
- `Game/Unity/EnemyController3D.cs`: **now ticks its Combatant** (it did not before), paused while a menu or conversation is open.
  Same stilled/knockback handling, auto-adds `StatusPresenter`, status reset on spawn.
- `Game/Unity/BrainHost.cs`: standalone movement honours stilled and slow.
- `Game/Progression/SkillTree/SkillTreeDef.cs`, `SkillTreeState.cs`: optional tier gate (`Group`, `GateGroup`, `GateRanks`). Existing trees are unaffected.
- asmdefs: Combat, Unity and Editor reference `JadedBelles.Game.Abilities` (Editor also Combat).

## Setup

1. Merge the folders into `Assets/JadedBelles/`.
2. Run **Tools > Game Engine > Run ability self-test**. It must end in `ALL PASSED` three times (abilities, combat, Hemdawn tree).
3. Add **PlayerAbilities** to the player (or any scene object). In **Grant on start** type `ability.stilldawn` (and any of
   `ability.thread`, `ability.iron_stance`, `ability.aura_pulse`) to test without the skill tree.
4. Play. Press the slot key (1-4). STILLDAWN: 80 mana, 0.8s cast, freezes every enemy in sight (18 units) for 6s, 90s cooldown.
5. Bosses: select the boss, **StatusPresenter > Still Resistance**. 0 = full effect, 0.5 = half as long, 1 = immune.
   Without this STILLDAWN trivialises the Bandyorp fight.

## Skill tree link and the Hemdawn importer

`HemdawnTreeImporter` turns `hemdawn_skill_tree.json` (5 branches x 50 nodes) into a `SkillTreeDef`:

- every node is one rank, one point; a node's description is the JSON `effect` text
- **tier gate, exact:** 6 bought nodes from the tier before opens the next tier; the pinnacle needs 8 of tier V
  (new `SkillNodeDef.Group / GateGroup / GateRanks`, checked in `SkillTreeState`, so refunds respect it too)
- `AbilityTreeLinks.CreateDefault()` maps node id -> ability id and the importer sets `AbilityId`:
  `dawnbind_50` -> STILLDAWN, `dawnbind_01` -> Thread, `dawnward_02` -> Iron Stance, `dawnreach_05` -> Aura Pulse.
  Add a line there each time you build an ability for a node.
- bad data (wrong node counts, duplicate ids, unknown branch, a link to a missing node) is reported in `result.Errors`, never half-loaded
- the real file imports clean: 250 nodes, 4 linked, 139 active/pinnacle nodes with no ability yet (listed in `result.Notes`)

**Not mapped:** the passive stat effects ("+10% max mana") are only text in the data. Buying a Buff node currently does nothing but
count toward the gates. Add `SkillStatEffect`s once you pick real numbers. Who may use a branch (the ring) stays `SkillTreeState`'s job.

Unity: put **HemdawnSkillTreeHost** next to **PlayerAbilities**, drag `Game/Progression/SkillTree/Data/hemdawn_skill_tree.json`
into **Tree Json**. It builds the tree and a `SkillTreeState` for the player (the anomaly: all five branches) and binds it to
`PlayerAbilities`. For testing: **Bonus Skill Points** (e.g. 300) and **Invest On Start** (`dawnbind_01`, `dawnbind_02`, ...).
Saving the tree is not wired: `host.State.ToSave()` / `Load()` are ready for the save system.

```csharp
var result = HemdawnTreeImporter.Import(data, AbilityTreeLinks.CreateDefault());   // pure C#, no Unity
if (!result.Ok) foreach (var e in result.Errors) Log(e);
```

## From code

```csharp
caster.TryCast(AbilityIds.Stilldawn, aim);   // returns CastFail.None or why not
caster.CanCast(id, aim);                     // pure check
caster.CooldownRemaining(id);                // for a HUD
book.Grant(id); book.Assign(slot, id);       // story rewards, hotbar
book.ToSave() / book.Load(save);             // grants + hotbar layout (tree unlocks come from the tree save: load it first)
```

Weapon procs: `PlayerAbilities` sets `WeaponServices.AbilityTrigger`, so `AbilityProcEffect` with a weapon's ability id fires an
ability whose `AbilityDef.ProcId` matches, free of mana and cooldown.

## Known gaps

- **Projectiles in flight are not frozen** (`ProjectileManager` has no freeze). Enemy arrows already flying keep going.
- **The player cannot be stilled yet** by enemy abilities: the player controllers do not read `MoveScale`/`IsStilled`.
- `Thread` here is the plain slow; the tree's tether visuals, Pull, Snare etc. are not built.
- Buff nodes have no stat effects yet (see the importer section). Skill-tree saving is not wired.
- Only 4 abilities; the other four pinnacles (Undawning, Rewrite, Horizonfall, Daybreak Domain) are not implemented.
- Unity code could not be compiled in the build sandbox (no UnityEngine). The pure C# assemblies were compiled and tested;
  the Unity files were reviewed by eye. If the Console shows a compile error, it will be in `Game/Unity/Abilities/` or the edited controllers.
