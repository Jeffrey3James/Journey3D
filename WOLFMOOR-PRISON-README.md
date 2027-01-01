# Move Bouncing Bobbi's prison to Wolfmoor

Apply AFTER quest-triggers.patch, on the same branch:

    git am wolfmoor-prison.patch

In Unity, let it compile, then run:
1. Tools > Journey3D > Move Prison To Wolfmoor
2. Tools > Journey3D > Rebuild Quest Triggers
Commit the scene and prefabs.

## Changes
- Jail, Bobbi's cell, guard spots, riot spots, arrest spots and drop-off are now in Wolfmoor (new Prison_Wolfmoor prefab).
- The Wolfmoor town model was sitting at 0,0. The menu moves it to its map point.
- Hrafnsby Village keeps its houses, tavern, hall and stalls, minus the jail. Its buildings may shuffle a little.
- "Travel to Wolfmoor", the mole letter and the drop-off line are updated.

## Check
- Jail is about 55 m north of Wolfmoor. Make sure it is on flat, open ground.
- Arrest_Trespass is now the wolf pen.

## Still not playable end to end (was already so in Hrafnsby)
The arrests, cell talk, riot, guards, Joshua and body hiding have spots but no gameplay hooked to them.

Not compiled or run in Unity.
