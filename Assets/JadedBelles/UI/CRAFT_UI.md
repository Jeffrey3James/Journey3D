# Crafting tables: one screen, any kind of table

One UI Toolkit screen (`CraftScreen.uxml/.uss`) draws every crafting table. What makes a table different is DATA:

| Piece | Where | What it decides |
|---|---|---|
| `CraftStationDef` | C#, `engine.Stations` | the table's title, its layout file, its input slots (and what each accepts), which recipes it shows |
| Layout UXML | `Resources/UI/CraftLayout_*.uxml` | where the slots, output and buttons sit (any shape) |
| `CraftSession` | C#, only if the rules differ | how placing, matching, taking, pouring or heating work |

Out of the box: `stove` (3 slots over a pot, the engine's per-stove state), `workbench` (3x3 grid), `alchemy` (base / reagent / catalyst).

## Point a table in the world at a kind
On the table's `OpenAuthoring` (panel = Craft) fill **Station Id**: `stove`, `workbench`, `alchemy`, or your own. Empty = the stove.
In code: `InteractionAction.Open(UiPanel.Craft, "alchemy")`. Each table in the world keeps its own state by its interactable id.

## Add a new kind of table (for example a forge)
1. Copy `CraftLayout_Grid3x3.uxml` to `CraftLayout_Forge.uxml` and rearrange it. It only needs `slot-0..slot-N` and `output`.
2. Register it once, with your other content: `engine.Stations.Register(new CraftStationDef("forge", "Forge", "UI/CraftLayout_Forge").WithSlots(4));`
3. Give recipes to it: `new Recipe("nails", "Nails").Need("iron", 1).Give("nails", 4).At("forge")`.
Done. No presenter or screen code changes.

Different rules (a timed smelter, a random brew): subclass `CraftSession`, override what differs, and attach it with `.Using((engine, def, id) => new MySession(engine, def, id))`. A session publishes buttons and gauges with `Controls()`; a layout shows one by containing an element named `ctl-<id>` (Button, Label or ProgressBar). Leave it out of a layout and it is not shown.

## How the stove table works
Pour (from the selected canister) -> click ingredients in the inventory (they are taken from the bag as they go in) -> Light -> take the dish from the output before it burns. The pot keeps cooking while you are away, as long as the stove is lit. Cooked dishes go to `engine.Food` (not saved yet). Plain recipes with no station (the tutorial stew) are still in the stove's book: click one to make it at once.

## Setup
Nothing new if the Inventory screen already works: the `UI` object with UIDocument + UiToolkitBackend + UiBootstrap serves the crafting screen too. The old IMGUI stove menu steps aside automatically while it does.

Icons: drop a sprite at `Resources/Icons/<itemId>` and the item shows it. Without one a slot shows two letters.
