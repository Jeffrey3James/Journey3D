# Winthorpe Valley

## Apply

1. `git apply winthorpe-valley.patch`
2. Let Unity compile.
3. Run **Tools > Journey To The End > Build Winthorpe Valley**. It opens OpenWorld, builds, and saves.

It does not depend on the Thornwatch patch.

## What you get

- **The valley**: a generated rock-and-snow land mesh (with collider) on three sides, your Synty mountains along the crest, Dark Fantasy cliffs at the foot, pines on the slopes, and an invisible barrier so nobody climbs out. One way in, from the north.
- **Town**: valley gate, market stalls, Founder's Fountain (a statue, as there is no fountain model), watch post, schoolhouse, shelter, Sylvester's and Ines's houses, and more homes. Built with your TownKit.
- **Burgomaster's quarters**: on a 4 m shelf at the far end, reached by the ramp.
- **Reach triggers**: gate, market row, schoolhouse, watch post, shelter and quarters.
- **People**: placeholder models named `sylvester`, `ines`, `marta`, `tobias`, `wren`, `grace`, `bobbi`, `lucille`.
- **Road**: from your existing gravel road to the gate.

Everything is under `WinthorpeValley`. Running the menu again replaces it, so hand edits inside it are lost.

## Not done

- The people can't be talked to. `WinthorpeContent.AddContent(e)` and `WinthorpeQuest.Campaign()` are not hooked into the game yet (see `Assets/JadedBelles/Docs/Winthorpe-Valley.md`). Add `TalkAuthoring` once they are.
- No thief (`winthorpe_thief`) and no burning town.
- The animations and interiors are not set up.

## Check in Play mode (start from Bootstrap)

- You can walk from the gravel road through the gate.
- You can't get up the slopes, and the ramp takes you onto the shelf.
- Buildings and stalls don't overlap the street or each other.
