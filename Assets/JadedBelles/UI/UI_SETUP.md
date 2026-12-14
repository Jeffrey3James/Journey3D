# Canister loadout + UI Toolkit menus: setup

Copy the `Assets` folder over your project's `Assets` folder. The modified files are drop-in
replacements of the ones in the Assets.zip you sent (`changes.patch` shows every line that changed,
in case your copies have moved on since).

## One-time Unity setup (about 2 minutes)
1. Project window > Create > UI Toolkit > **Panel Settings Asset**. Set Scale Mode = Scale With Screen Size, Reference Resolution 1920x1080.
2. Create an empty GameObject named `UI`. Add **UIDocument** (assign the Panel Settings; leave Source Asset empty),
   then add **UiToolkitBackend** and **UiBootstrap** to it.
3. **Delete BagHud** from your EngineHud object. It also listens for I, and the new screen replaces it.
4. Press Tools > Engine > Run self-tests. The new "canister loadout and stash" block should be all `ok`.
5. Play, press **I**. If clicks do nothing, check the scene has an EventSystem whose input module matches your Active Input Handling.

## Using it
- Slot unlock (put on any quest node): `.Grants(new Unlock(CanisterLoadout.UnlockId(0)), 1)` (0, 1 and 2 are slots 1, 2 and 3).
- Define a canister: `ItemDefinition.Canister("id", "Name", value, new Dictionary<string,float>{{"Fire",5}})`
  or declare `new Item("id","Name").As(ItemKind.Canister)` in your model. Three samples are in GameItems.
- Read effects in combat/stats: `engine.Inventory.Canisters.GetTotalBonus("Fire")`.
- A stash chest: an interactable with `InteractionAction.Open(UiPanel.Stash)`.
- Other UI system later: implement `IUiBackend` (4 members) and `router.AddBackend(it, first: true)`. Nothing else changes.
- Another screen: a model (GameCore.Ui), a UXML/USS pair in `Resources/UI`, a presenter, and one `Register` line each in UiBootstrap.

## Not compiled
I had no Unity or C# compiler here, so this is unbuilt. The self-tests cover the rules, the router and save/load; the UXML/USS is untested on screen.
