# Maps

A minimap and a full map for JadedBelles. The rules are pure C#; Unity only draws them.
No strings are used to identify anything: areas are `MapAreaId` (the same number as your `SceneId`), marker kinds are `MarkerType` objects, markers are `IMapMarker`, the camera is an `IMapViewer`.

**Status:** the pure C# core compiles and its 46 self-tests pass (checked with Mono's compiler). The Unity layer (`Maps/Unity`, `Maps/Editor`) has **not** been compiled in Unity. Expect to fix a typo or two on first import, like the SceneSystem.

## What is in the folder

```
Maps/
  Core/        JadedBelles.Maps.Core        noEngineReferences = true, references nothing
    MapTypes.cs        MapVec, MapRect, MapColor, MapAreaId
    Markers.cs         MarkerType, IMapMarker, MapMarker, IMapViewer
    Areas.cs           MapAreaDef, IMapArt, MapRegistry
    Exploration.cs     fog of war (ExploredGrid, Exploration) + save data
    MapView.cs         turns the world into a MapFrame (zoom, rotate, pin, pan)
    MapSystem.cs       the one object that ties it together
    MapSelfTest.cs
  Unity/       JadedBelles.Maps.Unity       references Core + Scenes.Flow + Scenes.Flow.Unity
    MapHost.cs         owns the MapSystem, follows SceneFlow
    MapAreaAuthoring.cs  one per scene: size, picture, fog
    MapViewerTarget.cs   on the player
    MapTracker.cs        on NPCs, shops, enemies, pickups
    MapIconLibrary.cs    optional icon sprites
    MinimapHud.cs, MapElement.cs, PipElement.cs   the UI Toolkit drawing
  Editor/      JadedBelles.Maps.Editor      Tools > Engine > Run map self-tests
```

The core knows nothing about Unity, scenes or UI. To draw the map with something else (uGUI, a test), ask `MapSystem.BuildMinimap()` for a `MapFrame` and draw that; nothing else changes.

## Setup (about 5 minutes)

1. **Copy** the `Maps` folder into `Assets/JadedBelles/`.
2. **MapHost.** In the Bootstrap scene (where `SceneFlowHost` is) make an empty GameObject `Map` and add `MapHost`. Leave "Persist Across Scenes" on. It picks the current area up from SceneFlow by itself. To try a single scene without Bootstrap, set **Start Area** on it.
3. **The player.** Add `MapViewerTarget` to the player. Set **Plane**: `XZ_3D` for 3D, `XY_2D` for top-down 2D. In 3D with a third-person camera, drag the camera into **Heading Source** and the map turns with the camera. In 2D where the player never rotates, untick **Use Heading** and set the minimap's Orientation to `NorthUp` (below).
4. **Each scene that has a map.** Add an empty GameObject `MapArea` with `MapAreaAuthoring`:
   - **Scene**: which `SceneId` this scene is.
   - **Size**: width and depth in world units. Select the object to see the area drawn in the Scene view. Put the object at the centre (or use Centre Offset).
   - **Art** (optional): a top-down picture of the area. Its bottom-left is the area's south-west corner and its top-right the north-east, so the picture must cover exactly the Size. Easy way: park an orthographic camera over the area, render it to a PNG, set Size to the camera's view.
   - **Fog Cell Size** (optional): 4 is a good start. 0 = no fog.
5. **The HUD.** Add `MinimapHud` to your existing `UI` object (the one with `UIDocument`). Corner, size and keys are in the Inspector. No UXML or USS needed.
6. **Things on the map.** Add `MapTracker` to an NPC, shop, enemy, gate or pickup and pick its kind. It shows while the object is active and disappears when it is disabled or destroyed.
7. Press **Tools > Engine > Run map self-tests** once. It should say `0 failed`.

Play: **M** opens the full map (wheel zoom, drag to pan, **M** or **Esc** closes). **+ / -** zoom whichever map is showing.

## 2D or 3D, turning or not

The minimap's behaviour is set on `MapHost` (Minimap and Full Map sections):

| Setting | Meaning |
|---|---|
| Zoom Radii | world units from the centre to the rim, one per zoom step (small = zoomed in) |
| Shape | `Circle` or `Square` |
| Orientation | `ViewerUp` turns the map so the way you face is up (3D). `NorthUp` never turns (2D, and the full map) |

