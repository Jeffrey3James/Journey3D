# Journey3D towns (12 drop-in town prefabs)

Twelve generated towns built from the Synty **PolygonGeneric** kit (`Bld_Base` walls/doors/windows/roofs/pillars, `Env` roads/ground/trees, `Prop` crates/barrels/etc.). Each is one prefab with a `TownRoot` on it: drop it into a scene, then wire your quest to its gates and anchors.

## What I found in the repo

- `Assets/Scenes/BanyorpCastle.unity` is basically empty (a ground plane and a directional light). **There is no cathedral prefab anywhere in the project** (searched names and contents).
- The Synty packs are PolygonGeneric (modular `Bld_Base` set + environment + props) and PolygonPrototype (blocky grey-box set). No Synty fantasy/medieval town pack is installed, so the towns are assembled from the modular Generic kit. The `Saint Vael` cathedral is built the same way (nave, twin bell towers, apse).

## Install

1. Apply the patch (`git apply journey3d-towns.patch`) so the files land under `Assets/Journey3D/Towns/`.
2. Let Unity compile, then run **Journey3D > Towns > Build All 12 Towns**. Prefabs are written to `Assets/Journey3D/Towns/Prefabs/Town_XX_Name.prefab`. Check the Console: any Synty prefab it could not find is listed as a warning.
3. Optional: **Journey3D > Towns > Create Preview Scene (all towns)** lays all 12 out in a grid in `Assets/Journey3D/Towns/TownPreview.unity` so you can fly around and eyeball them.

The patch contains source only. Unity makes the `.meta` files itself the first time it imports them.

## Using a town in a scene

- Drag a prefab in. Reset its transform position to where you want it; everything is relative to the town centre.
- The `Ground` child is a set of Synty grass/dirt tiles. Delete or disable it if the scene has its own terrain.
- Tag your player **Player** so the gate triggers fire.
- Everything is found through `TownRoot`:

```csharp
var town = FindFirstObjectByType<TownRoot>();
Transform arrive = town.GetArrivalPoint("South");      // where the player appears for that gate
TownAnchor mayor = town.GetAnchor("Mayor");             // quest NPC / marker spot
foreach (var a in town.GetAnchors(TownAnchorRole.Inn)) { /* ... */ }
```

- **Gates** (`TownGate`): trigger box + an `Arrival` child just inside. `OnPlayerEntered` is a UnityEvent for you to hook (cutscene, quest event, scene load). To load another scene, add your existing `SceneTransitionTrigger` to the same gate object; it only needs the trigger collider that is already there. Gate kinds: `Both`, `EntranceOnly`, `ExitOnly` (ExitOnly are secondary ways out such as a postern or mine mouth).
- **Anchors** (`TownAnchor`): empty markers with a stable `anchorId` and a `role`. Put an NPC, `InteractableMarker`, spawner or objective on them. Every building also gets an automatic `Door_<buildingId>` anchor on its doorstep, so every house is a ready-made quest location.
- **Buildings** (`TownBuilding`): `buildingId`, `kind`, and a `doorPoint` (just outside the front door, facing out).

## The 12 towns

### 1. Hollowmere  (`Town_01_Hollowmere`)

Crossroads hamlet. Two roads cross at a monument; four open gates (N/S/E/W); inn, smithy and mayor's house near the crossing; no wall.

- Gates: `North` (Both), `South` (Both), `East` (Both), `West` (Both)
- Named anchors: `Plaza`, `Inn`, `Mayor`, `Smith` (+ `Door_*` for each building)

### 2. Ironhold  (`Town_02_Ironhold`)

Walled fort town. Curtain wall with four corner towers, a main gate (S) and a postern (N); keep, barracks and armoury inside.

- Gates: `MainGate` (Both), `Postern` (ExitOnly)
- Named anchors: `GateGuard`, `Keep`, `BarracksW`, `BarracksE`, `Armoury`, `Courtyard` (+ `Door_*` for each building)

### 3. Willowford  (`Town_03_Willowford`)

Linear main-street town. One long east-west street of shops with a mill barn and an inn; gates W/E plus a footpath exit S.

- Gates: `Bridge` (Both), `Highroad` (Both), `Footpath` (ExitOnly)
- Named anchors: `Square`, `Inn`, `Mill`, `Elder` (+ `Door_*` for each building)

### 4. Ringmoor  (`Town_04_Ringmoor`)

Circular town. Houses ring a central plaza with a monument; four radial roads and four gates.

- Gates: `North` (Both), `South` (Both), `East` (Both), `West` (Both)
- Named anchors: `Plaza`, `Mayor`, `Inn` (+ `Door_*` for each building)

### 5. Saint Vael  (`Town_05_SaintVael`)

Cathedral town. A great nave with twin bell towers at the head of a long avenue, rectory, pilgrim inn and graveyard; gates S/E/W.

