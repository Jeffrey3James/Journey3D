# Quest triggers fix

## Apply
    git checkout main && git pull
    git checkout -b fix/quest-triggers
    git am quest-triggers.patch

Then open Unity, let it compile, and run **Tools > Journey3D > Rebuild Quest Triggers**.
Commit the saved OpenWorld scene. Check the Console for "Left as they were" warnings.

## What was wrong
The quest marker is pinned on every Reach trigger with the step's key. OpenWorld had more than one trigger
for several keys, some left at old town positions.

## What changes
- Story Reach triggers are removed and re-added once each under `QuestTriggers`, positioned from where each town is now.
- "Regain Skojoldborg Reach" is now titled "Liberate Hrafsnby Village" (ids unchanged, so saves still match).
- Run the menu again after moving a town, or after Build Roads And Triggers / Bring The City Alive, which add triggers back.

Not touched: den and home scene switches, NPCs, Stormfang step pads, west region spots, the prison front door,
the Winthorpe model's own triggers.

## Check in play
- Hrafsnby camp is placed 55 m north of the village. Make sure it is on open ground outside the gate.
- The secret passage is now beside Jedburg (the story doc puts it in his hovel), not in the village.
- Wolfmoor's trigger uses `Towns/Wolfmoor`. `Towns/City_Wolfmoor` and its town model sit at 0,0,0, which looks wrong.
- Bouncing Bobbi still happens at Hrafsnby in the code. The story doc says Wolfmoor; that needs the jail moved.

Not compiled or run in Unity.
