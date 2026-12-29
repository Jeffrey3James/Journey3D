# Simone's property cinematics: animation TODO list

Each item is a stand-in in the current build. Swap clips in the Inspector (`OrbsCutscene` object > Orbs Cutscene Stage > Clips)
unless the item says it needs code.

## Priority 1: you will notice these

- [ ] **Reach / touch an orb.** Now: the right arm is moved by code (`CineReach`) in the cutscene; in gameplay touches, the
      point-forward idle clip. Wanted: a hesitant open-palm reach, with a recoil. (Cutscene swap needs code.)
- [ ] **Thrown back by Dawnreach.** Now: a short fall clip while the body is tipped over by code. Wanted: a knockback,
      airborne, land-on-back clip. (Needs code to replace the tipping.)
- [ ] **Getting up off the ground** (after Dawnreach, and after losing to the twins). Now: rotate upright, then a hard-landing
      clip. Wanted: push up to one knee, then stand. (Needs code.)
- [ ] **Waking in bed.** Now: the body is tipped flat in its standing pose. Wanted: lying, sit-up and swing-legs-out clips,
      plus a bed height to line them up with. (Needs code.)
- [ ] **The beating.** `kids_beat_you` starts after the fight, so the finishing blow is only a tip-over. Wanted: a hit reaction
      and fall, with a paired twin attack.

## Priority 2: polish

- [ ] Stagger when his legs give out after waking (now: hard-landing clip).
- [ ] Player walk and idle use masculine clips. Pick by the character chosen once a male / female option is in the project.
- [ ] Twins use masculine idle clips for both. Give Carson a feminine set (a second controller).
- [ ] Carter laughing / smirking on "It's picky" (now: arms folded).
- [ ] Simone's "Dawnbreak." moment: a slow breath or hand-to-mouth (now: close-up only).
- [ ] Facial expressions and eye lines. These models have none set up.
- [ ] Footsteps, orb hums, the burst, and music. There is no sound design yet.

## Priority 3: set and props

- [ ] Real cracked-orb art for Dawnforge (now: shake, darken, shrink).
- [ ] Dust and impact effects for the knockback.
- [ ] Move `SimoneExit_MoveToDoorway` to the doorway, and check no camera clips through the ranch walls.
- [ ] The scene has a `simone_awake` object holding an empty graph called "New Graph". Delete it if it is left over.
