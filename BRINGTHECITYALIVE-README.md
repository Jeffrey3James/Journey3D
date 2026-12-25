# Bring The City Alive

Give it a city name. It reads what your story says about that city and builds it in OpenWorld.

## Apply and run

1. `git apply bring-the-city-alive.patch`
2. Let Unity compile.
3. **Tools > Journey To The End > Bring Stormfang Alive**
   (or **Bring The City Alive...** to type any city; "Stormfan" matches Stormfang).

The first build copies the walk clips into `Assets/BringTheCityAlive/Generated/` and imports the copies as Humanoid,
because your Synty walk clips are imported as Generic. Your originals are not changed. Commit that folder with the scene.

## What Stormfang gets

- A walled town (north and south gates) and a road from your gravel road.
- The whole "Raid on Stormfang" mission: the gate trigger, food bank, horse feed, armory (hold it for 45 s against
  guards), the lockpick, 8 munitions caches, the mechanism room, the gate mechanism, and Antzy Ansly at the south gate.
- 16 animated people: four walk smooth loops (two watchmen, a pedlar doing a figure of eight, a gravedigger),
  two gate guards pace, two wander, the rest stand, lean, drink, eat or fidget. Walkers stop and face you.
- 3 side quests: deliver a parcel, find three grain sacks, light three lanterns. They pay gold and are saved.

## Play it

Play from Bootstrap. To jump to the raid, right-click the **CityLifeRoot** component on `CityLife_stormfang_city`
and choose **Skip to this city's story**.

## Tested

Outside Unity, with your real engine code: every city on the map resolves, the Stormfang raid completes start to
finish, all three side quests complete, and items and progress survive save and load.
The Unity scripts were only compile-checked against stand-in Unity types. Nothing has been run in Unity.

Check first: that the people walk rather than slide or T-pose, that nothing floats or sinks, and the fights.

## Stand-ins

- The lockpick is three choices (the second pin works). The armory "capture" is a timer.
- The townsfolk and side quests are invented and are the same pattern in every city. Story steps differ per city.
- Ansly uses the witch model; guards use the hunter. She is a normal elite, with no speedster moves.

## Other cities

- A city with no story mission gets a town, people and side quests.
- A city that already has a town within 40 m gets only the life. Check for overlaps.
- **Winthorpe:** its quest is written but not hooked into the game, so none of its story is built.

## Found on the way

`WinthorpeConversations.BobbiSquareConversation()` and `LucilleConversation()` throw
"can loop forever through Branches" when they are built. Hooking up Winthorpe will hit this. I did not change them.

## Reuse

- `Assets/JadedBelles/Game/CityLife/`: the story matcher and city content (pure C#).
- `Assets/BringTheCityAlive/`: the walker, animator, tracker and the editor builder.