A small **N** sits on the rim so a turning map is never confusing.

## Markers

On a scene object: `MapTracker` (above). In code, anything can be a marker by implementing `IMapMarker`:

```csharp
public sealed class QuestGoal : IMapMarker
{
    public MapAreaId Area { get; set; }
    public MapVec Position { get; set; }
    public float Heading { get { return 0f; } }
    public MarkerType Type { get { return MarkerType.Quest; } }
    public bool IsVisible { get; set; }
}

MapHost.Map.Registry.Add(goal);      // later: Registry.Remove(goal)
```

Or use the ready-made `MapMarker` for a fixed spot: `new MapMarker(MarkerType.Shop, area, new MapVec(40, -12))`. `MapAreaId.None` as the area means "show in every area".

### Marker types

Built in: `Player, Quest, Npc, Shop, Gate, Enemy, Item, Landmark`. Make your own once and keep it in a static field:

```csharp
public static class MyMarkers
{
    public static readonly MarkerType Herb =
        MarkerType.Define("Herb", new MapColor(0.3f, 0.9f, 0.4f), MarkerShape.Diamond);
}
tracker.SetType(MyMarkers.Herb);
```

A type decides how its markers behave: `PinToEdge` (Quest: sticks to the rim when off the map instead of vanishing), `HiddenInFog` (Enemy, Item: not shown until that spot is explored), `ShowsHeading` (the icon turns), `ShowOnMinimap` / `ShowOnFullMap`, `Order` (higher draws on top), `Shape`, `Color`. Change them in code, e.g. `MarkerType.Npc.ShowOnMinimap = false;`.

### Icons

With no art the map draws each type's coloured shape, so it works immediately. For sprites: **Assets > Create > Maps > Icon Library**, add one entry per type, and drag it into `MinimapHud`. For your own types, type their `MarkerType.Id` (100 and up) into "Custom Type Id".

## Areas

`MapAreaId` is just `(int)SceneId`: `SceneId.OpenWorld.ToArea()`. A `MapAreaAuthoring` registers its area when its scene loads, and a scene loaded again replaces it. One area is shown at a time (the one the player is in); the full map can browse another with `MapHost.Map.FullMap.AreaOverride = SceneId.DireWolfCave.ToArea();`.

## Fog of war and saving

Set a Fog Cell Size on an area and it starts hidden; the player clears a circle around themselves (`MapHost` > Reveal Radius). Fog is stored per area, so leaving and coming back keeps it.

```csharp
string json = MapHost.Instance.SaveFogJson();      // put it in your save data
MapHost.Instance.LoadFogJson(json);                // any time; each area picks its fog up when it registers
MapHost.Map.Exploration.GridFor(area).RevealAll(); // a map item, a cheat
```

## Freeing the mouse when the full map is open

The full map needs a visible cursor. The same way your other menus do it, hook the static event once (for example in `UiBootstrap`):

```csharp
MapsUnity.MinimapHud.FullMapToggled += open =>
{
    PlayerInputSource3D.MenuOpen = open;
    PlayerInputSource3D.ApplyCursor(!open);   // 3D only; 2D scenes need nothing
};
```

`MinimapHud.FullMapOpen` is also readable if something must not run while it is up (for example pausing combat input).

## Using the core directly (no Unity)

```csharp
var map = new MapSystem();
map.Registry.AddArea(new MapAreaDef(area, "Meadow", MapRect.FromCenter(MapVec.Zero, 200, 200), art: null, fogCellSize: 4));
map.Registry.Add(marker);
map.Viewer = player;                 // an IMapViewer: Area, Position, Heading
map.Update();                        // every frame
MapFrame f = map.BuildMinimap();     // draw f.Pips, f.ArtRect, f.RotationClockwise ...
```

`MapFrame` is in "view units": the view is the square -1..1, x to the right, y up. The same frame object is refilled each call, so draw it right away and do not keep it.

## Limits to know about

- Views are square (the Circle shape is that square clipped round).
- Art is a `Texture2D`, one per area. Very large areas want a tiled or lower-resolution picture.
- A marker is drawn as an icon at its position; there is no line-of-sight or height. Multi-floor interiors are separate areas (separate scenes).
- The HUD uses the legacy `Input` class, like `UiBootstrap`.
