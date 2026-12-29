# Banyorp castle: one-path dungeon

Run **Tools > Journey To The End > Build Castle Dungeon**. It rebuilds BanyorpCastle.unity as a greybox under
`CastleDungeon` and switches the old town off (not deleted).

Hub > West Grotto > West Span > North Court > North Forge > East Span > East Chamber > Hub > portal > Banyorp

- Doors: West Span opens when the Kiln Warden dies, North Forge when the elites are down, the way back to the hub when Penelope is down.
- Ember Imps and Cinder Guards respawn once you leave or die. Warden, elites, Penelope and Banyorp do not while you stay in the scene.
- Wire Prologue and Add Castle Exit leave the castle alone once the dungeon exists.

## TODO
- Braziers, lava channels and heat crossing are pads only; no puzzle logic yet.

## Check in Unity (compiled only against stand-ins, never played)
- Build, then play chapter 3 from Bootstrap to the exit.
- Camera in the 6 m halls; pantry placement; portal arrival.
- Loading a save partway through.
