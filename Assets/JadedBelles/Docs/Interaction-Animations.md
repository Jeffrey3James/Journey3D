# Interaction animations (Playables)

Lets an interaction (pick up, lever, chest) play an animation before its action happens.
Objects you don't set up behave as before: the action runs as soon as you press interact.

## Apply the patch

From the repository root:

```
git apply --check interaction-animations.patch
git apply interaction-animations.patch
```

If you already merged these changes from the `interaction-animations` branch, don't apply the patch.

## What's in it

| File | Job |
|---|---|
| `Game/Engine/GameEngine.Presentation.cs` | Holds the action until the animation reaches contact |
| `Game/Unity/InteractionAnimationPlayer.cs` | On the Player. Plays the clips with Playables |
| `Game/Unity/InteractionAnimation.cs` | On each object. Says what to play |

It also locks player input while acting, adds engine self-tests and leaves a Fantacode TODO.

## Setup

1. The character needs an `Animator` and a clip that matches its rig.
2. Add `InteractionAnimationPlayer` to the Player (the object with `PlayerController3D`).
3. On an object that already has an interactable (`PickAuthoring`, `UseAuthoring`, `OpeningAuthoring`...), add `InteractionAnimation`.
4. Fill it in:

| Field | Meaning |
|---|---|
| Player Clip | What the player does. Required |
| Contact Time | Seconds into the clip when the action happens |
| Blend Seconds | Fade in and out over the Animator Controller |
| Stand Point | Optional. The player is moved here and faces its blue axis |
| Object Animator, Object Clip | Optional. A lid or lever moving. Stays on its last frame |
| Object Delay | Seconds before the object starts |

Set the object clip to not loop.

## How it behaves

- Press interact, the player clip starts, the action runs at Contact Time, control returns when the clip ends.
- Input is locked while acting. The world keeps running.
- A hit or death cancels. Before contact, nothing is granted or used up.
- The action runs at once, with no clip, if the player is in mid-air, a door is locked and can't be opened, the bag is full, or there is nothing to draw.
- Cutscenes and dialogue interruptions wait for the clip to finish.
- 3D controller only. Doors opened by typing a passcode are not acted out.

## First test

Put an idle clip on a lever with Contact Time around 1 second.

- [ ] Project compiles
- [ ] Player locks, clip plays, the lever's action fires, control returns
- [ ] Get hit before 1 second: nothing happens and the lever still works

The new Unity components were only simulated outside Unity, so treat this as their first real run.

## Not done: Fantacode cutscenes

Nothing for Fantacode is in this patch. Do it after importing the package; the notes are in
`Game/Unity/EngineCutsceneBridge.cs`. In short: a second bridge plays the cutscene on
`CutsceneRequested` and calls `CutsceneFinished` when it ends or is skipped.
