# GameSystems (pure C#, five Unity assemblies)

Drop the folders under `Assets/` (e.g. `Assets/Systems/`). Every asmdef has `noEngineReferences` on, so none of it can touch UnityEngine by accident.

## Assemblies and dependencies
```
Game.Core          (nothing)             Vec2, StatId, IStatProvider, IHealable, StatSheet
Game.Vitals        -> Core               Health
Game.Progression   -> Core               LevelSystem, XP curve, per-level stat growth
Game.Weapons       -> Core               weapons, combos, projectiles, damage pipeline
Game.Combat        -> all of the above   CombatantBase (optional glue)
Game.Puzzles       (nothing)             generic puzzle engine, ends in a number combination (own README inside)
```
Vitals, Progression and Weapons don't know about each other. Use only the ones a game needs
(e.g. Core + Vitals + Progression for a non-combat sim, or Core + Weapons for a bare-bones fighter).
Delete `Game.Combat` and implement `IWielder`/`IDamageable` yourself if you want different glue.

| File | What it does |
|---|---|
| Core/CoreTypes.cs | `StatId` (the 7 stats) and `Vec2` |
| Core/Interfaces.cs | `IStatProvider`, `IHealable` |
| Core/StatSheet.cs | Stand-in stat container: base values + removable modifiers. Swap for your real stat system later behind `IStatProvider` |
| Vitals/Health.cs | HP with level scaling, modifiers, regen, damage/heal/died/changed events |
| Progression/Level.cs | XP + level-ups (swappable `IXpCurve`), Skill/Paragon points, `LevelStatGrowth`, `IXpSource` |
| Weapons/WeaponTypes.cs | Enums: WeaponType, WeaponRarity, AttackStyle, ShapeKind, DamageType |
| Weapons/Interfaces.cs | `IWielder`, `IDamageable`, `ITargetQuery`; optional `IKnockbackable`, `IManaPool`, `IStatusReceiver`, `IAbilityTrigger` |
| Weapons/WeaponData.cs | Serializable data: `WeaponData`, `AttackStep`, `AttackShape`, `ProjectileData`, `StatBonus`, runtime `WeaponInstance` |
| Weapons/Damage.cs | Modifier pipeline: Attack, Crit, Defense, Block (add your own `IDamageModifier`) |
| Weapons/OnHitEffects.cs | One-job effects: Knockback, LifeSteal, BonusDamage, ApplyStatus, AbilityProc |
| Weapons/Projectiles.cs | `ProjectileManager` (substepped motion, pierce, team filtering) |
| Weapons/WeaponController.cs | Per-character brain: equip, combo, buffering, hit resolution |
| Weapons/WeaponStorage.cs | `WeaponDatabase` (registry + instance factory), `WeaponInventory` |
| Weapons/ExampleWeapons.cs | Sword (3-hit combo), Bow, Staff. Delete when you have real data |
| Puzzles/ | Generic puzzle engine: any data structure becomes a puzzle, every puzzle reverts to a number combination. See Puzzles/README.md |
| Combat/CombatantBase.cs | Stats + Health + Levels already implementing `IWielder`/`IDamageable`/`IHealable` |

## Hooking it up
1. Subclass `CombatantBase` for player and enemies (supply `Position`, `Facing`, optionally `Radius`).
2. Implement `ITargetQuery.QueryCircle` once (Physics2D overlap or your own grid).
3. Bootstrap:

```csharp
using Game.Core; using Game.Combat; using Game.Progression; using Game.Weapons;

public class Player : CombatantBase
{
    public Player() : base(entityId: 1, team: 0, new LevelSystem(maxLevel: 50)) { }
    public override Vec2 Position { get { return new Vec2(transform.x, transform.y); } }  // from your engine
    public override Vec2 Facing { get { return facing; } }
}

var db = new WeaponDatabase();
ExampleWeapons.RegisterAll(db);                      // or load your own

var services = new WeaponServices { Query = myQuery };
services.Projectiles = new ProjectileManager(myQuery);

var player = new Player();
player.Health.BaseMax = 100;  player.Health.PerLevel = 12;
player.Growth.Set(StatId.Attack, 1.5f);              // per level, applied to Stats automatically
player.Stats.SetBase(StatId.Speed, 10);

var weapons = new WeaponController(player, services);
weapons.Equip(db.Create(ExampleWeapons.RustySword, level: 1));

weapons.AttackStarted += (step, i) => { /* animation; step.WindUp = hit delay */ };
weapons.Hit += r => { /* damage numbers, hit-stop, SFX */ };
weapons.Killed += t => { var x = t as IXpSource; if (x != null) player.Levels.AddXp(x.XpValue); };
player.Health.Died += () => { /* death/respawn */ };
player.Levels.LevelUp += (oldLv, newLv) => { /* fanfare, open skill book */ };

// every frame:
services.Projectiles.Tick(dt);
weapons.Tick(dt);
player.Tick(dt);
if (attackPressed) weapons.TryAttack(aimDirection);
```

## Notes
- Hit lands at the end of `WindUp`; `Recovery` locks out actions; pressing attack during either buffers the next combo step. The combo resets if `ComboWindow` expires.
- Speed affects attack speed: +1% per point (Speed 50 = 1.5x faster), on top of the weapon's own `AttackSpeed`. Change `WeaponServices.AttackSpeedFormula` for another curve.
- Weapon stat bonuses: `controller.StatsWithWeapon` layers them over your stats. Use that OR feed `WeaponInstance.GetStatBonus` into your stat system's modifiers. Not both, or they double count.
- Crit/Block are percents (0-100). Crit multiplier = 1 + (50 + CritDamage)/100. Defense = 100/(100+Def). All tweakable in Damage.cs.
- Defense and Block only apply if the target also implements `IStatProvider` (`CombatantBase` does).
- Level-up grows max HP and heals by the same amount; it does not full-heal. Points are granted on level-up only (start at level 1 with 0).
- Placeholders to tune: level cap 50, XP = 100 * level^1.5, base HP 100 (+10/level).
- Saves: `Levels.Load(...)`, `Health.SetCurrent(...)`, then `RefreshForLevel()`.
- The staff's mana cost is ignored until something implements `IManaPool`.
- Data classes are public-field and `[Serializable]`. For polymorphic `OnHitEffects` in Unity use `[SerializeReference]`, or your JSON loader's type handling.
- `WeaponData.GrantedAbilityId` is just data: your hotbar/ability code reads it on equip.
