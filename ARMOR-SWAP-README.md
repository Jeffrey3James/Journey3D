# Armor swap

Changing armor swaps skinned meshes onto the player's existing skeleton. The prefab, Animator and weapon socket stay.

## Apply
    git apply armor-swap.patch
Open Unity, let it compile, then commit the .meta files it creates along with the scripts.

## Set up
1. Open `Assets/Scenes/Bootstrap.unity`.
2. Menu: **JadedBelles > Armor > Set Up Player Armor Visuals**. This adds `ArmorVisuals` to Player and creates
   `Assets/JadedBelles/Game/ArmorVisuals.asset`. Save the scene.
3. Press Play, select Player, and use the preview buttons at the bottom of ArmorVisuals.

## Add your own armor (in ArmorVisuals.asset)
- `Item Id`: the id the item uses in Equipment (`pelt_vest`, `fur_cap`, ...).
- `Body`: a Synty character PREFAB (not the FBX). It replaces the whole body.
- `Parts`: helmets, hats, capes. Set `Bone` (usually `Head`); nudge Position/Rotation if it sits wrong.

The two starter looks are placeholders: pelt_vest = peasant body, fur_cap = hunter hat.

## Things to know
- Synty POLYGON characters are one mesh for the whole body, so boots or gloves cannot change on their own.
  If several worn items have a Body, the first in this order wins: Chest, Legs, Feet, Hands, Head.
  Parts from every slot show together. Per-slot body pieces need a modular character (separate skinned meshes).
- To equip for real, the armor items must be registered. `SampleArmor.AddTo(e)` adds `pelt_vest` and `fur_cap`
  (see the comment in `Game/Engine/SampleArmor.cs`).
- In Bootstrap, the Witch model under Player/Model is switched on and the Underwear male is switched off.
  Whichever is on gets dressed. A new Body hides the skinned body only: hair or hats that are separate plain
  meshes on the base model stay visible.
- Keep to human-sized characters. Big or oddly proportioned ones may stretch.

## Not tested in Unity
The scripts compile against stand-in Unity types only. Check in Play mode: body follows idle, run and attack,
fingers bend correctly, and the hat sits on the head.
