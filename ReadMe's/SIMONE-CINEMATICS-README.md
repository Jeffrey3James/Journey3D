# Simone's property cinematics

**Not run in Unity.** The new C# was type-checked against hand-written stand-ins for the Unity and Fantacode APIs, which
catches typos and type slips, not real behaviour. Camera positions, walk speeds and the reach are untuned.

## What changes

- **The orbs (`orb_reveal`)**: the player walks into the ring, walks up to each orb, turns, reaches out and touches it.
  Tracking shots for the walk, over-the-shoulder push-ins for the reach, close-ups for reactions, letterbox bars.
- **Waking (`simone_wake`) and losing to the twins (`kids_beat_you`)**: actors move, gesture and get a new shot per line.
  `kids_beat_you` is built by the setup tool if it isn't in the scene yet.
- **Gameplay orb touches**: the player reaches out instead of the reaction just appearing.
- **Wording**: narration says "you", and the others say "they / them".
- During a cutscene `PlayerController3D` is off; it comes back when the graph ends or is skipped.

The new cine camera draws over the graph's own cameras, so the existing camera nodes no longer decide what you see.

## Apply and run

1. `git apply simone-cinematics.patch`, open Unity, let it compile.
2. If the OrbsCutscene object or `simone_wake` graph is missing, run their setup tools first.
3. **Tools > Journey To The End > Set Up Simone Cinematics**. Read the summary; a `CHECK:` line means a walk clip did not
   import as Humanoid.
4. Press Play from Bootstrap and run each cutscene.
5. Commit the scene, `Assets/Animations/Cutscenes/` and the new `.meta` files.

Animation still to be replaced is listed in `SIMONE-CINEMATICS-TODO.md`.
