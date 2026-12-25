# North chunk: Thornwatch and dens A-05, A-08

## Apply

1. `git apply thornwatch-north.patch`
2. Let Unity compile.
3. Run **Tools > Journey To The End > Build North (Thornwatch)**. It opens OpenWorld, builds, and saves.

## What you get

- **Thornwatch outpost**: your Pinewatch town prefab (cabins, campfire, watchtower, palisade), placed 8 m north of the map marker so it clears the existing forest.
- **Christian and Berber**: placeholder Dark Fantasy hunter models by the campfire. They are not animated and can't be talked to yet.
- **Road**: from your existing gravel road up to the camp's south gate.
- **Reach trigger**: raises `thornwatch`, which "Travel to Thornwatch" listens for.
- **Dens A-05 and A-08**: rock horseshoes with bones and dead trees. A-05 keeps 3 dire wolves. A-08 keeps 2, plus one elite that does not respawn.

Everything is under one object, `North_Thornwatch`. Running the menu again replaces it, so hand edits inside it are lost.

## Check in Play mode (start from Bootstrap)

- Wolves wake at about 20 m and do not walk through the palisade.
- Nothing from the camp blocks the road.
- The rocks sit properly on the ground.

## Note

If you later run **Build Roads And Triggers**, its roads and Thornwatch trigger will overlap these. Run this builder again afterwards.
