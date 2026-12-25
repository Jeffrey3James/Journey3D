# Open world

## Install
1. From the repo root: `git apply open-world.patch`
2. Let Unity compile, then run **Tools > Journey3D > Build Open World**.
3. Press Play from Bootstrap and walk it.
4. Commit `OpenWorld.unity`, `Assets/Journey3D/World` and the new `.meta` files.

## What it builds
Terrain, sea and coast walls, mountains with rocks, snow/tundra ground, forests, a town on each of the 9 city
sites (scaled to 0.8 so neighbours fit), a rock ring on each den, and the roads and Reach triggers.

## Change it
- Land, mountains, forests: paint `Assets/Journey3D/World/OpenWorld_mask.png` (red = land, green = mountain,
  blue = forest density), then run the menu again.
- Which town goes where: `TownFor` in `Assets/Editor/OpenWorldBuilder.cs`.
- Move a town or bend a road: `WorldSites.cs`.

Rerunning replaces `OpenWorldGen`, so hand edits inside it are lost.

## Not included
NavMesh bake, enemies on the dens, town-gate quest wiring.

## PR description
Adds Tools > Journey3D > Build Open World, which generates the OpenWorld terrain, coast, forests, towns and
den camps from the map. Editor-only code plus a mask image. Not yet run in Unity.