- Gates: `SouthGate` (Both), `PilgrimGate` (Both), `WestGate` (Both)
- Named anchors: `Cathedral`, `Rectory`, `PilgrimInn`, `Forecourt`, `Graveyard` (+ `Door_*` for each building)

### 6. Brightstall  (`Town_06_Brightstall`)

Market town. A ring road around a stall-filled market square, guildhall to the north, inn to the west; gates S/E/W.

- Gates: `South` (Both), `East` (Both), `West` (Both)
- Named anchors: `MarketSquare`, `Guildhall`, `Inn`, `StallKeeper` (+ `Door_*` for each building)

### 7. Zigzag Pass  (`Town_07_ZigzagPass`)

Switchback town. The road snakes through five legs lined with houses; lookout tower and wayside chapel; lower gate S, upper gate N, overlook exit E.

- Gates: `LowerGate` (Both), `UpperGate` (Both), `Overlook` (ExitOnly)
- Named anchors: `WayChapel`, `LowerBend`, `UpperBend`, `LookoutBase` (+ `Door_*` for each building)

### 8. Greenfurrow  (`Town_08_Greenfurrow`)

Farm village. Scattered farmsteads with barns and fenced fields off a single lane; gates N/S plus a pasture exit E.

- Gates: `SouthLane` (Both), `NorthLane` (Both), `Pasture` (ExitOnly)
- Named anchors: `Crossing`, `Well`, `Farm1..Farm4 (doors)` (+ `Door_*` for each building)

### 9. Ashenmoor  (`Town_09_Ashenmoor`)

Ruined town. Broken houses, a collapsed chapel, dead trees and a crumbling wall; broken gate S, scorched path N, collapsed tunnel W.

- Gates: `BrokenGate` (Both), `ScorchedPath` (Both), `CollapsedTunnel` (ExitOnly)
- Named anchors: `ChapelRuin`, `Ashes`, `Survivor`, `Hoard` (+ `Door_*` for each building)

### 10. Pinewatch  (`Town_10_Pinewatch`)

Forest camp. Cabins around a campfire inside a low palisade, a watchtower and dense pines; trail gate S, ridge exit N.

- Gates: `Trail` (Both), `Ridge` (ExitOnly)
- Named anchors: `Campfire`, `LeaderCabin`, `Watchtower` (+ `Door_*` for each building)

### 11. Deepdelve  (`Town_11_Deepdelve`)

Mining camp. Headframe tower, bunkhouse, office and stockpiles on bare dirt; cart road S and a mine mouth N.

- Gates: `MineMouth` (Both), `CartRoad` (Both)
- Named anchors: `Yard`, `Headframe`, `Bunkhouse`, `Office`, `MineEntrance`, `Stockpile` (+ `Door_*` for each building)

### 12. Banyorp Keep Town  (`Town_12_BanyorpKeepTown`)

Castle town. Walled outer town to the south, a second wall and gatehouse into the inner ward with the keep, chapel and barracks; postern N.

- Gates: `OuterGate` (Both), `InnerGate` (Both), `Postern` (ExitOnly)
- Named anchors: `OuterSquare`, `GateCourt`, `Keep`, `Chapel`, `Barracks`, `Inn`, `WardCourt` (+ `Door_*` for each building)

## Known limits (please read)

- **I could not open Unity here**, so none of this has been compiled or looked at in the editor. I syntax-checked the C# and verified every Synty prefab name exists on disk, and sized/oriented the pieces from the FBX geometry, but expect to tweak after the first build.
- Piece sizes and orientation come from the colliders already stored in the Synty prefabs (Unity space). Important: Unity mirrors the FBX X axis, so every Base wall, roof slab, cap, ceiling and road tile extends toward **-X** from its pivot. `TownKit` accounts for that. I checked it with a numeric simulation of walls closing at corners and roofs landing on wall tops, but have not seen it in the editor. If a roof sits wrong or a door faces the wrong way, the fix is in `TownKit.Bld` / `GableRoof`; every town benefits.
- Gable roofs leave the triangular gable ends open (no end-wall piece was used). Buildings are hollow shells: there are doors you can walk through but no interior floors or furniture.
- Multi-storey buildings are stacked walls with no upper floors; towers have flat roofs with parapets but no stairs.
- Layouts use fixed seeds, so rebuilding gives the same towns. Rebuilding **overwrites** the prefabs, so duplicate one (or make a prefab variant) before hand-editing it.
- Round towers and water were left out because I could not confirm those pieces' pivots without seeing them in Unity.
- Tuning knobs live in `TownLayouts.cs` (one function per town) and `TownKit.cs` (the placement helpers).

## Wolfmoor and Ironfjord

Run **Journey3D > Towns > Build Wolfmoor and Ironfjord**, then **Place Wolfmoor and Ironfjord in OpenWorld**. Layouts are in `StoryTowns.cs`.
