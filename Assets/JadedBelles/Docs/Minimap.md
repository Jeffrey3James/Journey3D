# Minimap

Hooks the map code in `Assets/JadedBelles/Maps` into Journey3D.

- The minimap sits in the top right, turns with the camera, and appears once you pick up the **World Map** (`world_map`).
- The background is a top-down picture of the level, taken once by the tool and loaded with the scene.
- Inside a building that has a `MapInterior`, the map switches to a picture of the inside and zooms to fit.
- Characters and gates show as markers.

## Apply

From the repo root, on `feat/playables-patch`:

```
git apply --check minimap.patch
git apply minimap.patch
```

## Set up in Unity

1. Let Unity compile.
2. Open a level (for example Journey3D) and run **Tools > Journey To The End > Minimap > Map This Scene**.
3. Repeat for each level you want mapped.
4. Open **Bootstrap**, press Play and pick up the map (talk to Dad first, so the quest step is open).

## Building interiors

1. In the level, select the building in the Hierarchy.
2. Run **Minimap > Add Interior Around Selection**. An orange box appears.
3. Check the box: it should cover the floor plan, with its **top below the ceiling**. Everything above the top is
   left out of the picture. Change **Size** or move the object if needed.
4. Run **Map This Scene** again.

For another floor, add a second box above the first. The box stays square to the world, so a building turned at an
angle gets some of its surroundings in the picture.

| Key | Does |
|---|---|
| M | open or close the full map |
| + / - | zoom |
| Mouse wheel, drag | zoom and pan the full map |
| Esc | close the full map |

The tool changes and saves the level and `Bootstrap.unity`, and puts the pictures in `Assets/JadedBelles/Maps/Art/`.
Commit those along with the new `.meta` files.

## What the patch changes

| File | Change |
|---|---|
| `Maps/Unity/MinimapHud.cs` | new `Locked` property that hides the map and ignores M |
| `Game/Unity/MinimapUnlock.cs` | new: unlocks the map when you have `world_map` |
| `Assets/Editor/MinimapSetup.cs` | new: the setup tool |
| `Maps/Unity/MapInterior.cs` | new: the box for a building's inside |
| `Maps/Unity/MapHost.cs`, `MapTracker.cs` | switch to the interior the player or a character is in |
| `Maps/Core/Areas.cs`, `MapView.cs` | an area can set its own zoom distance |
| `Docs/Minimap.md` | this file |

## Changing things

- **Map from the start:** turn off `MinimapUnlock` on the Bootstrap `UI` object.
- **Corner or size:** `MinimapHud` on the same object.
- **Zoom or shape:** `MapHost` on the `MapSystem` object.
- **You changed the level:** run **Map This Scene** again to retake the pictures.
- **Fog of war:** off. Set **Fog Cell Size** on `MapArea` (4 is a good start) to turn it on.
- **More markers:** add `MapTracker` to an object and pick its kind. An object hidden by `HideWhenUsed` stays active,
  so a tracker on a pickup would still show after you take it.
- **Level size:** the first run measures it. If the picture is framed wrong, change **Size** on `MapArea` and run again.
- **A level with no map yet:** the minimap stays hidden there.

## Not tested

This has not been compiled or run in Unity. The map code's own README says its Unity layer had not been either,
so fix-ups are possible on first import. Send me the console errors.
